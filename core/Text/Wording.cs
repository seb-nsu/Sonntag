namespace Sonntag.Core.Text;

using System.Globalization;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

/// <summary>Macht aus Kennungen lesbare Wörter. Textspiel und Godot teilen sich das.</summary>
/// <param name="lookup">Text zum Schlüssel oder null, wenn es keinen gibt.</param>
public sealed class Wording(TownState town, Func<string, string?> lookup)
{
    private static readonly string[] TermPrefixes = ["begriff.", "ort.", "stelle.", "gegenstand."];

    public string Text(string key, params IEnumerable<string> args) =>
        lookup(key) is { } text ? string.Format(CultureInfo.InvariantCulture, text, [.. args]) : $"⟨{key}⟩";

    public string Item(string kind) => Text("gegenstand." + kind);

    public string Clue(Clue clue) => Text(clue.TextKey, clue.Args);

    /// <summary>Begriff im Notizbuch: Person, Tier, Ort, Gegenstand, Ursache oder eine Uhrzeit.</summary>
    public string Term(string term) =>
        town.Residents.FirstOrDefault(r => r.Key == term)?.Name
        ?? town.Animals.FirstOrDefault(a => a.Key == term)?.Name
        ?? TermPrefixes.Select(p => lookup(p + term)).FirstOrDefault(t => t is not null)
        ?? term;

    public string Card(string cardId)
    {
        var card = ClueCard.Parse(cardId);
        return card.Kind switch
        {
            CardKind.Place => Text("ort." + card.Value),
            CardKind.Item => Item(card.Value),
            _ => Term(card.Value),
        };
    }

    public string Call(Call call) =>
        $"{Clock.Format(call.Minute)}  {town.Resident(call.ResidentId).Name}, {Text("anliegen." + call.Intent)}: {Card(call.ClueCardId)}";

    public string Hint(Hint hint)
    {
        var time = hint.Minute is { } m ? Clock.Format(m) : "";
        return hint.Call is { } call
            ? Text(hint.Key, town.Resident(call.ResidentId).Name, time, Text("anliegen." + call.Intent), Card(call.ClueCardId))
            : Text(hint.Key, hint.Thing is null ? "" : Term(hint.Thing), time);
    }

    public string Event(SimEvent e) => $"{Clock.Format(e.Minute)}  " + Text(
        "ereignis." + e.RuleId + (e is { RuleId: Rules.ItemLost, ActorId: 0 } ? ".eigen" : ""),
        e.ActorId == 0 ? "" : town.ActorName(e.ActorId),
        e.PlaceId == 0 ? "" : Text("ort." + town.Place(e.PlaceId).Key),
        e.ItemId is { } id ? Item(town.AllItems.First(i => i.Id == id).Item) : "");
}
