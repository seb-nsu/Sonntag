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
        public bool Detour;                                                          // geht gerade um die gesperrte Brücke herum
        public int? WrongBag;                                                        // Ereignis der Verwechslung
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
        public bool NeedsNoHelp { get; init; }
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
        private readonly Dictionary<int, Actor> _byId;
        private readonly List<Pet> _pets;
        private readonly List<Trouble> _troubles = [];
        private readonly Dictionary<(int Line, int Departure), (int Minutes, int EventId)> _busDelay = [];
        private readonly HashSet<int> _delivered = [];
        private readonly Dictionary<int, int> _waits = [];                          // Termin → Ereignis, nach dem die andere Person wartet
        private readonly Dictionary<int, int> _pickedUp = [];                       // Lieferung → Ereignis
        private readonly SortedDictionary<int, int> _blocked = [];                  // Ort → Ereignis
        private readonly List<(int From, Actor A, Actor B, int Event)> _meetings = [];
        private int? _reportHanded;
        private int? _reportMissing;
        private int? _sentBack;
        private int? _closed;
        private int? _repaired;
        private int? _parade;
        private (int Minutes, int EventId)? _rehearsalDelay;
        private bool _rehearsed;
        private bool _rehearsalFailed;
        private int? _warned;                                                       // Anruf, nach dem das Fest umziehen soll
        private int _movesAt;
        private int? _moved;
        private bool _letterRead;
        private int? _supplyArranged;
        private bool _supplyDone;
        private int? _promiseArranged;
        private readonly SortedDictionary<int, Thing> _things = [];
        private int _now;

        public DayRun(TownState town, ulong seed, IReadOnlyList<Call> calls)
        {
            _town = town;
            _seed = seed;
            _calls = calls.ToLookup(c => c.Minute);
            var plans = town.Chains.SelectMany(c => c.Plans).OrderBy(p => p.Depart).ThenBy(p => p.Id).ToList();
            _actors = [.. town.Residents.Select(r => new Actor(r, town.Place(r.Home).Id, plans.Where(p => p.Actor == r.Id)))];
            _byId = _actors.ToDictionary(a => a.Resident.Id);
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

            foreach (var r in town.Chains.Select(c => c.Report).OfType<Report>())
            {
                _things.Add(r.StrangersThing.Id, new Thing(r.StrangersThing, r.StrangerId));
                _things.Add(r.Slip.Id, new Thing(r.Slip, r.Courier));
            }

            foreach (var r in town.Chains.Select(c => c.Rehearsal).OfType<Rehearsal>())
            {
                _things.Add(r.LeftBehind.Id, new Thing(r.LeftBehind, r.Leader));
            }

            foreach (var l in town.Chains.Select(c => c.Letter).OfType<Letter>())
            {
                _things.Add(l.LeftBehind.Id, new Thing(l.LeftBehind, l.Recipient));
            }

            foreach (var m in town.Chains.Select(c => c.Market).OfType<Market>())
            {
                _things.Add(m.LeftBehind.Id, new Thing(m.LeftBehind, m.Builder));
            }

            foreach (var s in town.Chains.Select(c => c.Supply).OfType<Supply>())
            {
                _things.Add(s.LeftBehind.Id, new Thing(s.LeftBehind, s.Waiting));
            }

            foreach (var s in town.Chains.Select(c => c.Signal).OfType<Signal>())
            {
                _things.Add(s.LeftBehind.Id, new Thing(s.LeftBehind, s.Keeper));
            }

            foreach (var p in town.Chains.Select(c => c.Promise).OfType<Promise>())
            {
                _things.Add(p.LeftBehind.Id, new Thing(p.LeftBehind, p.Waiting));
            }

            foreach (var i in town.Chains.Select(c => c.Own).OfType<Own>().SelectMany(o => new[] { o.Slip, o.Ticket }))
            {
                _things.Add(i.Id, new Thing(i, 0));
            }

            foreach (var p in town.Chains.Select(c => c.Parade).OfType<Parade>())
            {
                _things.Add(p.Keepsake.Id, new Thing(p.Keepsake, p.Parent));
                _things.Add(p.Picture.Id, new Thing(p.Picture, p.Parent));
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
                RunMeetings();
                RunReport();
                RunRehearsal();
                RunLetter();
                RunSupply();
                RunRepairs();
                RunPromise();
                MoveFestival();
                RunFestival();
                BreakStall();
                BreakBridge();
                RunOwn();
                RunSignal();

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

            while (a.Mode == Mode.Idle && a.Open.Count > 0 && _now >= StartOf(a, a.Open[0]))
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

        /// <summary>Wann die Person wirklich losgeht. Ohne ihre Uhr merkt sie zu spät, dass es Zeit ist.</summary>
        private int StartOf(Actor a, PlanEntry plan) => a.DepartOf(plan) + (LostWatch(plan) is null ? 0 : _town.Balance.WithoutWatchMinutes)
            - (a.Avoid.ContainsKey(_town.Place(_town.Day.Bridge.Place).Id) ? plan.Ahead : 0);

        private int? LostWatch(PlanEntry plan) =>
            plan.Watch is { } id && _things[id].Lost ? _losses.First(l => l.Item.Id == id).EventId : null;

        private void SetOff(Actor a)
        {
            var plan = a.Open[0];
            a.Open.RemoveAt(0);
            var causes = new List<int> { a.LastEvent };
            if (a.Delay.TryGetValue(plan.Id, out var delay))
            {
                causes.Add(delay.EventId);
            }

            if (LostWatch(plan) is { } watch)
            {
                causes.Add(watch);
            }

            if (TargetOf(a, plan) is not { } target)
            {
                a.LastEvent = Add(Rules.SkipPlan, a.Resident.Id, a.Place, [.. causes, a.Avoid[_town.Place(plan.Place).Id]]);
                return;
            }

            a.Current = plan;
            a.Route = RouteFinder.Find(_town, a.Place, target, a.Avoid.Keys);
            a.Step = 0;
            a.Detour = false;
            var unwarned = RouteFinder.Find(_town, a.Place, _town.Place(plan.Place).Id, []);
            var bridge = _town.Place(_town.Day.Bridge.Place).Id;
            if (_closed is { } closed && _repaired is null && unwarned.Places.Skip(1).SkipLast(1).Contains(bridge))
            {
                a.Route = RouteFinder.Find(_town, a.Place, target, [.. a.Avoid.Keys, bridge]);
                a.Detour = true;
                causes.Add(Add(Rules.Detour, a.Resident.Id, a.Place, [closed, a.LastEvent]));
            }

            if (!unwarned.Places.SequenceEqual(a.Route.Places))
            {
                causes.AddRange(a.Avoid.Where(w => unwarned.Places.Contains(w.Key)).Select(w => w.Value));
            }

            a.LastEvent = Add(Rules.Depart, a.Resident.Id, a.Place, causes);
            SwapBags(a);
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

            // Wer zu einer geplatzten Probe kommt, trifft niemanden mehr und geht gleich weiter.
            if (_rehearsalFailed && _town.Parts.Rehearsal.Any(r => r.Player == a.Resident.Id && _town.Place(r.Place).Id == a.Place))
            {
                a.Until = _now;
            }
        }

        // ---- Fahrplan ----
        private void RunTimetable()
        {
            foreach (var line in _town.Lines)
            {
                foreach (var departure in line.Departures)
                {
                    if (ActualDeparture(line.Id, departure) == _now)
                    {
                        RunBus(line, departure);
                    }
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
                foreach (var crew in _town.Parts.Crews.Where(c => c.Line == line.Id && c.Departure == departure))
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
            if (a.Mode != Mode.Staying && a.Mode != Mode.Idle || a.ArrivedAt != _now || a.Current?.Due is not { } due || _now <= due || _waits.ContainsKey(a.Current.Id))
            {
                return;
            }

            var spot = SpotOf(a.Current, a.Place);
            a.LastEvent = Add(Rules.TooLate, a.Resident.Id, a.Place, [a.LastEvent], spot, state: Clock.Format(due));
            if (a.Current.OnlyAfterDetour && !a.Detour)
            {
                return;
            }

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
            foreach (var d in _town.Parts.Deliveries)
            {
                if (_now < d.From || _now > d.Until || _delivered.Contains(d.Id))
                {
                    continue;
                }

                var place = _town.Place(d.Place);
                var spot = place.Spots.First(s => s.Key == d.Spot).Id;
                var recipient = _byId[d.Recipient];
                if (recipient.Place == place.Id && recipient.Mode is Mode.Staying or Mode.Idle)
                {
                    _delivered.Add(d.Id);
                    _pickedUp[d.Id] = recipient.LastEvent = Add(Rules.PickUp, d.Recipient, place.Id, [0, recipient.LastEvent], spot);
                }
                else if (_now == d.Until)
                {
                    _delivered.Add(d.Id);
                    var back = Add(Rules.SendBack, d.Keeper, place.Id, [0, recipient.LastEvent], spot);
                    _sentBack = back;
                    Lose(_things[d.Slip.Id], "V7", d.Recipient, place.Id, spot, [back]);
                }
            }
        }

        // ---- Taschen, Treffen und das Gutachten ----
        /// <summary>Wer zuerst geht, greift nach der falschen von zwei gleichen Taschen. Wer an seine erinnert ist, passt auf.</summary>
        private void SwapBags(Actor a)
        {
            Thing? Bag(Actor x) => Carried(x).FirstOrDefault(t => _town.Kind(t.Item.Item).LooksAlike);
            if (a.WrongBag is not null || Bag(a) is not { Safe: false } mine)
            {
                return;
            }

            var other = _actors.FirstOrDefault(b => b != a && b.WrongBag is null && b.Place == a.Place && b.Mode == Mode.Staying
                && Bag(b) is { Safe: false } bag && bag.Item.Item == mine.Item.Item);
            if (other is not null)
            {
                a.LastEvent = Add(Rules.BagSwapped, a.Resident.Id, a.Place, [a.LastEvent, other.LastEvent], others: [other.Resident.Id]);
                (a.WrongBag, other.WrongBag) = (a.LastEvent, a.LastEvent);
            }
        }

        /// <summary>Zwei Verbundene sprechen miteinander, sobald beide Zeit haben. Vertauschtes geht dabei zurück.</summary>
        private void RunMeetings()
        {
            if (_meetings.Count == 0)
            {
                return;
            }

            foreach (var m in _meetings.Where(m => _now >= m.From && CanTalk(m.A) && CanTalk(m.B)).ToList())
            {
                _meetings.Remove(m);
                var talk = Add(Rules.Meet, m.A.Resident.Id, m.A.Place, [m.Event, m.A.LastEvent, m.B.LastEvent], others: [m.B.Resident.Id]);
                var alike = _things.Values.Where(t => (t.Owner == m.A.Resident.Id || t.Owner == m.B.Resident.Id) && _town.Kind(t.Item.Item).LooksAlike).ToList();
                if (alike.Select(t => t.Owner).Distinct().Count() == 2)
                {
                    // Wer hört, dass der andere die gleiche Tasche hat, sieht genau hin.
                    alike.ForEach(t => t.Safe = true);
                }

                if (m.A.WrongBag is { } swap && m.B.WrongBag == swap)
                {
                    m.A.LastEvent = m.B.LastEvent = Add(Rules.BagReturned, m.A.Resident.Id, m.A.Place, [talk, swap], others: [m.B.Resident.Id]);
                    (m.A.WrongBag, m.B.WrongBag) = (null, null);
                }

                Arrange(m.A, m.B, talk);
            }
        }

        private static bool HasTime(Actor a) => a.Mode is Mode.Idle or Mode.Staying;

        /// <summary>Wer mit einer Panne festsitzt, kann immerhin telefonieren.</summary>
        private static bool CanTalk(Actor a) => HasTime(a) || a.Mode == Mode.Stranded;

        /// <summary>V10: Fremdes aus der vertauschten Tasche bleibt liegen. V11: Ohne Gutachten bleibt der Besucherzettel im Rathaus.</summary>
        private void RunReport()
        {
            foreach (var r in _town.Parts.Report)
            {
                var courier = _byId[r.Courier];
                if (_now == r.OpensBag && courier is { WrongBag: { } swap, Mode: Mode.Staying })
                {
                    var spot = FirstSpot(courier.Place);
                    courier.LastEvent = Add(Rules.BagOpened, r.Courier, courier.Place, [swap, courier.LastEvent], spot);
                    Lose(_things[r.StrangersThing.Id], "V10", r.StrangerId, courier.Place, spot, [courier.LastEvent]);
                }

                var place = _town.Place(r.Place);
                var desk = place.Spots.First(s => s.Key == r.Spot).Id;
                var there = courier.Place == place.Id && HasTime(courier);
                if (_reportHanded is null && _reportMissing is null && there && courier.WrongBag is null && _now <= r.Deadline)
                {
                    _reportHanded = courier.LastEvent = Add(Rules.ReportHanded, r.Courier, place.Id, [courier.LastEvent], desk);
                    var bridge = _town.Place(_town.Day.Bridge.Place);
                    _closed = Add(Rules.BridgeClosed, 0, bridge.Id, [_reportHanded.Value], bridge.Spots.First(s => s.Key == _town.Day.Bridge.Spot).Id);
                }
                else if (_reportHanded is null && _reportMissing is null && _now >= r.Deadline && (there || _now == r.Deadline))
                {
                    _reportMissing = Add(Rules.ReportMissing, r.Courier, place.Id,
                        courier.WrongBag is { } wrong ? [0, wrong, courier.LastEvent] : [0, courier.LastEvent], desk);
                    if (there)
                    {
                        Lose(_things[r.Slip.Id], "V11", r.Courier, place.Id, desk, [_reportMissing.Value]);
                        if (_now == r.Deadline)
                        {
                            courier.LastEvent = Add(Rules.ReportSearch, r.Courier, place.Id, [_reportMissing.Value], desk);
                            courier.Mode = Mode.Searching;
                            courier.Until = _now + _town.Balance.SearchMinutes;
                        }
                    }
                }
            }
        }

        // ---- Der Nachmittag ----
        /// <summary>V15: Fehlt der Spieler, wenn die Probe beginnt, lässt der Leiter seinen Stab liegen.</summary>
        private void RunRehearsal()
        {
            foreach (var r in _town.Parts.Rehearsal)
            {
                if (_rehearsed || _now != r.Start + (_rehearsalDelay?.Minutes ?? 0))
                {
                    continue;
                }

                _rehearsed = true;
                var place = _town.Place(r.Place);
                var leader = _byId[r.Leader];
                var player = _byId[r.Player];
                if (leader.Place != place.Id)
                {
                    continue;
                }

                var spot = place.Spots.First(s => s.Key == r.Spot).Id;
                var there = player.Place == place.Id;
                int[] causes = _rehearsalDelay is { } delay ? [0, player.LastEvent, leader.LastEvent, delay.EventId] : [0, player.LastEvent, leader.LastEvent];
                var begins = Add(there ? Rules.RehearsalWorks : Rules.RehearsalFails, r.Player, place.Id, causes, spot);
                if (there)
                {
                    player.LastEvent = begins;
                }
                else
                {
                    _rehearsalFailed = true;
                    Lose(_things[r.LeftBehind.Id], "V15", r.Leader, place.Id, spot, [begins]);
                }
            }
        }

        /// <summary>V16: Kommt der Brief an, legt der Empfänger sein Schild ab.</summary>
        private void RunLetter()
        {
            foreach (var l in _town.Parts.Letter)
            {
                if (_letterRead)
                {
                    continue;
                }

                var place = _town.Place(l.Place);
                var sender = _byId[l.Sender];
                var recipient = _byId[l.Recipient];
                if (sender.Place != place.Id || recipient.Place != place.Id || !HasTime(sender) || Carried(sender).All(t => t.Item.Id != l.Item))
                {
                    continue;
                }

                _letterRead = true;
                var spot = place.Spots.First(s => s.Key == l.Spot).Id;
                recipient.LastEvent = Add(Rules.LetterArrives, l.Recipient, place.Id, [sender.LastEvent, recipient.LastEvent], spot, l.Item, others: [l.Sender]);
                Lose(_things[l.LeftBehind.Id], "V16", l.Recipient, place.Id, spot, [recipient.LastEvent]);
            }
        }

        // ---- Die Lieferung, auf die jemand wartet ----
        /// <summary>
        /// Hört der Wartende vom liegengebliebenen Fahrer selbst, was los ist, holt er die Ware ab, wenn die Zeit noch reicht.
        /// Wer mit der Gutachterin spricht, meidet danach die Brücke. Wer mit dem Handwerker spricht, bringt die Arbeit dorthin, wo er ist.
        /// </summary>
        private void Arrange(Actor a, Actor b, int talk)
        {
            foreach (var r in _town.Parts.Report)
            {
                if (a.Resident.Id == r.Courier || b.Resident.Id == r.Courier)
                {
                    (a.Resident.Id == r.Courier ? b : a).Avoid.TryAdd(_town.Place(_town.Day.Bridge.Place).Id, talk);
                }
            }

            foreach (var p in _town.Parts.Promise)
            {
                int[] both = [a.Resident.Id, b.Resident.Id];
                if (both.Contains(p.Maker) && both.Contains(p.Waiting) && _promiseArranged is null && _now <= p.At)
                {
                    _promiseArranged = Add(Rules.PromiseArranged, p.Waiting, _byId[p.Waiting].Place, [talk], others: [p.Maker]);
                }
            }

            foreach (var (late, patient) in new[] { (a, b), (b, a) })
            {
                foreach (var plan in _town.Parts.Plans.Where(p => p.Actor == late.Resident.Id && p.AwaitedBy == patient.Resident.Id && _now <= p.Due && !_waits.ContainsKey(p.Id)))
                {
                    _waits[plan.Id] = Add(Rules.WillWait, patient.Resident.Id, patient.Place, [talk], others: [late.Resident.Id]);
                }
            }

            foreach (var s in _town.Parts.Supply)
            {
                var (carrier, waiting) = a.Resident.Id == s.Carrier ? (a, b) : (b, a);
                if (carrier.Resident.Id == s.Carrier && waiting.Resident.Id == s.Waiting && carrier.Mode == Mode.Stranded && _supplyArranged is null && _now + s.FetchMinutes <= s.Until)
                {
                    _supplyArranged = Add(Rules.SupplyArranged, s.Waiting, waiting.Place, [talk, carrier.LastEvent], others: [s.Carrier]);
                }
            }
        }

        /// <summary>V19: Kommt die Ware nicht, gibt der Wartende auf und lässt seine Tafel liegen.</summary>
        private void RunSupply()
        {
            foreach (var s in _town.Parts.Supply)
            {
                if (_supplyDone || _now < s.Until)
                {
                    continue;
                }

                var place = _town.Place(s.Place);
                var waiting = _byId[s.Waiting];
                if (waiting.Place != place.Id || !HasTime(waiting))
                {
                    continue;
                }

                _supplyDone = true;
                var spot = place.Spots.First(x => x.Key == s.Spot).Id;
                var carrier = _byId[s.Carrier];
                var brought = _events.FirstOrDefault(e => e.RuleId == Rules.Arrive && e.ActorId == s.Carrier && e.PlaceId == place.Id)?.Id;
                if ((brought ?? _supplyArranged) is { } goods)
                {
                    Add(Rules.SupplyArrives, s.Waiting, place.Id, [goods, waiting.LastEvent], spot, others: [s.Carrier]);
                    continue;
                }

                var missing = Add(Rules.SupplyMissing, s.Carrier, place.Id, [0, carrier.LastEvent, waiting.LastEvent], spot, others: [s.Waiting]);
                Lose(_things[s.LeftBehind.Id], "V19", s.Waiting, place.Id, spot, [missing]);
            }
        }

        /// <summary>V21: Wer die Bolzen hat und die gesperrte Brücke reparieren soll, ist nicht in der Werkstatt. Wer dort wartet, lässt sein Stück vor der Tür.</summary>
        private void RunRepairs()
        {
            foreach (var r in _town.Parts.Repair)
            {
                var worker = _byId[r.Worker];
                if (worker.Current?.Id != r.Plan)
                {
                    continue;
                }

                var place = _town.Place(r.Place);
                if (worker.Place == place.Id && worker.Mode == Mode.Staying && _things[r.Item].States.Remove(Rules.Defect))
                {
                    worker.LastEvent = Add(Rules.RepairDone, r.Worker, place.Id, [worker.LastEvent], place.Spots.First(s => s.Key == r.Spot).Id, r.Item, others: [_things[r.Item].Owner]);
                }
            }
        }

        /// <summary>Warum etwas noch kaputt ist: Wer es richten wollte, ist nicht da. Ohne Uhr merkt er es nicht einmal.</summary>
        private int NotRepaired(Thing broken)
        {
            if (_town.Parts.Repair.FirstOrDefault(r => r.Item == broken.Item.Id) is not { } repair)
            {
                return 0;
            }

            var place = _town.Place(repair.Place);
            var worker = _byId[repair.Worker];
            var causes = new List<int> { worker.LastEvent };
            if (LostWatch(_town.Parts.Plans.First(p => p.Id == repair.Plan)) is { } watch)
            {
                causes.Add(watch);
            }

            return Add(Rules.RepairMissing, repair.Worker, place.Id, causes, place.Spots.First(s => s.Key == repair.Spot).Id, repair.Item, others: [broken.Owner]);
        }

        private void RunPromise()
        {
            foreach (var p in _town.Parts.Promise.Where(p => p.At == _now))
            {
                var place = _town.Place(p.Place);
                var waiting = _byId[p.Waiting];
                if (waiting.Place != place.Id || _closed is not { } closed || !_pickedUp.TryGetValue(p.Delivery, out var bolts))
                {
                    continue;
                }

                var spot = place.Spots.First(x => x.Key == p.Spot).Id;
                if (_promiseArranged is { } talk)
                {
                    Add(Rules.PromiseKept, p.Maker, _town.Place(_town.Day.Bridge.Place).Id, [talk, closed, bolts], others: [p.Waiting]);
                    continue;
                }

                var missed = Add(Rules.PromiseMissed, p.Maker, place.Id, [closed, bolts, waiting.LastEvent], spot, others: [p.Waiting]);
                Lose(_things[p.LeftBehind.Id], "V21", p.Waiting, place.Id, spot, [missed]);
            }
        }

        // ---- Der eigene Fundzettel ----
        private void RunOwn()
        {
            foreach (var o in _town.Parts.Own)
            {
                var place = _town.Place(o.Place).Id;
                if (_now == o.SlipAt)
                {
                    Lose(_things[o.Slip.Id], "V18", 0, place, null, [Add(Rules.OwnSlip, 0, place, [0])]);
                }

                if (_now == o.TicketAt && Outcomes.Of(new DayResult(_town, new EventLog(_events), _losses)) == Outcome.Festival)
                {
                    Lose(_things[o.Ticket.Id], "V18", 0, place, null, [Add(Rules.OwnTicket, 0, place, [_parade!.Value, _repaired!.Value])]);
                }
            }
        }

        /// <summary>V20: Wer seine Stelle verloren hat, gibt kein Signal mehr. Seine Kelle bleibt am Bahnsteig, der Zug fährt nicht ab.</summary>
        private void RunSignal()
        {
            foreach (var s in _town.Parts.Signal)
            {
                if (_town.Parts.Own.All(o => o.TrainAt != _now) || _events.FirstOrDefault(e => e.RuleId == Rules.LetterArrives && e.ActorId == s.Keeper) is not { } letter)
                {
                    continue;
                }

                var place = _town.Place(s.Place);
                var spot = place.Spots.First(x => x.Key == s.Spot).Id;
                Lose(_things[s.LeftBehind.Id], "V20", s.Keeper, place.Id, spot, [Add(Rules.TrainWaits, s.Keeper, place.Id, [letter.Id], spot)]);
            }
        }

        // ---- Der Marktplatz ----
        private void MoveFestival()
        {
            foreach (var m in _town.Parts.Market)
            {
                if (_moved is null && _warned is { } call && _now == _movesAt)
                {
                    _moved = Add(Rules.FestivalMoves, m.Listener, _town.Place(m.Place).Id, [call]);
                }
            }
        }

        /// <summary>V17: Ohne Werkzeug sind die Schrauben nur von Hand angezogen, und der Stand gibt nach.</summary>
        private void BreakStall()
        {
            foreach (var m in _town.Parts.Market)
            {
                if (_moved is { } moved && _now == m.BreaksAt && _things[m.Tool].Lost)
                {
                    var place = _town.Place(m.Place);
                    var spot = place.Spots.First(s => s.Key == m.Spot).Id;
                    var tool = _losses.First(l => l.Item.Id == m.Tool).EventId;
                    var breaks = Add(Rules.StallBreaks, m.Builder, place.Id, [moved, _parade!.Value, tool], spot);
                    Lose(_things[m.LeftBehind.Id], "V17", m.Builder, place.Id, spot, [breaks]);
                }
            }
        }

        // ---- Umzug und Brücke ----
        private void RunFestival()
        {
            foreach (var p in _town.Parts.Parade.Where(p => _now == p.RepairedAt || _now == p.Start || _now == p.PictureAt))
            {
                var bridge = _town.Place(_town.Day.Bridge.Place);
                var spot = bridge.Spots.First(s => s.Key == _town.Day.Bridge.Spot).Id;
                var street = _town.Place(p.Street).Id;
                int? blocked = _blocked.TryGetValue(street, out var b) ? b : null;
                if (_now == p.RepairedAt && _closed is { } closed && _pickedUp.TryGetValue(p.Delivery, out var bolts))
                {
                    _repaired = Add(Rules.BridgeRepaired, p.Mechanic, bridge.Id, [closed, bolts], spot);
                }

                if (_now == p.Start)
                {
                    // Ohne gesperrte Brücke gehen auch bei freier Straße die Zuschauer über sie zum Festplatz.
                    _parade = _moved is { } moved ? Add(Rules.ParadeMarket, 0, _events[moved].PlaceId, [0, moved]) : (_closed, _repaired, blocked) switch
                    {
                        (not null, not null, null) => Add(Rules.ParadeStreet, 0, street, [0, _repaired.Value]),
                        (not null, _, _) => Add(Rules.ParadeCancelled, 0, street,
                            [.. new[] { _closed, blocked, _repaired is null ? _sentBack : null }.OfType<int>()]),
                        (null, _, not null) => Add(Rules.ParadeBridge, 0, bridge.Id, [0, blocked.Value], spot),
                        _ => Add(Rules.ParadeStreet, 0, street, [0]),
                    };
                }

                if (_now == p.PictureAt && _events[_parade!.Value].RuleId == Rules.ParadeCancelled)
                {
                    var paints = Add(Rules.ChildPaints, p.Parent, 0, [_parade.Value]);
                    Lose(_things[p.Picture.Id], "V13", p.Parent, bridge.Id, null, [paints]);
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
            var fail = Add(Rules.ItemFails, a.Resident.Id, from, [NotRepaired(broken), a.LastEvent], item: broken.Item.Id, state: broken.Item.Item);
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
            if (_town.Kind(broken.Item.Item).BlocksRoad)
            {
                // V12: Beim Umladen bleibt liegen, was in der Tasche steckt. Der Wagen steht dort bis zum Abend.
                a.LastEvent = _blocked[from] = Add(Rules.RoadBlocked, a.Resident.Id, from, [fail], spot);
                a.Mode = Mode.Stranded;
                _troubles.Add(new Trouble
                {
                    Subject = a.Resident.Id, Owner = a.Resident.Id, Place = from, Spot = spot, Since = _now, Event = a.LastEvent,
                    HelpMinutes = 0, AloneMinutes = _town.Balance.UnloadMinutes, NeedsNoHelp = true, Helped = (_, _) => { },
                    Alone = () =>
                    {
                        a.LastEvent = Add(Rules.Unloads, a.Resident.Id, from, [a.LastEvent], spot);
                        LoseAttached(a, "V12", "tasche", from, spot, a.LastEvent);
                    },
                });
                return;
            }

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
            if (t.Over || t.NeedsNoHelp || t.Helper is not null)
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
            // Eine Erinnerung an die Mütze rettet niemanden auf der Brücke, und wer etwas mit Absicht liegen lässt, vergisst es nicht.
            if ((t.Safe && !_town.Kind(t.Item.Item).LeftOnPurpose && rule is not ("V14" or "V15" or "V16" or "V17" or "V19" or "V20")) || !StableHash.Roll(_town.Balance.LossPermille[rule], _seed, actor, rule, t.Item.Id))
            {
                return;
            }

            t.Lost = true;
            _losses.Add(new Loss(t.Item, t.Owner, _now, Add(Rules.ItemLost, actor, place, causes, spot, t.Item.Id, state: rule)));
        }

        // ---- Anrufe ----
        private void Apply(Call call)
        {
            var a = _byId[call.ResidentId];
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
                    if (_warned is null && card.Value == _town.Day.Bridge.Place
                        && _town.Parts.Market.FirstOrDefault(m => m.Listener == a.Resident.Id) is { } market
                        && _now + market.SpreadMinutes <= market.LatestMove)
                    {
                        (_warned, _movesAt) = (id, _now + market.SpreadMinutes);
                    }

                    break;
                case CallIntent.Remind:
                    foreach (var t in _things.Values.Where(t => t.Owner == a.Resident.Id && t.Item.Item == card.Value && !t.Lost))
                    {
                        t.Safe = true;
                    }

                    break;
                case CallIntent.Delay:
                    DelayBus(a.Resident.Id, Clock.Parse(card.Value), id);
                    if (!_rehearsed && _town.Chains.Any(c => c.Rehearsal is { } r && r.Leader == a.Resident.Id && r.Start == Clock.Parse(card.Value)))
                    {
                        _rehearsalDelay = ((_rehearsalDelay?.Minutes ?? 0) + _town.Balance.DelayMinutes, id);
                    }

                    if (a.Open.FirstOrDefault(p => !p.OnTheMinute && IsUnderway(a, p, Clock.Parse(card.Value))) is { } plan)
                    {
                        a.Delay[plan.Id] = (a.DepartOf(plan) - plan.Depart + _town.Balance.DelayMinutes, id);
                    }

                    break;
                default:
                    if (_actors.FirstOrDefault(x => x.Resident.Key == card.Value && x != a) is { } other)
                    {
                        _meetings.Add((_now + _town.Balance.ConnectMinutes, a, other, id));
                    }

                    break;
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

            var start = StartOf(a, plan);
            var from = a.Place != 0 ? a.Place
                : a.Mode == Mode.Away ? _town.Place(_town.Lines.First(l => l.Id == a.Ride!.Line).Stops[^1]).Id
                : a.Route!.Places[^1];
            var route = RouteFinder.Find(_town, from, target, a.Avoid.Keys);
            var end = start + route.WalkMinutes.Sum() + route.Places.Skip(1).SkipLast(1).Sum(p => _town.Place(p).CrossMinutes);
            return minute >= start && minute <= Math.Max(end, plan.Ride?.Departure ?? 0);
        }

        /// <summary>Um 16 Uhr hält die Brücke nur, wenn sie rechtzeitig repariert ist.</summary>
        private void BreakBridge()
        {
            var bridge = _town.Day.Bridge;
            if (_now != bridge.Minute)
            {
                return;
            }

            var place = _town.Place(bridge.Place);
            var spot = place.Spots.First(s => s.Key == bridge.Spot).Id;
            if (_repaired is { } repaired)
            {
                Add(Rules.BridgeHolds, 0, place.Id, [repaired], spot);
                return;
            }

            var collapse = Add(Rules.BridgeCollapse, 0, place.Id, [0, .. new[] { _parade, _reportMissing, _sentBack }.OfType<int>()], spot);
            foreach (var p in _town.Parts.Parade.Where(_ => _closed is null && _moved is null))
            {
                // V14: Die Mütze treibt den Fluss hinunter.
                Lose(_things[p.Keepsake.Id], "V14", p.Parent, place.Id, spot, [collapse]);
            }
        }
    }
}
