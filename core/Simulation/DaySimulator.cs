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
        Stranded,   // steht mit einer Panne da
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
        public Ride? Ride;                                                           // Fahrt, auf die gewartet wird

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
    }

    /// <summary>Notlage an einem Ort. Wer vorbeikommt, hilft, sonst löst sie sich nach einer Weile selbst.</summary>
    private sealed class Trouble
    {
        public required int Subject { get; init; }      // Tier oder Person in Not
        public required int Owner { get; init; }        // hilft nicht, sucht oder steht selbst da
        public required int Place { get; init; }
        public required int? Spot { get; init; }
        public required int Since { get; init; }
        public required int Event { get; init; }
        public required int HelpMinutes { get; init; }
        public required int AloneMinutes { get; init; }
        public required Action<Actor, int> Helped { get; init; }    // Helfer, Ereignis help.end
        public required Action Alone { get; init; }
        public Actor? Helper;
        public int HelpEvent;
        public bool Over;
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
        private readonly List<Trouble> _troubles = [];
        private readonly Dictionary<(int Line, int Departure), (int Minutes, int EventId)> _busDelay = [];
        private readonly HashSet<int> _delivered = [];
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

            foreach (var c in town.Chains.SelectMany(c => c.Crews))
            {
                _things.Add(c.Item.Id, new Thing(c.Item, town.Lines.First(l => l.Id == c.Line).Driver));
            }

            foreach (var d in town.Chains.SelectMany(c => c.Deliveries))
            {
                _things.Add(d.Slip.Id, new Thing(d.Slip, d.Recipient));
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
                _actors.ForEach(Break);
                _pets.ForEach(RunPet);
                _troubles.ForEach(RunTrouble);
                _troubles.ForEach(FindHelper);
                _actors.ForEach(LeaveTicket);
                _actors.ForEach(CheckAppointment);
                RunDeliveries();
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
            if (a.Mode == Mode.Away && _now >= a.Until)
            {
                a.Place = _town.Place(_town.Lines.First(l => l.Id == a.Ride!.Line).Stops[^1]).Id;
                a.LastEvent = Add(Rules.BusArrives, a.Resident.Id, a.Place, [a.LastEvent]);
                a.Mode = Mode.Idle;
                a.Ride = null;
            }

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
            a.Ride = a.Current!.Ride;
            a.Mode = a.Ride is null ? Mode.Staying : Mode.Waiting;
            a.Until = _now + a.Current.Duration;
        }

        // ---- Fahrplan ----
        private void RunTimetable()
        {
            foreach (var line in _town.Lines)
            {
                foreach (var departure in line.Departures.Where(d => ActualDeparture(line.Id, d) == _now))
                {
                    RunBus(line, departure);
                }
            }
        }

        private int ActualDeparture(int line, int departure) =>
            departure + (_busDelay.TryGetValue((line, departure), out var d) ? d.Minutes : 0);

        private void RunBus(BusLine line, int departure)
        {
            var stop = _town.Place(line.Stops[0]).Id;
            var bus = Add(Rules.BusDeparts, line.Driver, stop, _busDelay.TryGetValue((line.Id, departure), out var late) ? [0, late.EventId] : [0]);
            var missing = new List<int>();
            foreach (var a in _actors)
            {
                var ride = a.Ride ?? a.Current?.Ride ?? a.Open.FirstOrDefault(p => p.Ride is not null)?.Ride;
                if (ride is null || ride.Line != line.Id || ride.Departure != departure)
                {
                    continue;
                }

                if (a.Mode == Mode.Waiting && a.Place == stop)
                {
                    a.LastEvent = Add(Rules.Board, a.Resident.Id, stop, [bus, a.LastEvent]);
                    a.Mode = Mode.Away;
                    a.Place = 0;
                    a.Until = _now + line.TravelMinutes;
                }
                else if (a.MissedEvent is null)
                {
                    var plan = a.Current?.Ride is not null ? a.Current : a.Open.First(p => p.Ride is not null);
                    a.MissedEvent = Add(Rules.Missed, a.Resident.Id, stop,
                        a.Delay.TryGetValue(plan.Id, out var delay) ? [bus, a.LastEvent, delay.EventId] : [bus, a.LastEvent]);
                    missing.Add(a.MissedEvent.Value);
                }
            }

            // V6: Der Fahrer schaut bis zuletzt nach dem Fahrgast und lässt seine Sachen auf der Bank stehen.
            if (missing.Count > 0)
            {
                foreach (var crew in _town.Chains.SelectMany(c => c.Crews).Where(c => c.Line == line.Id && c.Departure == departure))
                {
                    Lose(_things[crew.Item.Id], "V6", line.Driver, stop, FirstSpot(stop), [bus, .. missing]);
                }
            }
        }

        private int? FirstSpot(int place) => _town.Place(place).Spots.Count > 0 ? _town.Place(place).Spots[0].Id : null;

        /// <summary>V2: Wer nach einer verpassten Fahrt an der Haltestelle ankommt, lässt den Fahrschein liegen.</summary>
        private void LeaveTicket(Actor a)
        {
            if (a.Mode != Mode.Waiting || a.MissedEvent is not { } missed || a.ArrivedAt != _now)
            {
                return;
            }

            foreach (var t in Carried(a).Where(t => _town.Kind(t.Item.Item).Ticket).ToList())
            {
                Lose(t, "V2", a.Resident.Id, a.Place, FirstSpot(a.Place), [missed, a.LastEvent]);
            }

            // Er nimmt den nächsten Bus derselben Linie, wenn heute noch einer fährt.
            a.LastEvent = missed;
            var line = _town.Lines.First(l => l.Id == a.Ride!.Line);
            var next = line.Departures.Where(d => ActualDeparture(line.Id, d) > _now).Order().Cast<int?>().FirstOrDefault();
            a.Ride = next is { } n ? new Ride { Line = line.Id, Departure = n } : null;
            a.Mode = next is null ? Mode.Idle : Mode.Waiting;
        }

        /// <summary>V8: Wer zu spät zum Termin kommt, dessen Karte bleibt dort liegen.</summary>
        private void CheckAppointment(Actor a)
        {
            if (a.Mode != Mode.Staying && a.Mode != Mode.Idle || a.ArrivedAt != _now || a.Current?.Due is not { } due || _now <= due)
            {
                return;
            }

            var spot = SpotOf(a.Current, a.Place);
            a.LastEvent = Add(Rules.TooLate, a.Resident.Id, a.Place, [a.LastEvent], spot, state: Clock.Format(due));
            foreach (var t in a.Current.Carry.Select(i => _things[i.Id]).Where(t => !t.Lost).ToList())
            {
                Lose(t, "V8", a.Resident.Id, a.Place, spot, [a.LastEvent]);
            }
        }

        private int? SpotOf(PlanEntry plan, int place) => _town.Place(place).Spots.FirstOrDefault(s => s.Key == plan.Spot)?.Id;

        // ---- Lieferungen ----
        /// <summary>V7: Holt niemand die Lieferung im Zeitfenster ab, geht sie zurück, und der Schein bleibt übrig.</summary>
        private void RunDeliveries()
        {
            foreach (var d in _town.Chains.SelectMany(c => c.Deliveries).OrderBy(d => d.Id))
            {
                if (_now < d.From || _now > d.Until || _delivered.Contains(d.Id))
                {
                    continue;
                }

                var place = _town.Place(d.Place);
                var spot = place.Spots.First(s => s.Key == d.Spot).Id;
                var recipient = _actors.First(a => a.Resident.Id == d.Recipient);
                if (recipient.Place == place.Id && recipient.Mode is Mode.Staying or Mode.Idle)
                {
                    _delivered.Add(d.Id);
                    recipient.LastEvent = Add(Rules.PickUp, d.Recipient, place.Id, [0, recipient.LastEvent], spot);
                }
                else if (_now == d.Until)
                {
                    _delivered.Add(d.Id);
                    var back = Add(Rules.SendBack, d.Keeper, place.Id, [0, recipient.LastEvent], spot);
                    Lose(_things[d.Slip.Id], "V7", d.Recipient, place.Id, spot, [back]);
                }
            }
        }

        // ---- Defekte, Tiere und Notlagen ----
        /// <summary>Was defekt ist, versagt beim Losgehen. Reißt die Leine, läuft das Tier weg, sonst sitzt die Person fest.</summary>
        private void Break(Actor a)
        {
            if (a.DepartedAt != _now || a.Current is not { } plan)
            {
                return;
            }

            var broken = Carried(a).FirstOrDefault(t => t.States.Contains(Rules.Defect) && !t.Safe);
            if (broken is null)
            {
                return;
            }

            var from = a.Route!.Places[0];
            var fail = Add(Rules.ItemFails, a.Resident.Id, from, [0, a.LastEvent], item: broken.Item.Id, state: broken.Item.Item);
            broken.States.Remove(Rules.Defect);
            a.Place = from;
            if (plan.Walks is { } petId)
            {
                var pet = _pets.First(p => p.Animal.Id == petId);
                pet.LooseEvent = Add(Rules.PetLoose, petId, from, [fail]);
                pet.ArrivesAt = _now + pet.Animal.RoamMinutes;
                a.LastEvent = Add(Rules.OwnerSearch, a.Resident.Id, from, [fail]);
                a.Mode = Mode.Searching;
                a.Until = _now + _town.Balance.SearchMinutes;
                return;
            }

            var spot = SpotOf(plan, from);
            a.LastEvent = Add(Rules.Stranded, a.Resident.Id, from, [fail], spot);
            a.Mode = Mode.Stranded;
            void GoOn(int cause)
            {
                a.LastEvent = Add(Rules.Depart, a.Resident.Id, from, [cause]);
                WalkOn(a);
            }

            _troubles.Add(new Trouble
            {
                Subject = a.Resident.Id,
                Owner = a.Resident.Id,
                Place = from,
                Spot = spot,
                Since = _now,
                Event = a.LastEvent,
                HelpMinutes = _town.Balance.RepairMinutes,
                AloneMinutes = _town.Balance.SelfRepairMinutes,
                Helped = (helper, end) =>
                {
                    LoseAttached(helper, "V5", "werkzeug", from, spot, end);
                    GoOn(end);
                },
                Alone = () =>
                {
                    // V9: Zum Abwischen nimmt sie, was in der Tasche steckt.
                    var alone = Add(Rules.SelfRepair, a.Resident.Id, from, [a.LastEvent], spot);
                    LoseAttached(a, "V9", "tasche", from, spot, alone);
                    GoOn(alone);
                },
            });
        }

        private void RunPet(Pet pet)
        {
            if (pet.ArrivesAt != _now)
            {
                return;
            }

            var place = _town.Place(pet.Animal.FavoritePlace);
            var spot = place.Spots.First(s => s.Key == pet.Animal.FavoriteSpot);
            if (!spot.Water)
            {
                return;
            }

            var water = Add(Rules.PetWater, pet.Animal.Id, place.Id, [pet.LooseEvent], spot.Id);
            foreach (var t in Worn(pet))
            {
                Wet(t, place.Id, spot.Id, water);
            }

            _troubles.Add(new Trouble
            {
                Subject = pet.Animal.Id,
                Owner = pet.Animal.Owner,
                Place = place.Id,
                Spot = spot.Id,
                Since = _now,
                Event = water,
                HelpMinutes = _town.Balance.RescueMinutes,
                AloneMinutes = _town.Balance.SelfRescueMinutes,
                Helped = (helper, end) =>
                {
                    foreach (var t in Carried(helper).ToList())
                    {
                        Wet(t, place.Id, spot.Id, end);
                    }

                    LoseAttached(helper, "V1", "handgelenk", place.Id, spot.Id, end);
                    LoseAttached(helper, "V1", "locker", place.Id, spot.Id, end);
                },
                Alone = () =>
                {
                    var rescue = Add(Rules.PetSelfRescue, pet.Animal.Id, place.Id, [water], spot.Id);
                    foreach (var t in Worn(pet).Where(t => _town.Kind(t.Item.Item).Attach == "hals").ToList())
                    {
                        Lose(t, "V3", pet.Animal.Id, place.Id, spot.Id, [rescue]);
                    }
                },
            });
        }

        private void RunTrouble(Trouble t)
        {
            if (t.Over)
            {
                return;
            }

            if (t.Helper is { } helper)
            {
                if (_now >= helper.Until)
                {
                    t.Over = true;
                    helper.LastEvent = Add(Rules.HelpEnd, helper.Resident.Id, t.Place, [t.HelpEvent], t.Spot, others: [t.Subject]);
                    helper.Mode = helper.ModeAfterHelp;
                    helper.Until = _now + _town.Balance.RecoverMinutes + helper.RestAfterHelp;
                    t.Helped(helper, helper.LastEvent);
                }
            }
            else if (_now >= t.Since + t.AloneMinutes)
            {
                t.Over = true;
                t.Alone();
            }
        }

        private void FindHelper(Trouble t)
        {
            if (t.Over || t.Helper is not null)
            {
                return;
            }

            var helper = _actors.FirstOrDefault(a =>
                a.Place == t.Place && a.Resident.Id != t.Owner
                && a.Mode is Mode.Crossing or Mode.Staying
                && (a.Resident.Traits.Contains("hilft_immer") || !InHurry(a)));
            if (helper is null)
            {
                return;
            }

            t.Helper = helper;
            helper.ModeAfterHelp = helper.Mode;
            helper.RestAfterHelp = Math.Max(0, helper.Until - _now);
            helper.Mode = Mode.Helping;
            helper.Until = _now + t.HelpMinutes;
            t.HelpEvent = helper.LastEvent = Add(Rules.HelpStart, helper.Resident.Id, t.Place, [helper.LastEvent, t.Event], t.Spot, others: [t.Subject]);
        }

        private void LoseAttached(Actor a, string rule, string attach, int place, int? spot, int cause)
        {
            foreach (var t in Carried(a).Where(t => _town.Kind(t.Item.Item).Attach == attach).ToList())
            {
                Lose(t, rule, a.Resident.Id, place, spot, [cause]);
            }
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

            return ActualDeparture(ride.Line, ride.Departure) - arrival < _town.Balance.HurryBufferMinutes;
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
                    DelayBus(a.Resident.Id, Clock.Parse(card.Value), id);
                    if (a.Open.FirstOrDefault(p => IsUnderway(a, p, Clock.Parse(card.Value))) is { } plan)
                    {
                        a.Delay[plan.Id] = (a.DepartOf(plan) - plan.Depart + _town.Balance.DelayMinutes, id);
                    }

                    break;
                default:
                    throw new NotSupportedException("„Verbinden“ kommt mit Akt 2");
            }
        }

        /// <summary>Hält man den Fahrer auf, fährt der Bus später, mit dem er zu dieser Zeit unterwegs wäre.</summary>
        private void DelayBus(int driver, int minute, int eventId)
        {
            foreach (var line in _town.Lines.Where(l => l.Driver == driver))
            {
                foreach (var d in line.Departures)
                {
                    var actual = ActualDeparture(line.Id, d);
                    if (actual > _now && minute >= actual && minute <= actual + line.TravelMinutes)
                    {
                        _busDelay[(line.Id, d)] = (actual - d + _town.Balance.DelayMinutes, eventId);
                        return;
                    }
                }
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
            var from = a.Place != 0 ? a.Place
                : a.Mode == Mode.Away ? _town.Place(_town.Lines.First(l => l.Id == a.Ride!.Line).Stops[^1]).Id
                : a.Route!.Places[^1];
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
