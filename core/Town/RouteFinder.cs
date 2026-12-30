namespace Sonntag.Core.Town;

/// <summary>Ein Weg: Orte vom Start bis zum Ziel und die Gehzeit vor jedem weiteren Ort.</summary>
public sealed record Route(IReadOnlyList<int> Places, IReadOnlyList<int> WalkMinutes);

public static class RouteFinder
{
    /// <summary>
    /// Kürzester Weg nach Gehzeit plus Durchquerung. Gleichstand entscheidet die kleinere Folge von Ort-Kennungen.
    /// Gibt es ohne die gemiedenen Orte keinen Weg, gilt der kürzeste trotzdem.
    /// </summary>
    public static Route Find(TownState town, int from, int to, IReadOnlyCollection<int> avoid) =>
        town.Routes.GetOrAdd((from, to, string.Join(',', avoid)), _ => Search(town, from, to, avoid) ?? Search(town, from, to, [])
        ?? throw new InvalidOperationException($"Kein Weg von {town.Place(from).Key} nach {town.Place(to).Key}"));

    private static Route? Search(TownState town, int from, int to, IReadOnlyCollection<int> avoid)
    {
        (int Cost, List<int> Places, List<int> Walks)? best = null;

        // Die Stadt hat rund zehn Orte, da reicht vollständiges Suchen mit Abbruch bei zu langen Wegen.
        void Walk(int at, int cost, List<int> places, List<int> walks)
        {
            if (best is { } b && cost > b.Cost)
            {
                return;
            }

            if (at == to)
            {
                if (best is not { } old || cost < old.Cost || Compare(places, old.Places) < 0)
                {
                    best = (cost, [.. places], [.. walks]);
                }

                return;
            }

            var key = town.Place(at).Key;
            foreach (var edge in town.Paths.Where(p => p.A == key || p.B == key))
            {
                var next = town.Place(edge.A == key ? edge.B : edge.A);
                if (places.Contains(next.Id) || (next.Id != to && avoid.Contains(next.Id)))
                {
                    continue;
                }

                places.Add(next.Id);
                walks.Add(edge.Minutes);
                Walk(next.Id, cost + edge.Minutes + (next.Id == to ? 0 : next.CrossMinutes), places, walks);
                places.RemoveAt(places.Count - 1);
                walks.RemoveAt(walks.Count - 1);
            }
        }

        Walk(from, 0, [from], []);
        return best is { } found ? new Route(found.Places, found.Walks) : null;
    }

    private static int Compare(List<int> a, List<int> b)
    {
        for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
        {
            if (a[i] != b[i])
            {
                return a[i].CompareTo(b[i]);
            }
        }

        return a.Count.CompareTo(b.Count);
    }
}
