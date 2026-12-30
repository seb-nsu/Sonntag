namespace Sonntag.Core.Calls;

using Sonntag.Core.Clues;
using Sonntag.Core.Loop;
using Sonntag.Core.Town;

public enum CallProblem
{
    None,
    DayOver,
    NoCallsLeft,

    /// <summary>Von dieser Person lag noch nie etwas auf dem Tisch.</summary>
    NotReachable,

    /// <summary>Das Anliegen gibt es erst in einem späteren Akt.</summary>
    IntentLocked,
    UnknownCard,

    /// <summary>Kartenart passt nicht zum Anliegen.</summary>
    WrongCardKind,

    /// <summary>Die Karte stammt weder aus einem Gegenstand der Person noch aus ihrer Kartei.</summary>
    CardNotAboutPerson,

    /// <summary>Die Sonderschicht erlaubt diesen Anruf nicht: zu früh oder das falsche Anliegen.</summary>
    ShiftForbids,
}

/// <summary>Indiz-Pflicht und Erreichbarkeit.</summary>
public static class CallValidator
{
    public static CallProblem Check(TownState town, LoopState loop, int residentId, CallIntent intent, string cardId)
    {
        if (loop.Left || loop.Minute >= town.Day.End)
        {
            return CallProblem.DayOver;
        }

        if (loop.Calls.Length >= Limit(town, loop))
        {
            return CallProblem.NoCallsLeft;
        }

        if (ShiftOf(town, loop) is { } shift && !shift.Allows(loop.Minute, intent))
        {
            return CallProblem.ShiftForbids;
        }

        if (!loop.Connections.Contains(residentId))
        {
            return CallProblem.NotReachable;
        }

        if (intent == CallIntent.Connect && loop.Act < 2)
        {
            return CallProblem.IntentLocked;
        }

        if (!ClueCard.TryParse(cardId, out var card) || !KnownCards(town, loop).Contains(cardId))
        {
            return CallProblem.UnknownCard;
        }

        if (card.Kind != ClueCard.NeededFor(intent))
        {
            return CallProblem.WrongCardKind;
        }

        // Verbinden kann man nur mit einem anderen Menschen, nicht mit einem Hund.
        if (intent == CallIntent.Connect && !town.Residents.Any(r => r.Key == card.Value && r.Id != residentId))
        {
            return CallProblem.WrongCardKind;
        }

        return CardsFor(town, loop, residentId).Contains(cardId) ? CallProblem.None : CallProblem.CardNotAboutPerson;
    }

    /// <summary>So viele Anrufe erlaubt dieser Sonntag.</summary>
    public static int Limit(TownState town, LoopState loop) => ShiftOf(town, loop)?.Calls ?? town.Balance.CallsPerAct[loop.Act - 1];

    public static Shift? ShiftOf(TownState town, LoopState loop) => loop.Shift is null ? null : town.Shifts.FirstOrDefault(s => s.Key == loop.Shift);

    /// <summary>Alle Karten: die immer offenen aus der Kartei und die aus untersuchten Fundstücken.</summary>
    public static IReadOnlyList<string> KnownCards(TownState town, LoopState loop) =>
        [.. town.Residents.SelectMany(r => r.Notes).SelectMany(n => n.Cards).Concat(loop.Cards.Select(c => c.CardId))
            .Distinct().Order(StringComparer.Ordinal)];

    public static IReadOnlyList<string> CardsFor(TownState town, LoopState loop, int residentId) =>
        [.. town.Resident(residentId).Notes.SelectMany(n => n.Cards)
            .Concat(loop.Cards.Where(c => c.ResidentId == residentId).Select(c => c.CardId))
            .Distinct().Order(StringComparer.Ordinal)];

    /// <summary>Alles, was der Spieler in dieser Minute anrufen dürfte.</summary>
    public static IReadOnlyList<Call> LegalCalls(TownState town, LoopState loop) =>
        [.. from r in town.Residents
            from intent in Enum.GetValues<CallIntent>()
            from card in CardsFor(town, loop, r.Id)
            where Check(town, loop, r.Id, intent, card) == CallProblem.None
            select new Call(loop.Minute, r.Id, intent, card)];
}
