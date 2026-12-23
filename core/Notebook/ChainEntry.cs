namespace Sonntag.Core.Notebook;

/// <summary>Lückensatz zu einer Kette. Sentence ist ein Textschlüssel, Lücken stehen dort als [name].</summary>
public sealed record ChainEntry
{
    public required string Chain { get; init; }
    public required string Sentence { get; init; }
    public required IReadOnlyDictionary<string, string> Blanks { get; init; }

    /// <summary>
    /// Bestätigt den Eintrag nur, wenn alle Lücken stimmen. Offene Lücken zählen als falsch.
    /// Die Oberfläche verrät wrong nur, wenn genau eine Lücke falsch ist.
    /// </summary>
    public bool Confirm(IReadOnlyDictionary<string, string> filled, out int wrong)
    {
        wrong = Blanks.Count(b => !filled.TryGetValue(b.Key, out var value) || value != b.Value);
        return wrong == 0;
    }
}
