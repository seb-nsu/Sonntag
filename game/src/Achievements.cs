using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Sonntag.Core.Loop;

namespace Sonntag;

/// <summary>
/// Merkt sich erreichte Erfolge neben dem Spielstand. Wer von vorn beginnt, behält sie.
/// <see cref="Reported"/> ist die Stelle für Steam: Dort kommt jeder neue Erfolg einmal an, nach dem Start auch alle früheren.
/// </summary>
public sealed class Achievements(string path)
{
    private readonly SortedSet<string> _done = new(File.Exists(path) ? File.ReadAllLines(path).Intersect(Awards.All) : [], StringComparer.Ordinal);

    public event Action<string>? Reported;

    public bool Has(string key) => _done.Contains(key);

    /// <summary>Meldet, was schon da ist. Nötig, wenn Steam beim ersten Mal nicht erreichbar war.</summary>
    public void ReportAll() => _done.ToList().ForEach(k => Reported?.Invoke(k));

    /// <summary>Gibt zurück, was gerade dazugekommen ist.</summary>
    public IReadOnlyList<string> Check(LoopEngine game)
    {
        List<string> fresh = [.. Awards.Earned(game).Where(_done.Add)];
        if (fresh.Count > 0)
        {
            File.WriteAllLines(path, _done);
            fresh.ForEach(k => Reported?.Invoke(k));
        }

        return fresh;
    }
}

/// <summary>Alle Erfolge auf einer Seite. Was noch fehlt, steht blass da. Was das Ende verraten würde, bleibt bis dahin verborgen.</summary>
public partial class AwardsPage : Page
{
    protected override string Title => Ui("erfolge");

    public override bool Back()
    {
        Office.Show(new MenuPage());
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        var keys = Office.Demo ? Awards.Demo : Awards.All;
        body.AddChild(Style.Text(Ui("erfolge_zahl", $"{keys.Count(Office.Achievements.Has)}", $"{keys.Count}"), Style.Faded));
        var list = Style.Column(body);
        var table = new GridContainer { Columns = 2 };
        table.AddThemeConstantOverride("h_separation", 24);
        table.AddThemeConstantOverride("v_separation", 8);
        list.AddChild(table);
        foreach (var key in keys.Where(k => Office.Achievements.Has(k) || !Awards.Hidden.Contains(k)))
        {
            var done = Office.Achievements.Has(key);
            var name = Style.Text(Words.Text("erfolg." + key), done ? Style.Stamp : Style.Faded);
            name.CustomMinimumSize = new Vector2(280, 0);
            var text = Style.Text(Words.Text($"erfolg.{key}.text"), done ? Style.Ink : Style.Faded);
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            table.AddChild(name);
            table.AddChild(text);
        }

        var hidden = keys.Count(k => Awards.Hidden.Contains(k) && !Office.Achievements.Has(k));
        if (hidden > 0)
        {
            list.AddChild(Style.Text(Ui("erfolge_verborgen", $"{hidden}"), Style.Faded));
        }

        body.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));
    }
}
