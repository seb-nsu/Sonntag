namespace Sonntag.Core.Simulation;

using System.Collections.Immutable;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Items;
using Sonntag.Core.Plans;
using Sonntag.Core.Random;
using Sonntag.Core.Town;

/// <summary>
/// Rechnet einen ganzen Sonntag, Minute für Minute. Gleiche Stadt, gleicher Startwert und gleiche Anrufe ergeben
/// dasselbe Protokoll. Eingaben werden nie verändert.
/// </summary>
public static class DaySimulator
{
    public static DayResult SimulateDay(TownState town, ulong seed, IReadOnlyList<Call> calls) => new DayRun(town, seed, calls).Run();

    private enum Mode
    {
        Idle,       // hat gerade nichts vor
        Walking,    // zwischen zwei Orten, begegnet niemandem
        Crossing,   // geht durch einen Ort
        Staying,    // Termin am Ziel
        Waiting,    // an der Haltestelle
        Helping,
        Searching,
        Away,       // mit dem Bus weg
    }

    private sealed class Actor(Resident resident, int place, IEnumerable<PlanEntry> plan)
    {
        public readonly Resident Resident = resident;
        public readonly List<PlanEntry> Open = [.. plan];
        public readonly SortedDictionary<int, int> Avoid = [];                       // Ort → Anruf
        public readonly Dictionary<int, (int Minutes, int EventId)> Delay = [];      // Termin → Verschiebung
        public readonly List<PlanEntry> Taken = [];                                  // Termine, deren Dinge schon mit sind
        public int Place = place;                                                    // 0 = unterwegs
        public Mode Mode;
        public PlanEntry? Current;
        public Route? Route;
        public int Step;
        public int Until;
        public int RestAfterHelp;
        public Mode ModeAfterHelp;
        public int DepartedAt = -1;
        public int ArrivedAt = -1;
        public int LastEvent;                                                        // trägt die Ursachenkette weiter
        public int? MissedEvent;

        public int DepartOf(PlanEntry p) => p.Depart + (Delay.TryGetValue(p.Id, out var d) ? d.Minutes : 0);
    }

    private sealed class Thing(ItemInstance item, int owner)
    {
        public readonly ItemInstance Item = item;
        public readonly int Owner = owner;
        public readonly HashSet<string> States = [];
        public bool Safe;
        public bool Lost;
    }

    private sealed class Pet(Animal animal)
    {
        public readonly Animal Animal = animal;
        public int? ArrivesAt;
        public int LooseEvent;
        public int? WaterSince;
        public int WaterEvent;
        public Actor? Helper;
        public int HelpEvent;
    }

    private sealed class DayRun
    {
        private readonly TownState _town;
        private readonly ulong _seed;
        private readonly ILookup<int, Call> _calls;
        private readonly List<SimEvent> _events = [];
        private readonly List<Loss> _losses = [];
        private readonly List<Actor> _actors;
        private readonly List<Pet> _pets;
        private readonly SortedDictionary<int, Thing> _things = [];
        private int _now;

        public DayRun(TownState town, ulong seed, IReadOnlyList<Call> calls)
        {
            _town = town;
            _seed = seed;
            _calls = calls.ToLookup(c => c.Minute);
            var plans = town.Chains.SelectMany(c => c.Plans).OrderBy(p => p.Depart).ThenBy(p => p.Id).ToList();
            _actors = [.. town.Residents.Select(r => new Actor(r, town.Place(r.Home).Id, plans.Where(p => p.Actor == r.Id)))];
            _pets = [.. town.Animals.Select(a => new Pet(a))];
            foreach (var p in plans)
            {
                foreach (var i in p.Carry)
                {
                    _things.Add(i.Id, new Thing(i, p.Actor));
                }
            }

            foreach (var a in town.Animals)
            {
                foreach (var i in a.Wears)
                {
                    _things.Add(i.Id, new Thing(i, a.Owner));
                }
            }

            foreach (var pre in town.Chains.SelectMany(c => c.Preconditions))
            {
                _things[pre.Item].States.Add(pre.State);
            }
        }

