namespace Sonntag.Core.Text;

using System.Globalization;
using System.Text;

/// <summary>Liest game/locale/texts.csv, dieselbe Datei, die Godot als Übersetzung importiert.</summary>
public sealed class TextTable
{
    private readonly Dictionary<string, string> _texts = [];

    public TextTable(string csv, string language)
    {
        var rows = Parse(csv);
        var column = rows[0].IndexOf(language);
        if (column < 1)
        {
            throw new ArgumentException($"Sprache {language} fehlt in der Texttabelle", nameof(language));
        }

        foreach (var row in rows.Skip(1))
        {
            _texts.Add(row[0], row[column]);
        }
    }

    public IReadOnlyCollection<string> Keys => _texts.Keys;

    public bool Has(string key) => _texts.ContainsKey(key);

    public string this[string key] => _texts.TryGetValue(key, out var text) ? text : $"⟨{key}⟩";

    public string Format(string key, params IEnumerable<string> args) =>
        string.Format(CultureInfo.InvariantCulture, this[key], [.. args]);

    private static List<List<string>> Parse(string csv)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        var text = csv.Replace("\r\n", "\n") + "\n";
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"')
                {
                    cell.Append(c);
                }
                else if (text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                {
                    quoted = false;
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c is ',' or '\n')
            {
                row.Add(cell.ToString());
                cell.Clear();
                if (c == '\n')
                {
                    if (row.Count > 1)
                    {
                        rows.Add(row);
                    }

                    row = [];
                }
            }
            else
            {
                cell.Append(c);
            }
        }

        return rows;
    }
}
