namespace Sonntag.Core.Simulation;

/// <summary>Wie der Tag für die Stadt ausgeht, das schlechteste zuerst.</summary>
public enum Outcome
{
    /// <summary>Die Brücke bricht, und es sind Menschen darauf.</summary>
    Catastrophe,

    /// <summary>Die Brücke ist gesperrt und bricht leer.</summary>
    Saved,

    /// <summary>Die Brücke hält, das Fest fällt aus.</summary>
    Held,

    /// <summary>Die Brücke hält, und das Fest findet statt.</summary>
    Festival,
}

public static class Outcomes
{
    public static Outcome Of(DayResult day)
    {
        bool Happened(string rule) => day.Log.Events.Any(e => e.RuleId == rule);
        return !Happened(Rules.BridgeClosed) ? Outcome.Catastrophe
            : !Happened(Rules.BridgeHolds) ? Outcome.Saved
            : Happened(Rules.ParadeCancelled) ? Outcome.Held
            : Outcome.Festival;
    }

    /// <summary>Welche der drei Bedingungen der Brücke gelöst sind.</summary>
    public static IReadOnlySet<string> SolvedConditions(DayResult day)
    {
        bool Happened(string rule) => day.Log.Events.Any(e => e.RuleId == rule);
        var solved = new SortedSet<string>(StringComparer.Ordinal);
        if (Happened(Rules.ReportHanded))
        {
            solved.Add("gutachten");
        }

        if (!Happened(Rules.RoadBlocked))
        {
            solved.Add("strasse");
        }

        if (Happened(Rules.PickUp))
        {
            solved.Add("bolzen");
        }

        return solved;
    }
}
