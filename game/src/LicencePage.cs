using System.Linq;
using System.Text.Json;
using Godot;

namespace Sonntag;

/// <summary>Die Lizenztexte aller Teile, die im Spiel stecken. Die Liste erzeugt tools/lizenzen_beilegen.py.</summary>
public partial class LicencePage : Page
{
    private readonly (string Name, string Text)[] _parts = Load();
    private int _open;

    protected override string Title => Ui("lizenzen");

    protected override void Build(VBoxContainer body)
    {
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddChild(row);
        var tabs = Style.Column(row, 0.4f);
        for (var i = 0; i < _parts.Length; i++)
        {
            var index = i;
            var tab = Style.Button(_parts[i].Name, () =>
            {
                _open = index;
                Refresh();
            });
            tab.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tab.ToggleMode = true;
            tab.SetPressedNoSignal(_open == i);
            tabs.AddChild(tab);
        }

        // Ein Text hat 100.000 Zeichen, deshalb rechnet Godot den Umbruch nebenher. Mit Fokus rollen ihn auch die Pfeiltasten.
        var text = new RichTextLabel
        {
            Text = _parts[_open].Text, Threaded = true, FocusMode = FocusModeEnum.All, SelectionEnabled = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        text.AddThemeColorOverride("default_color", Style.Ink);
        text.AddThemeFontSizeOverride("normal_font_size", Style.Px(15));
        row.AddChild(text);
    }

    private static (string, string)[] Load()
    {
        using var file = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/lizenzen.json"));
        return [.. file.RootElement.GetProperty("teile").EnumerateArray().Select(t => (t.GetProperty("name").GetString()!, t.GetProperty("text").GetString()!))];
    }
}