        public DayResult Run()
        {
            _now = _town.Day.Start;
            Add(Rules.DayStart, 0, 0, causes: []);
            for (; _now <= _town.Day.End; _now++)
            {
                _actors.ForEach(Move);
                RunTimetable();
                _actors.ForEach(TearLeash);
                _pets.ForEach(RunPet);
                _pets.ForEach(FindHelper);
                _actors.ForEach(LeaveTicket);
                BreakBridge();

                // Anrufe zuletzt: Was in dieser Minute geschah, liegt schon auf dem Tisch und bleibt dort.
                foreach (var call in _calls[_now])
                {
                    Apply(call);
                }
            }

            return new DayResult(_town, new EventLog(_events), _losses);
        }

        private int Add(
            string rule, int actor, int place, IEnumerable<int> causes, int? spot = null, int? item = null,
            IEnumerable<int>? others = null, string? state = null)
        {
            var id = _events.Count;
            _events.Add(new SimEvent(id, _now, rule, actor, place, spot, item, [.. others ?? []], state,
                [.. causes.Distinct().Order()]));
            return id;
        }

        // ---- Bewegung ----
        private void Move(Actor a)
        {
            if (a.Mode is Mode.Staying or Mode.Searching && _now >= a.Until)
            {
                a.Mode = Mode.Idle;
            }

            while (a.Mode == Mode.Idle && a.Open.Count > 0 && _now >= a.DepartOf(a.Open[0]))
            {
                SetOff(a);
            }

            while (a.Mode is Mode.Walking or Mode.Crossing && _now >= a.Until)
            {
                if (a.Mode == Mode.Crossing)
                {
                    a.LastEvent = Add(Rules.Leave, a.Resident.Id, a.Place, [a.LastEvent]);
                    WalkOn(a);
                    continue;
                }

                a.Place = a.Route!.Places[++a.Step];
                if (a.Step == a.Route.Places.Count - 1)
                {
                    Arrive(a);
                }
                else
                {
                    a.LastEvent = Add(Rules.Enter, a.Resident.Id, a.Place, [a.LastEvent]);
                    a.Mode = Mode.Crossing;
                    a.Until = _now + _town.Place(a.Place).CrossMinutes;
                }
            }
        }

        private void SetOff(Actor a)
        {
            var plan = a.Open[0];
            a.Open.RemoveAt(0);
            var causes = new List<int> { a.LastEvent };
            if (a.Delay.TryGetValue(plan.Id, out var delay))
            {
                causes.Add(delay.EventId);
            }

            if (TargetOf(a, plan) is not { } target)
            {
                a.LastEvent = Add(Rules.SkipPlan, a.Resident.Id, a.Place, [.. causes, a.Avoid[_town.Place(plan.Place).Id]]);
                return;
            }

            a.Current = plan;
            a.Route = RouteFinder.Find(_town, a.Place, target, a.Avoid.Keys);
            a.Step = 0;
            var unwarned = RouteFinder.Find(_town, a.Place, _town.Place(plan.Place).Id, []);
            if (!unwarned.Places.SequenceEqual(a.Route.Places))
            {
                causes.AddRange(a.Avoid.Where(w => unwarned.Places.Contains(w.Key)).Select(w => w.Value));
            }

            a.LastEvent = Add(Rules.Depart, a.Resident.Id, a.Place, causes);
            a.DepartedAt = _now;
            a.Taken.Add(plan);
            if (a.Route.Places.Count == 1)
            {
                Arrive(a);
            }
            else
            {
                WalkOn(a);
            }
        }

