namespace Sonntag.Core.Simulation;

/// <summary>Der Abspann erzählt von den Dingen: Was fehlt, liegt noch im Fundbüro.</summary>
public static class Epilogue
{
    /// <summary>Textschlüssel in der Reihenfolge des Notizbuchs.</summary>
    public static IReadOnlyList<string> Lines(DayResult day) =>
        [.. day.Town.Chains.Where(c => c.Epilogue is not null).Select(c =>
            $"abspann.{c.Items.First(i => i.Id == c.Epilogue).Item}.{(day.Losses.Any(l => l.Item.Id == c.Epilogue) ? "weg" : "da")}")];
}
