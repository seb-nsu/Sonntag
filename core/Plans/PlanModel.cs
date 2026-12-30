namespace Sonntag.Core.Plans;

using System.Text.Json.Serialization;
using Sonntag.Core.Calls;
using Sonntag.Core.Items;

public sealed record Ride
{
    public required int Line { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Departure { get; init; }
}

/// <summary>Ein Termin: wann die Person losgeht, wohin und was sie dabei hat.</summary>
public sealed record PlanEntry
{
    public required int Id { get; init; }
    public required int Actor { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Depart { get; init; }
    public required string Place { get; init; }
    public int Duration { get; init; }

    /// <summary>Kür: Wer vor dem Ort gewarnt ist, geht stattdessen zu Alternative oder gar nicht.</summary>
    public bool Optional { get; init; }
    public string? Alternative { get; init; }
    public Ride? Ride { get; init; }

    /// <summary>Um so viele Minuten geht früher los, wer weiß, dass er die Brücke meiden muss.</summary>
    public int Ahead { get; init; }

    /// <summary>Nur nach dem Umweg um die gesperrte Brücke bleibt hier etwas liegen. Wer aus anderem Grund zu spät kommt, nimmt es wieder mit.</summary>
    public bool OnlyAfterDetour { get; init; }

    /// <summary>Tier, das an der Leine mitgeht.</summary>
    public int? Walks { get; init; }
    public IReadOnlyList<ItemInstance> Carry { get; init; } = [];

    /// <summary>Stelle, an der bei diesem Termin etwas liegen bleiben kann.</summary>
    public string? Spot { get; init; }

    /// <summary>Auf diesem Weg wartet niemand, auch nicht nach einem Anruf.</summary>
    public bool OnTheMinute { get; init; }

    /// <summary>Uhr, nach der die Person losgeht. Ist sie weg, wird es später.</summary>
    public int? Watch { get; init; }

    /// <summary>Wer danach ankommt, ist zu spät, und seine Terminkarte bleibt liegen.</summary>
    [JsonPropertyName("due")]
    public string? DueText { get; init; }

    /// <summary>Wer am Ziel wartet. Sprechen beide vorher miteinander, wartet diese Person länger, und niemand ist zu spät.</summary>
    public int? AwaitedBy { get; init; }

    [JsonIgnore]
    public int? Due => DueText is null ? null : Clock.Parse(DueText);
}

/// <summary>Was der Fahrer an der Haltestelle vergisst, wenn er vergeblich nach einem Fahrgast Ausschau hält.</summary>
public sealed record Crew
{
    public required int Line { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Departure { get; init; }
    public required ItemInstance Item { get; init; }
}

/// <summary>Eine Lieferung, die nur in ihrem Zeitfenster abgeholt werden kann.</summary>
public sealed record Delivery
{
    public required int Id { get; init; }
    public required int Keeper { get; init; }
    public required int Recipient { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int From { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Until { get; init; }
    public required ItemInstance Slip { get; init; }
}

/// <summary>Ein Schriftstück, das bis zu einer Frist an einem Ort sein muss. Es steckt in einer Tasche, die sich verwechseln lässt.</summary>
public sealed record Report
{
    public required int Courier { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Deadline { get; init; }

    /// <summary>Wann der Überbringer in die Tasche sieht. Ist es die falsche, bleibt liegen, was darin war.</summary>
    [JsonConverter(typeof(ClockConverter))]
    public required int OpensBag { get; init; }
    public required int StrangerId { get; init; }
    public required ItemInstance StrangersThing { get; init; }

    /// <summary>Bleibt am Ziel liegen, wenn das Schriftstück fehlt..</summary>
    public required ItemInstance Slip { get; init; }
}

/// <summary>Der Festumzug und was er für das Kind bedeutet, dessen Mütze am Ende auf dem Tisch liegt.</summary>
public sealed record Parade
{
    [JsonConverter(typeof(ClockConverter))]
    public required int Start { get; init; }

    /// <summary>Weg des Umzugs. Ist er gesperrt, geht es über die Brücke.</summary>
    public required string Street { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int RepairedAt { get; init; }

    /// <summary>Wer die Brücke repariert, wenn Gutachten und Lieferung da sind.</summary>
    public required int Mechanic { get; init; }
    public required int Delivery { get; init; }
    public required int Parent { get; init; }
    public required ItemInstance Keepsake { get; init; }
    public required ItemInstance Picture { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int PictureAt { get; init; }
}

/// <summary>Eine Probe, bei der jemand gebraucht wird. Fehlt er zu Beginn, wirft der Leiter hin und lässt etwas liegen.</summary>
public sealed record Rehearsal
{
    public required int Leader { get; init; }
    public required int Player { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Start { get; init; }
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>Ein Brief, der Schaden anrichtet, wenn er ankommt.</summary>
public sealed record Letter
{
    public required int Item { get; init; }
    public required int Sender { get; init; }
    public required int Recipient { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    /// <summary>Was der Empfänger danach zurücklässt.</summary>
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>Wer dem Zug des Fundbeamten das Abfahrtssignal gibt. Hat er zuvor einen <see cref="Letter"/> bekommen, ist er nicht mehr da.</summary>
public sealed record Signal
{
    public required int Keeper { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>Jemand wartet auf eine Lieferung. Kommt sie bis dahin nicht, gibt er auf und lässt etwas liegen.</summary>
public sealed record Supply
{
    public required int Carrier { get; init; }
    public required int Waiting { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Until { get; init; }

    /// <summary>So lange dauert es, die Ware selbst zu holen, wenn beide miteinander gesprochen haben.</summary>
    public required int FetchMinutes { get; init; }
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>Jemand hat eine kleine Reparatur versprochen, steht um diese Zeit aber an der Brücke, wenn er dort gebraucht wird.</summary>
public sealed record Promise
{
    public required int Maker { get; init; }
    public required int Waiting { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int At { get; init; }

    /// <summary>Lieferung, mit der die Brücke repariert wird.</summary>
    public required int Delivery { get; init; }
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>Jemand hat versprochen, etwas zu richten, das einem anderen gehört. Kommt er zu spät, bleibt es kaputt.</summary>
public sealed record Repair
{
    public required int Worker { get; init; }

    /// <summary>Der Weg, auf dem das geschieht.</summary>
    public required int Plan { get; init; }
    public required int Item { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }
}

/// <summary>Folge der direkten Warnung: Das Fest zieht um, und dort bricht ein Stand, wenn dem Erbauer sein Werkzeug fehlt.</summary>
public sealed record Market
{
    /// <summary>Wer die Warnung vor dem Festplatz weitererzählt.</summary>
    public required int Listener { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }

    /// <summary>So lange dauert es, bis alle Bescheid wissen. Danach müssen bis zum Umzug noch die Stände stehen.</summary>
    public required int SpreadMinutes { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int LatestMove { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int BreaksAt { get; init; }
    public required int Builder { get; init; }
    public required int Tool { get; init; }
    public required ItemInstance LeftBehind { get; init; }
}

/// <summary>
/// Was der Fundbeamte selbst nie abgeholt hat (E-04). Der Zettel liegt jeden Sonntag da, die Fahrkarte findet sich nur, wenn das Fest stattfindet.
/// Beide gehören niemandem in der Stadt, ihr Besitzer ist 0.
/// </summary>
public sealed record Own
{
    public required string Place { get; init; }
    public required ItemInstance Slip { get; init; }
    public required ItemInstance Ticket { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int SlipAt { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int TicketAt { get; init; }

    /// <summary>Wer bis dahin alles verstanden hat, fährt. Dann endet die Schleife.</summary>
    [JsonConverter(typeof(ClockConverter))]
    public required int TrainAt { get; init; }
}

/// <summary>Womit die Kette beginnt: Person und Regel. Davon zählt F7 die Glieder.</summary>
public sealed record Trigger(int Resident, string Rule);

/// <summary>Zustand, der schon am Morgen gilt. Note verweist auf den Kartei-Vermerk, der ihn verrät (F8).</summary>
public sealed record Precondition(int Item, string State, string Note);

public sealed record SolutionStep
{
    [JsonConverter(typeof(ClockConverter))]
    public required int Latest { get; init; }
    public required int Resident { get; init; }
    public required CallIntent Intent { get; init; }
    public required string Card { get; init; }

    public Call ToCall() => new(Latest, Resident, Intent, Card);
}

/// <summary>Eine Kausalkette. Sie schafft nur Voraussetzungen, den Verlauf rechnet die Simulation.</summary>
public sealed record Chain
{
    public required string Key { get; init; }
    public required int Act { get; init; }
    public required string Weight { get; init; }
    public IReadOnlyList<PlanEntry> Plans { get; init; } = [];
    public IReadOnlyList<Crew> Crews { get; init; } = [];
    public IReadOnlyList<Delivery> Deliveries { get; init; } = [];
    public Report? Report { get; init; }
    public Parade? Parade { get; init; }
    public Rehearsal? Rehearsal { get; init; }
    public Letter? Letter { get; init; }
    public Market? Market { get; init; }
    public Supply? Supply { get; init; }
    public Signal? Signal { get; init; }
    public Promise? Promise { get; init; }
    public Repair? Repair { get; init; }
    public Own? Own { get; init; }

    /// <summary>Gegenstand, von dem der Abspann erzählt: ob er noch da ist oder im Fundbüro liegt.</summary>
    public int? Epilogue { get; init; }

    /// <summary>Anrufe, ohne die es diese Kette gar nicht gibt. Meist leer: Eine Kette läuft von selbst.</summary>
    public IReadOnlyList<SolutionStep> Provoked { get; init; } = [];

    /// <summary>Verluste, die ohne Anruf eintreten, bei Provoked nach diesen Anrufen. Gelöst ist die Kette, wenn alle ausbleiben.</summary>
    public required IReadOnlyList<int> Losses { get; init; }
    public required Trigger Trigger { get; init; }
    public IReadOnlyList<Precondition> Preconditions { get; init; } = [];

    [JsonIgnore]
    public IEnumerable<ItemInstance> Items =>
        Plans.SelectMany(p => p.Carry).Concat(Crews.Select(c => c.Item)).Concat(Deliveries.Select(d => d.Slip))
            .Concat(Report is null ? [] : [Report.StrangersThing, Report.Slip]).Concat(Parade is null ? [] : [Parade.Keepsake, Parade.Picture])
            .Concat(Rehearsal is null ? [] : [Rehearsal.LeftBehind]).Concat(Letter is null ? [] : [Letter.LeftBehind])
            .Concat(Market is null ? [] : [Market.LeftBehind]).Concat(Supply is null ? [] : [Supply.LeftBehind])
            .Concat(Signal is null ? [] : [Signal.LeftBehind]).Concat(Promise is null ? [] : [Promise.LeftBehind])
            .Concat(Own is null ? [] : [Own.Slip, Own.Ticket]);

    /// <summary>Nur für Prüfung und Tests. Die Simulation liest das nie.</summary>
    public IReadOnlyList<IReadOnlyList<SolutionStep>> Solutions { get; init; } = [];
}