        /// <summary>Ziel eines Termins. Vor dem Ort Gewarnte weichen bei Kür aus, Pflicht findet trotzdem statt.</summary>
        private int? TargetOf(Actor a, PlanEntry plan)
        {
            var place = _town.Place(plan.Place).Id;
            if (!plan.Optional || !a.Avoid.ContainsKey(place))
            {
                return place;
            }

            var other = plan.Alternative is null ? 0 : _town.Place(plan.Alternative).Id;
            return other == 0 || a.Avoid.ContainsKey(other) ? null : other;
        }

        private void WalkOn(Actor a)
        {
            a.Place = 0;
            a.Mode = Mode.Walking;
            a.Until = _now + a.Route!.WalkMinutes[a.Step];
        }

        private void Arrive(Actor a)
        {
            a.LastEvent = Add(Rules.Arrive, a.Resident.Id, a.Place, [a.LastEvent]);
            a.ArrivedAt = _now;
            a.Mode = a.Current!.Ride is null ? Mode.Staying : Mode.Waiting;
            a.Until = _now + a.Current.Duration;
        }

        // ---- Fahrplan ----
        private void RunTimetable()
        {
            foreach (var line in _town.Lines.Where(l => l.Departures.Contains(_now)))
            {
                var stop = _town.Place(line.Stops[0]).Id;
                var bus = Add(Rules.BusDeparts, line.Driver, stop, [0]);
                foreach (var a in _actors)
                {
                    var plan = a.Current?.Ride is not null && a.Mode != Mode.Away ? a.Current : a.Open.FirstOrDefault(p => p.Ride is not null);
                    if (plan?.Ride is not { } ride || ride.Line != line.Id || ride.Departure != _now || a.MissedEvent is not null)
                    {
                        continue;
                    }

                    if (a.Mode == Mode.Waiting && a.Place == stop)
                    {
                        a.LastEvent = Add(Rules.Board, a.Resident.Id, stop, [bus, a.LastEvent]);
                        a.Mode = Mode.Away;
                        a.Place = 0;
                    }
                    else
                    {
                        var why = new List<int> { bus, a.LastEvent };
                        if (a.Delay.TryGetValue(plan.Id, out var delay))
                        {
                            why.Add(delay.EventId);
                        }

                        a.MissedEvent = Add(Rules.Missed, a.Resident.Id, stop, why);
                    }
                }
            }
        }

        /// <summary>V2: Wer nach einer verpassten Fahrt an der Haltestelle ankommt, lässt den Fahrschein liegen.</summary>
        private void LeaveTicket(Actor a)
        {
            if (a.Mode != Mode.Waiting || a.MissedEvent is not { } missed)
            {
                return;
            }

            foreach (var t in Carried(a).Where(t => _town.Kind(t.Item.Item).Ticket).ToList())
            {
                var spot = _town.Place(a.Place).Spots.Count > 0 ? _town.Place(a.Place).Spots[0].Id : (int?)null;
                Lose(t, "V2", a.Resident.Id, a.Place, spot, [missed, a.LastEvent]);
            }

            a.Mode = Mode.Idle;
        }

        // ---- Leine, Tier und Rettung ----
        private void TearLeash(Actor a)
        {
            if (a.DepartedAt != _now || a.Current?.Walks is not { } petId)
            {
                return;
            }

            var broken = Carried(a).FirstOrDefault(t => t.States.Contains(Rules.Defect) && !t.Safe);
            if (broken is null)
            {
                return;
            }

            var home = a.Route!.Places[0];
            var tear = Add(Rules.ItemFails, a.Resident.Id, home, [0, a.LastEvent], item: broken.Item.Id, state: broken.Item.Item);
            broken.States.Remove(Rules.Defect);
            var pet = _pets.First(p => p.Animal.Id == petId);
            pet.LooseEvent = Add(Rules.PetLoose, petId, home, [tear]);
            pet.ArrivesAt = _now + pet.Animal.RoamMinutes;
            a.LastEvent = Add(Rules.OwnerSearch, a.Resident.Id, home, [tear]);
            a.Place = home;
            a.Mode = Mode.Searching;
            a.Until = _now + _town.Balance.SearchMinutes;
        }

