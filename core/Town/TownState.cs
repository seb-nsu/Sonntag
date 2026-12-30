namespace Sonntag.Core.Town;

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sonntag.Core.Clues;
using Sonntag.Core.Items;
using Sonntag.Core.Loop;
using Sonntag.Core.Notebook;
using Sonntag.Core.Plans;

/// <summary>Alle Daten der Stadt, unveränderlich. Listen sind nach Kennung sortiert, Verweise beim Laden geprüft.</summary>
public sealed class TownState
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Dictionary<string, Place> _placesByKey;
    private readonly Dictionary<string, ItemKind> _kindsByKey;
    private readonly Dictionary<int, Place> _placesById;
    private readonly Dictionary<int, Resident> _residentsById;

    public IReadOnlyList<Resident> Residents { get; }
    public IReadOnlyList<Animal> Animals { get; }
    public IReadOnlyList<Place> Places { get; }
    public IReadOnlyList<PathEdge> Paths { get; }
    public IReadOnlyList<BusLine> Lines { get; }
    public IReadOnlyList<ItemKind> ItemKinds { get; }
    public IReadOnlyList<Stray> Strays { get; }
    public IReadOnlyList<Chain> Chains { get; }
    public ChainParts Parts { get; }

    /// <summary>Schon gesuchte Wege. Die Stadt ändert sich nie, also gilt ein Weg für alle Tage.</summary>
    internal ConcurrentDictionary<(int From, int To, string Avoid), Route> Routes { get; } = [];
    public IReadOnlyList<ChainEntry> Notebook { get; }
    public Balance Balance { get; }

    /// <summary>Aufgaben nach dem wahren Ende.</summary>
    public IReadOnlyList<Shift> Shifts { get; }
    public DayFrame Day { get; }

    /// <param name="read">Liefert den Inhalt einer Datei unter game/data. So lädt auch Godot aus res://.</param>
    /// <param name="chains">Schlüssel der Ketten, etwa „nasse-uhr“.</param>
    public TownState(Func<string, string> read, IEnumerable<string> chains)
    {
        T Load<T>(string file) =>
            JsonSerializer.Deserialize<T>(read(file), Json) ?? throw new InvalidDataException($"{file} ist leer");

        var people = Load<ResidentsFile>("residents.json");
        var map = Load<PlacesFile>("places.json");
        Residents = [.. people.Residents.OrderBy(r => r.Id)];
        Animals = [.. people.Animals.OrderBy(a => a.Id)];
        Places = [.. map.Places.OrderBy(p => p.Id)];
        Paths = map.Paths;
        Lines = [.. Load<LinesFile>("timetable.json").Lines.OrderBy(l => l.Id)];
        ItemKinds = [.. Load<ItemsFile>("items.json").Items.OrderBy(i => i.Id)];
        Strays = [.. Load<StraysFile>("strays.json").Strays.OrderBy(s => s.Minute)];
        Balance = Load<Balance>("balance.json");
        Day = Load<DayFrame>("day.json");
        Shifts = Load<ShiftsFile>("shifts.json").Shifts;

        // In der Reihenfolge des Tages, so stehen die Ketten auch im Notizbuch.
        Chains = [.. chains.Order(StringComparer.Ordinal).Select(k => Load<Chain>($"chains/{k}.json"))
            .OrderBy(c => c.Act).ThenBy(c => c.Plans.Select(p => p.Depart).DefaultIfEmpty(Day.End).Min())];
        Notebook = [.. Chains.Select(c => Load<ChainEntry>($"notebook/{c.Key}.json"))];
        _placesByKey = Places.ToDictionary(p => p.Key);
        _kindsByKey = ItemKinds.ToDictionary(i => i.Key);
        Validate();
        Parts = new ChainParts(Chains);
        _placesById = Places.ToDictionary(p => p.Id);
        _residentsById = Residents.ToDictionary(r => r.Id);
    }

    private TownState(TownState all, int act)
    {
        Residents = [.. all.Residents.Where(r => r.Act <= act).Select(r => r with { Notes = [.. r.Notes.Where(n => n.Act <= act)] })];
        Animals = all.Animals;
        Places = [.. all.Places.Where(p => p.Act <= act)];
        _placesByKey = Places.ToDictionary(p => p.Key);
        Paths = [.. all.Paths.Where(p => _placesByKey.ContainsKey(p.A) && _placesByKey.ContainsKey(p.B))];
        Lines = all.Lines;
        ItemKinds = all.ItemKinds;
        _kindsByKey = all._kindsByKey;
        Strays = [.. all.Strays.Where(s => s.Act <= act && act <= s.LastAct)];
        Chains = [.. all.Chains.Where(c => c.Act <= act)];
        Notebook = [.. all.Notebook.Where(n => Chains.Any(c => c.Key == n.Chain))];
        Balance = all.Balance;
        Shifts = all.Shifts;
        Day = all.Day;
        Validate();
        Parts = new ChainParts(Chains);
        _placesById = Places.ToDictionary(p => p.Id);
        _residentsById = Residents.ToDictionary(r => r.Id);
    }

    /// <summary>Die Stadt, wie sie der Spieler in diesem Akt kennt. Spätere Personen, Orte und Ketten gibt es darin nicht.</summary>
    public TownState ForAct(int act) => new(this, act);

    public static TownState FromDirectory(string dir) => new(
        file => File.ReadAllText(Path.Combine(dir, file)),
        Directory.GetFiles(Path.Combine(dir, "chains"), "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!));

    public Resident Resident(int id) => _residentsById[id];
    public Place Place(int id) => _placesById[id];
    public Place Place(string key) => _placesByKey[key];
    public ItemKind Kind(string key) => _kindsByKey[key];

    /// <summary>Name eines Bewohners oder Tiers.</summary>
    public string ActorName(int id) =>
        Residents.FirstOrDefault(r => r.Id == id)?.Name ?? Animals.First(a => a.Id == id).Name;

    /// <summary>Jeder Gegenstand der Stadt, auch der am Halsband eines Tiers.</summary>
    public IEnumerable<ItemInstance> AllItems => Chains.SelectMany(c => c.Items).Concat(Animals.SelectMany(a => a.Wears));

    /// <summary>Schlüssel aller Bewohner und Tiere, auf die ein Merkmal „art:wert“ passt.</summary>
    public IReadOnlyList<string> WhoHasMark(string mark) =>
        [.. Residents.Where(r => r.Marks.Contains(mark)).Select(r => r.Key),
         .. Animals.Where(a => a.Marks.Contains(mark)).Select(a => a.Key)];

    /// <summary>Alle Stellen, an denen ein Rückstand vorkommt.</summary>
    public IReadOnlyList<(Place Place, Spot Spot)> WhereIsResidue(string residue) =>
        [.. Places.SelectMany(p => p.Spots.Where(s => s.Residue == residue).Select(s => (p, s)))];

    /// <summary>Ein Tippfehler in den Daten soll beim Laden auffallen, nicht als stilles Rätsel ohne Lösung.</summary>
    private void Validate()
    {
        var errors = new List<string>();
        void Check(bool ok, string message)
        {
            if (!ok)
            {
                errors.Add(message);
            }
        }

        bool IsPlace(string key) => _placesByKey.ContainsKey(key);
        bool IsResident(int id) => Residents.Any(r => r.Id == id);
        void CheckCard(string id, string where) => Check(
            ClueCard.TryParse(id, out var c) && c.Kind switch
            {
                CardKind.Place => IsPlace(c.Value),
                CardKind.Item => _kindsByKey.ContainsKey(c.Value),
                CardKind.Person => Residents.Any(r => r.Key == c.Value) || Animals.Any(a => a.Key == c.Value),
                _ => true,
            },
            $"{where}: unbekannte Karte {id}");

        var actorIds = Residents.Select(r => r.Id).Concat(Animals.Select(a => a.Id)).ToList();
        Check(actorIds.Distinct().Count() == actorIds.Count, "Kennung von Bewohner oder Tier doppelt");
        foreach (var r in Residents)
        {
            Check(IsPlace(r.Home), $"{r.Key}: unbekannter Ort {r.Home}");
            foreach (var card in r.Notes.SelectMany(n => n.Cards))
            {
                CheckCard(card, r.Key);
            }
        }

        foreach (var a in Animals)
        {
            Check(IsResident(a.Owner), $"{a.Key}: unbekannter Halter {a.Owner}");
            Check(IsPlace(a.FavoritePlace) && Place(a.FavoritePlace).Spots.Any(s => s.Key == a.FavoriteSpot),
                $"{a.Key}: unbekannter Lieblingsort {a.FavoritePlace}.{a.FavoriteSpot}");
        }

        foreach (var p in Paths)
        {
            Check(IsPlace(p.A) && IsPlace(p.B) && p.Minutes > 0, $"Weg {p.A}–{p.B} ist ungültig");
        }

        foreach (var l in Lines)
        {
            Check(IsResident(l.Driver), $"{l.Key}: unbekannter Fahrer {l.Driver}");
            Check(l.Stops.Count > 0 && l.Stops.All(IsPlace), $"{l.Key}: unbekannte Haltestelle");
        }

        var items = AllItems.ToList();
        Check(items.Select(i => i.Id).Distinct().Count() == items.Count, "Kennung eines Gegenstands doppelt");
        foreach (var i in items)
        {
            Check(_kindsByKey.ContainsKey(i.Item), $"Gegenstand {i.Id}: unbekannte Art {i.Item}");
            Check(i.SharesPlaceWith is null || items.Any(x => x.Id == i.SharesPlaceWith && x.SharesPlaceWith is null), $"Gegenstand {i.Id}: Platz von {i.SharesPlaceWith} gibt es nicht");
        }

        foreach (var s in Strays)
        {
            Check(_kindsByKey.ContainsKey(s.Item) && items.All(i => i.Id != s.Id && i.Item != s.Item), $"Harmloses Fundstück {s.Id}: Art {s.Item} fehlt oder gehört schon zu einer Kette");
            Check(s.Minute >= Day.Start && s.Minute < s.Collected && s.Collected < Day.Bridge.Minute, $"Harmloses Fundstück {s.Id}: wird nicht vor dem Abend abgeholt");
        }

        var plans = Chains.SelectMany(c => c.Plans).ToList();
        Check(plans.Select(p => p.Id).Distinct().Count() == plans.Count, "Kennung eines Termins doppelt");
        foreach (var chain in Chains)
        {
            foreach (var p in chain.Plans)
            {
                Check(IsResident(p.Actor), $"{chain.Key}: unbekannter Bewohner {p.Actor}");
                Check(IsPlace(p.Place) && (p.Alternative is null || IsPlace(p.Alternative)), $"{chain.Key}: unbekannter Ort in Termin {p.Id}");
                Check(p.AwaitedBy is null || (IsResident(p.AwaitedBy.Value) && p.Due is not null), $"{chain.Key}: Auf Termin {p.Id} wartet niemand Bekanntes, oder die Uhrzeit fehlt");
                Check(p.Walks is null || Animals.Any(a => a.Id == p.Walks), $"{chain.Key}: unbekanntes Tier {p.Walks}");
                Check(p.Ride is null || Lines.Any(l => l.Id == p.Ride.Line && l.Stops[0] == p.Place && l.Departures.Contains(p.Ride.Departure)),
                    $"{chain.Key}: Fahrt von Termin {p.Id} steht nicht im Fahrplan");
            }

            foreach (var p in chain.Plans.Where(p => p.Spot is not null))
            {
                Check(Places.Any(x => x.Spots.Any(s => s.Key == p.Spot)), $"{chain.Key}: unbekannte Stelle {p.Spot}");
            }

            foreach (var c in chain.Crews)
            {
                Check(Lines.Any(l => l.Id == c.Line && l.Departures.Contains(c.Departure)), $"{chain.Key}: Abfahrt {Clock.Format(c.Departure)} steht nicht im Fahrplan");
            }

            foreach (var d in chain.Deliveries)
            {
                Check(IsResident(d.Keeper) && IsResident(d.Recipient), $"{chain.Key}: unbekannte Person in Lieferung {d.Id}");
                Check(IsPlace(d.Place) && Place(d.Place).Spots.Any(s => s.Key == d.Spot), $"{chain.Key}: unbekannter Ort in Lieferung {d.Id}");
            }

            if (chain.Report is { } report)
            {
                Check(IsResident(report.Courier) && IsResident(report.StrangerId), $"{chain.Key}: unbekannte Person beim Schriftstück");
                Check(IsPlace(report.Place) && Place(report.Place).Spots.Any(s => s.Key == report.Spot), $"{chain.Key}: unbekannter Ort beim Schriftstück");
            }

            if (chain.Rehearsal is { } rehearsal)
            {
                Check(IsResident(rehearsal.Leader) && IsResident(rehearsal.Player), $"{chain.Key}: unbekannte Person bei der Probe");
                Check(IsPlace(rehearsal.Place) && Place(rehearsal.Place).Spots.Any(s => s.Key == rehearsal.Spot), $"{chain.Key}: unbekannter Ort der Probe");
            }

            if (chain.Letter is { } letter)
            {
                Check(IsResident(letter.Sender) && IsResident(letter.Recipient), $"{chain.Key}: unbekannte Person beim Brief");
                Check(items.Any(i => i.Id == letter.Item), $"{chain.Key}: unbekannter Brief {letter.Item}");
                Check(IsPlace(letter.Place) && Place(letter.Place).Spots.Any(s => s.Key == letter.Spot), $"{chain.Key}: unbekannter Ort beim Brief");
            }

            if (chain.Supply is { } supply)
            {
                Check(IsResident(supply.Carrier) && IsResident(supply.Waiting), $"{chain.Key}: unbekannte Person bei der Lieferung");
                Check(IsPlace(supply.Place) && Place(supply.Place).Spots.Any(s => s.Key == supply.Spot), $"{chain.Key}: unbekannter Ort der Lieferung");
            }

            if (chain.Signal is { } signal)
            {
                Check(Chains.Any(c => c.Letter?.Recipient == signal.Keeper) && Chains.Any(c => c.Own is not null), $"{chain.Key}: Signal ohne Brief oder Zug");
                Check(IsPlace(signal.Place) && Place(signal.Place).Spots.Any(s => s.Key == signal.Spot), $"{chain.Key}: unbekannter Ort des Signals");
            }

            if (chain.Repair is { } repair)
            {
                Check(IsResident(repair.Worker), $"{chain.Key}: unbekannte Person {repair.Worker} bei der Reparatur");
                Check(AllItems.Any(i => i.Id == repair.Item) && chain.Plans.Any(p => p.Id == repair.Plan && p.Actor == repair.Worker), $"{chain.Key}: unbekannter Gegenstand oder Weg bei der Reparatur");
                Check(IsPlace(repair.Place) && Place(repair.Place).Spots.Any(s => s.Key == repair.Spot), $"{chain.Key}: unbekannter Ort der Reparatur");
            }

            if (chain.Promise is { } promise)
            {
                Check(IsResident(promise.Maker) && IsResident(promise.Waiting), $"{chain.Key}: unbekannte Person beim Versprechen");
                Check(Chains.SelectMany(c => c.Deliveries).Any(d => d.Id == promise.Delivery), $"{chain.Key}: unbekannte Lieferung {promise.Delivery}");
                Check(IsPlace(promise.Place) && Place(promise.Place).Spots.Any(s => s.Key == promise.Spot), $"{chain.Key}: unbekannter Ort des Versprechens");
            }

            if (chain.Market is { } market)
            {
                Check(IsResident(market.Listener) && IsResident(market.Builder), $"{chain.Key}: unbekannte Person auf dem Marktplatz");
                Check(items.Any(i => i.Id == market.Tool), $"{chain.Key}: unbekanntes Werkzeug {market.Tool}");
                Check(IsPlace(market.Place) && Place(market.Place).Spots.Any(s => s.Key == market.Spot), $"{chain.Key}: unbekannter Marktplatz");
            }

            if (chain.Own is { } own)
            {
                Check(IsPlace(own.Place), $"{chain.Key}: unbekannter Ort {own.Place}");
                Check(own.SlipAt < own.TicketAt && own.TicketAt < own.TrainAt && own.TrainAt < Day.End, $"{chain.Key}: Uhrzeiten in falscher Reihenfolge");
            }

            Check(chain.Epilogue is null || items.Any(i => i.Id == chain.Epilogue), $"{chain.Key}: unbekannter Gegenstand {chain.Epilogue} im Abspann");
            foreach (var s in chain.Provoked)
            {
                CheckCard(s.Card, chain.Key);
            }

            Check(chain.Plans.All(p => p.Watch is null || items.Any(i => i.Id == p.Watch)), $"{chain.Key}: unbekannte Uhr");
            if (chain.Parade is { } parade)
            {
                Check(IsResident(parade.Mechanic) && IsResident(parade.Parent), $"{chain.Key}: unbekannte Person beim Umzug");
                Check(IsPlace(parade.Street), $"{chain.Key}: unbekannte Straße {parade.Street}");
                Check(Chains.Any(c => c.Deliveries.Any(d => d.Id == parade.Delivery)), $"{chain.Key}: unbekannte Lieferung {parade.Delivery}");
            }

            Check(chain.Own is not null || IsResident(chain.Trigger.Resident), $"{chain.Key}: unbekannter Auslöser {chain.Trigger.Resident}");
            foreach (var id in chain.Losses)
            {
                Check(chain.Items.Any(i => i.Id == id), $"{chain.Key}: Verlust {id} gehört nicht zur Kette");
            }

            foreach (var pre in chain.Preconditions)
            {
                Check(items.Any(i => i.Id == pre.Item), $"{chain.Key}: unbekannter Gegenstand {pre.Item}");
                Check(Residents.Any(r => r.Notes.Any(n => n.Key == pre.Note)), $"{chain.Key}: Vermerk {pre.Note} fehlt in der Kartei (F8)");
            }

            foreach (var s in chain.Solutions.SelectMany(s => s))
            {
                CheckCard(s.Card, chain.Key);
            }
        }

        Check(IsPlace(Day.Bridge.Place) && Place(Day.Bridge.Place).Spots.Any(s => s.Key == Day.Bridge.Spot), "day.json: Brücke unbekannt");
        if (errors.Count > 0)
        {
            throw new InvalidDataException("Fehler in den Spieldaten:\n" + string.Join("\n", errors));
        }
    }

    private sealed record ResidentsFile(IReadOnlyList<Resident> Residents, IReadOnlyList<Animal> Animals);

    private sealed record PlacesFile(IReadOnlyList<Place> Places, IReadOnlyList<PathEdge> Paths);

    private sealed record LinesFile(IReadOnlyList<BusLine> Lines);

    private sealed record ShiftsFile(IReadOnlyList<Shift> Shifts);

    private sealed record StraysFile(IReadOnlyList<Stray> Strays);

    private sealed record ItemsFile(IReadOnlyList<ItemKind> Items);
}
