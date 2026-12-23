namespace Sonntag.Core.Clues;

using Sonntag.Core.Calls;

public enum CardKind
{
    Place,
    Time,
    Item,
    Person,
}

/// <summary>Hinweiskarte mit stabiler Kennung wie „ort:stadtpark“ oder „zeit:08:14“.</summary>
public sealed record ClueCard(CardKind Kind, string Value)
{
    private static readonly string[] Prefixes = ["ort", "zeit", "gegenstand", "person"];

    public string Id => $"{Prefixes[(int)Kind]}:{Value}";

    public static bool TryParse(string id, out ClueCard card)
    {
        var cut = id.IndexOf(':');
        var kind = cut > 0 ? Array.IndexOf(Prefixes, id[..cut]) : -1;
        card = new ClueCard((CardKind)Math.Max(kind, 0), id[(cut + 1)..]);
        return kind >= 0 && card.Value.Length > 0 && (card.Kind != CardKind.Time || Clock.TryParse(card.Value, out _));
    }

    public static ClueCard Parse(string id) =>
        TryParse(id, out var card) ? card : throw new FormatException($"Keine Hinweiskarte: „{id}“");

    public static CardKind NeededFor(CallIntent intent) => intent switch
    {
        CallIntent.Warn => CardKind.Place,
        CallIntent.Remind => CardKind.Item,
        CallIntent.Delay => CardKind.Time,
        _ => CardKind.Person,
    };
}
