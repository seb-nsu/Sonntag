using System.Text;

namespace Sonntag.Core.Random;

/// <summary>
/// Einzige Zufallsquelle. Es gibt keinen fortlaufenden Strom: Jeder Wurf hängt nur an Startwert, Bewohner, Regel und
/// Anlass. So ändert ein Anruf nur, was ursächlich davon abhängt. Nur Ganzzahlen, damit Windows und Linux gleich rechnen.
/// Das Verfahren (FNV-1a über UTF-8, SplitMix64) darf sich nicht mehr ändern; Tests halten feste Werte fest.
/// </summary>
public static class StableHash
{
    /// <param name="occasion">Worum es geht: Gegenstand, anderer Akteur oder Termin. Nicht die Minute.</param>
    public static ulong Hash(ulong seed, int residentId, string ruleId, int occasion)
    {
        var h = Mix(seed);
        h = Mix(h ^ (uint)residentId);
        h = Mix(h ^ Fnv1A(ruleId));
        return Mix(h ^ (uint)occasion);
    }

    public static bool Roll(int permille, ulong seed, int residentId, string ruleId, int occasion) =>
        Hash(seed, residentId, ruleId, occasion) % 1000 < (ulong)Math.Clamp(permille, 0, 1000);

    private static ulong Fnv1A(string text)
    {
        var h = 14695981039346656037UL;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            h = unchecked((h ^ b) * 1099511628211UL);
        }

        return h;
    }

    private static ulong Mix(ulong z)
    {
        unchecked
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
