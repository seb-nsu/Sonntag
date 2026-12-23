namespace Sonntag.Core.Calls;

public enum CallIntent
{
    /// <summary>Warnen, braucht eine Ortkarte.</summary>
    Warn,

    /// <summary>Erinnern, braucht eine Gegenstandskarte.</summary>
    Remind,

    /// <summary>Aufhalten, braucht eine Zeitkarte.</summary>
    Delay,

    /// <summary>Verbinden, braucht eine Personenkarte. Kommt mit der Taschen-Kette in Akt 2.</summary>
    Connect,
}

public sealed record Call(int Minute, int ResidentId, CallIntent Intent, string ClueCardId);