        private void RunPet(Pet pet)
        {
            var place = _town.Place(pet.Animal.FavoritePlace);
            var spot = place.Spots.First(s => s.Key == pet.Animal.FavoriteSpot);
            if (pet.ArrivesAt == _now && spot.Water)
            {
                pet.WaterSince = _now;
                pet.WaterEvent = Add(Rules.PetWater, pet.Animal.Id, place.Id, [pet.LooseEvent], spot.Id);
                foreach (var t in Worn(pet))
                {
                    Wet(t, place.Id, spot.Id, pet.WaterEvent);
                }
            }

            if (pet.WaterSince is not { } since)
            {
                return;
            }

            if (pet.Helper is { } helper)
            {
                if (_now >= helper.Until)
                {
                    EndHelp(pet, helper, place.Id, spot.Id);
                }
            }
            else if (_now >= since + _town.Balance.SelfRescueMinutes)
            {
                pet.WaterSince = null;
                var rescue = Add(Rules.PetSelfRescue, pet.Animal.Id, place.Id, [pet.WaterEvent], spot.Id);
                foreach (var t in Worn(pet).Where(t => _town.Kind(t.Item.Item).Attach == "hals").ToList())
                {
                    Lose(t, "V3", pet.Animal.Id, place.Id, spot.Id, [rescue]);
                }
            }
        }

        private void FindHelper(Pet pet)
        {
            if (pet.WaterSince is null || pet.Helper is not null)
            {
                return;
            }

            var place = _town.Place(pet.Animal.FavoritePlace);
            var helper = _actors.FirstOrDefault(a =>
                a.Place == place.Id && a.Resident.Id != pet.Animal.Owner
                && a.Mode is Mode.Crossing or Mode.Staying or Mode.Idle && !InHurry(a));
            if (helper is null)
            {
                return;
            }

            pet.Helper = helper;
            helper.ModeAfterHelp = helper.Mode;
            helper.RestAfterHelp = Math.Max(0, helper.Until - _now);
            helper.Mode = Mode.Helping;
            helper.Until = _now + _town.Balance.RescueMinutes;
            pet.HelpEvent = helper.LastEvent = Add(Rules.HelpStart, helper.Resident.Id, place.Id,
                [helper.LastEvent, pet.WaterEvent],
                place.Spots.First(s => s.Key == pet.Animal.FavoriteSpot).Id, others: [pet.Animal.Id]);
        }

        private void EndHelp(Pet pet, Actor helper, int place, int spot)
        {
            pet.WaterSince = null;
            pet.Helper = null;
            helper.LastEvent = Add(Rules.HelpEnd, helper.Resident.Id, place, [pet.HelpEvent], spot, others: [pet.Animal.Id]);
            foreach (var t in Carried(helper).ToList())
            {
                Wet(t, place, spot, helper.LastEvent);
                if (_town.Kind(t.Item.Item).Attach is "handgelenk" or "locker")
                {
                    Lose(t, "V1", helper.Resident.Id, place, spot, [helper.LastEvent]);
                }
            }

            helper.Mode = helper.ModeAfterHelp;
            helper.Until = _now + _town.Balance.RecoverMinutes + helper.RestAfterHelp;
        }

        /// <summary>In Eile ist, wer mit weniger als dem Puffer an der Haltestelle wäre.</summary>
        private bool InHurry(Actor a)
        {
            if (a.Mode != Mode.Crossing || a.Current?.Ride is not { } ride || a.MissedEvent is not null)
            {
                return false;
            }

            var arrival = a.Until;
            for (var i = a.Step; i < a.Route!.WalkMinutes.Count; i++)
            {
                arrival += a.Route.WalkMinutes[i];
                if (i + 1 < a.Route.WalkMinutes.Count)
                {
                    arrival += _town.Place(a.Route.Places[i + 1]).CrossMinutes;
                }
            }

            return ride.Departure - arrival < _town.Balance.HurryBufferMinutes;
        }

