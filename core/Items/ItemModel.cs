namespace Sonntag.Core.Items;

/// <summary>Gegenstandsart aus items.json.</summary>
public sealed record ItemKind
{
    public required int Id { get; init; }
    public required string Key { get; init; }

    /// <summary>handgelenk und locker gehen bei Einsatz am Wasser verloren, tasche, hand und hals nicht.</summary>
    public required string Attach { get; init; }

    /// <summary>Bleibt bei Nässe stehen und zeigt dann diese Minute.</summary>
    public bool StopsWhenWet { get; init; }

    /// <summary>Gilt nur für eine Fahrt und bleibt liegen, wenn sie verpasst ist.</summary>
    public bool Ticket { get; init; }

    /// <summary>Hängt an einem Gegenstand dieser Art. Reißt der, bleibt ein Rest zurück.</summary>
    public string? TiedTo { get; init; }
}

/// <summary>Ein bestimmter Gegenstand mit seinen Merkmalen, etwa gravur → „H. B.“.</summary>
public sealed record ItemInstance
{
    public required string Item { get; init; }
    public required int Id { get; init; }
    public IReadOnlyDictionary<string, string> Marks { get; init; } = new Dictionary<string, string>();
}

/// <summary>Ein Verlust, wie er im Protokoll steht.</summary>
public sealed record Loss(ItemInstance Item, int OwnerId, int Minute, int EventId);
