namespace Sonntag.Core.Items;

using System.Text.Json.Serialization;

/// <summary>Gegenstandsart aus items.json.</summary>
public sealed record ItemKind
{
    public required int Id { get; init; }
    public required string Key { get; init; }

    /// <summary>handgelenk und locker gehen bei Einsatz am Wasser verloren, werkzeug bleibt nach einer Reparatur liegen.</summary>
    public required string Attach { get; init; }

    /// <summary>Bleibt bei Nässe stehen und zeigt dann diese Minute.</summary>
    public bool StopsWhenWet { get; init; }

    /// <summary>Gilt nur für eine Fahrt und bleibt liegen, wenn sie verpasst ist.</summary>
    public bool Ticket { get; init; }

    /// <summary>Hängt an einem Gegenstand dieser Art. Reißt der, bleibt ein Rest zurück.</summary>
    public string? TiedTo { get; init; }

    /// <summary>Sieht überall gleich aus. Wer zuerst geht, greift leicht nach dem falschen.</summary>
    public bool LooksAlike { get; init; }

    /// <summary>Bleibt bei einer Panne stehen und sperrt die Straße.</summary>
    public bool BlocksRoad { get; init; }

    /// <summary>Wird mit Absicht dagelassen, daran ändert auch eine Erinnerung nichts.</summary>
    public bool LeftOnPurpose { get; init; }

    /// <summary>Kommt nie ins Fundbüro.</summary>
    public bool NeverLost { get; init; }

    /// <summary>Regel, deren Uhrzeit auf dem Gegenstand steht (Spur „spur.zeit.key“).</summary>
    public string? Logs { get; init; }

    /// <summary>Regel, deren Folge auf dem Gegenstand vermerkt ist (Spur „spur.grund.key“).</summary>
    public string? Reason { get; init; }

    /// <summary>Der Vermerk trägt die Unterschrift dessen, der gehandelt hat.</summary>
    public bool Signed { get; init; }
}

/// <summary>Ein bestimmter Gegenstand mit seinen Merkmalen, etwa gravur → „H. B.“.</summary>
public sealed record ItemInstance
{
    public required string Item { get; init; }
    public required int Id { get; init; }

    /// <summary>Kennung eines Gegenstands, der nie am selben Tag verloren geht. Beide teilen sich einen Platz auf dem Tisch.</summary>
    public int? SharesPlaceWith { get; init; }
    public IReadOnlyDictionary<string, string> Marks { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Harmloses Fundstück aus strays.json. Es gehört niemandem aus der Kartei, gibt keine Karten und wird am selben Tag abgeholt.
/// Die Simulation kennt es nicht, deshalb kann es auch nichts bewirken.
/// </summary>
public sealed record Stray
{
    public required int Id { get; init; }
    public required string Item { get; init; }
    public required int Act { get; init; }

    /// <summary>Letzter Akt, in dem es kommt. Später ist der Tisch nachmittags voll.</summary>
    public int LastAct { get; init; } = int.MaxValue;

    [JsonConverter(typeof(ClockConverter))]
    public required int Minute { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Collected { get; init; }
}

/// <summary>Ein Verlust, wie er im Protokoll steht.</summary>
public sealed record Loss(ItemInstance Item, int OwnerId, int Minute, int EventId);