        // ---- Dinge ----
        private IEnumerable<Thing> Carried(Actor a) =>
            a.Taken.SelectMany(p => p.Carry).Select(i => _things[i.Id]).Where(t => !t.Lost);

        private IEnumerable<Thing> Worn(Pet pet) => pet.Animal.Wears.Select(i => _things[i.Id]).Where(t => !t.Lost);

        private void Wet(Thing t, int place, int spot, int cause)
        {
            if (!t.Safe && t.States.Add(Rules.Wet))
            {
                Add(Rules.ItemState, t.Owner, place, [cause], spot, t.Item.Id, state: Rules.Wet);
            }
        }

        private void Lose(Thing t, string rule, int actor, int place, int? spot, IEnumerable<int> causes)
        {
            if (t.Safe || !StableHash.Roll(_town.Balance.LossPermille[rule], _seed, actor, rule, t.Item.Id))
            {
                return;
            }

            t.Lost = true;
            _losses.Add(new Loss(t.Item, t.Owner, _now, Add(Rules.ItemLost, actor, place, causes, spot, t.Item.Id, state: rule)));
        }

        // ---- Anrufe ----
        private void Apply(Call call)
        {
            var a = _actors.First(x => x.Resident.Id == call.ResidentId);
            var card = ClueCard.Parse(call.ClueCardId);
            if (card.Kind != ClueCard.NeededFor(call.Intent))
            {
                throw new ArgumentException($"{call.Intent} passt nicht zur Karte {card.Id}");
            }

            var id = Add(Rules.CallApplies, a.Resident.Id, a.Place, [], state: $"{call.Intent} {card.Id}");
            switch (call.Intent)
            {
                case CallIntent.Warn:
                    a.Avoid.TryAdd(_town.Place(card.Value).Id, id);
                    break;
                case CallIntent.Remind:
                    foreach (var t in _things.Values.Where(t => t.Owner == a.Resident.Id && t.Item.Item == card.Value && !t.Lost))
                    {
                        t.Safe = true;
                    }

                    break;
                case CallIntent.Delay:
                    if (a.Open.FirstOrDefault(p => IsUnderway(a, p, Clock.Parse(card.Value))) is { } plan)
                    {
                        a.Delay[plan.Id] = (a.DepartOf(plan) - plan.Depart + _town.Balance.DelayMinutes, id);
                    }

                    break;
                default:
                    throw new NotSupportedException("„Verbinden“ kommt mit Akt 2");
            }
        }

        /// <summary>Wäre die Person zu dieser Zeit auf dem Weg zu diesem Termin? Warten auf den Bus zählt zum Weg.</summary>
        private bool IsUnderway(Actor a, PlanEntry plan, int minute)
        {
            if (TargetOf(a, plan) is not { } target)
            {
                return false;
            }

            var start = a.DepartOf(plan);
            var from = a.Place != 0 ? a.Place : a.Route!.Places[^1];
            var route = RouteFinder.Find(_town, from, target, a.Avoid.Keys);
            var end = start + route.WalkMinutes.Sum() + route.Places.Skip(1).SkipLast(1).Sum(p => _town.Place(p).CrossMinutes);
            return minute >= start && minute <= Math.Max(end, plan.Ride?.Departure ?? 0);
        }

        // Bis die drei Bedingungen aus Akt 2 gebaut sind, bricht die Brücke immer.
        private void BreakBridge()
        {
            var bridge = _town.Day.Bridge;
            if (_now == bridge.Minute)
            {
                var place = _town.Place(bridge.Place);
                Add(Rules.BridgeCollapse, 0, place.Id, [0], place.Spots.First(s => s.Key == bridge.Spot).Id);
            }
        }
    }
}
