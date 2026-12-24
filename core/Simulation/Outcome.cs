namespace Sonntag.Core.Simulation;

/// <summary>Wie der Tag für die Stadt ausgeht, das schlechteste zuerst.</summary>
public enum Outcome
{
    /// <summary>Die Brücke bricht, und es sind Menschen darauf.</summary>
    Catastrophe,

    /// <summary>Das Fest ist umgezogen, und dort bricht ein Stand.</summary>
    Accident,

    /// <summary>Die Brücke bricht leer.</summary>
    Saved,

    /// <summary>Die Brücke hält, das Fest fällt aus.</summary>
    Held,

    /// <summary>Die Brücke hält, und das Fest findet statt.</summary>
    Festival,

    /// <summary>Das Fest findet statt, alles ist verstanden, und der Fundbeamte fährt. Das weiß nur die Partie, nicht der Tag.</summary>
    Complete,
}

public static class Outcomes
{
    public static Outcome Of(DayResult day)
    {
        bool Happened(string rule) => day.Log.Events.Any(e => e.RuleId == rule);
        return Happened(Rules.StallBreaks) ? Outcome.Accident
            : !Happened(Rules.BridgeClosed) && !Happened(Rules.FestivalMoves) ? Outcome.Catastrophe
            : !Happened(Rules.BridgeHolds) ? Outcome.Saved
            : Happened(Rules.ParadeCancelled) ? Outcome.Held
            : Outcome.Festival;
    }

    /// <summary>Niemand gibt das Abfahrtssignal, der Zug des Fundbeamten bleibt stehen.</summary>
    public static bool TrainWaits(DayResult day) => day.Log.Events.Any(e => e.RuleId == Rules.TrainWaits);

    /// <summary>Textschlüssel für das, was man um 16 Uhr vom Fluss hört.</summary>
    public static string AtTheBridge(DayResult day)
    {
        bool Happened(string rule) => day.Log.Events.Any(e => e.RuleId == rule);
        return Happened(Rules.BridgeCollapse) ? Happened(Rules.BridgeClosed) || Happened(Rules.FestivalMoves) ? "ui.bruch_leer" : "ui.bruch"
            : Of(day) == Outcome.Festival ? "ui.lachen" : "ui.haelt";
    }

    /// <summary>Textschlüssel der Geschichte zum Ende. Zieht das Fest um, geht sie auch bei gutem Ausgang anders.</summary>
    public static string Story(DayResult day)
    {
        var outcome = Of(day);
        var moved = outcome is Outcome.Saved or Outcome.Festival && day.Log.Events.Any(e => e.RuleId == Rules.FestivalMoves);
        return $"ui.ende_{outcome}_{(moved ? "markt" : "text")}";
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
