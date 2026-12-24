using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>Tasten und Gamepad-Knöpfe für die Reiter der Leiste. Zurück, Bestätigen und die Richtungen bleiben fest, damit man sich nicht aussperrt.</summary>
public static class Bindings
{
    private static readonly Dictionary<string, (Key Key, JoyButton Pad)> Standard = new()
    {
        ["pause"] = (Key.Space, JoyButton.Back),
        ["vorspulen"] = (Key.F, JoyButton.RightStick),
        ["telefon"] = (Key.P, JoyButton.X),
        ["kartei"] = (Key.K, JoyButton.LeftShoulder),
        ["notizbuch"] = (Key.N, JoyButton.Y),
        ["zeitleiste"] = (Key.T, JoyButton.RightShoulder),
        ["menue"] = (Key.M, JoyButton.Start),
    };

    private static readonly Key[] FixedKeys = [Key.None, Key.Escape, Key.Enter, Key.KpEnter, Key.Tab, Key.F11, Key.Up, Key.Down, Key.Left, Key.Right, Key.Shift, Key.Ctrl, Key.Alt, Key.Meta];

    private static readonly JoyButton[] FixedPad = [JoyButton.Invalid, JoyButton.A, JoyButton.B, JoyButton.Guide, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight];

    public static IEnumerable<string> Actions => Standard.Keys;

    public static Key KeyOf(string action) => (Key)Settings.Binding("tasten", action, (long)Standard[action].Key);

    public static JoyButton PadOf(string action) => (JoyButton)Settings.Binding("gamepad", action, (long)Standard[action].Pad);

    /// <summary>Was diese Eingabe auslöst, sonst null.</summary>
    public static string? ActionFor(InputEvent @event) => @event switch
    {
        InputEventKey key => Actions.FirstOrDefault(a => KeyOf(a) == key.Keycode),
        InputEventJoypadButton pad => Actions.FirstOrDefault(a => PadOf(a) == pad.ButtonIndex),
        _ => null,
    };

    /// <summary>Belegt neu. Gehörte die Eingabe schon jemandem, tauschen beide. False, wenn sie fest vergeben ist.</summary>
    public static bool Assign(string action, InputEvent @event, out string? swapped)
    {
        swapped = ActionFor(@event);
        if (swapped == action)
        {
            swapped = null;
        }

        switch (@event)
        {
            case InputEventKey key when !FixedKeys.Contains(key.Keycode):
                if (swapped is not null)
                {
                    Settings.Bind("tasten", swapped, (long)KeyOf(action));
                }

                Settings.Bind("tasten", action, (long)key.Keycode);
                return true;
            case InputEventJoypadButton pad when !FixedPad.Contains(pad.ButtonIndex):
                if (swapped is not null)
                {
                    Settings.Bind("gamepad", swapped, (long)PadOf(action));
                }

                Settings.Bind("gamepad", action, (long)pad.ButtonIndex);
                return true;
            default:
                return false;
        }
    }

    public static void Reset()
    {
        foreach (var (action, (key, pad)) in Standard)
        {
            Settings.Bind("tasten", action, (long)key);
            Settings.Bind("gamepad", action, (long)pad);
        }
    }

    /// <summary>Aufdruck der Taste. Null bei der Leertaste, die heißt in jeder Sprache anders.</summary>
    public static string? Name(Key key) => key switch
    {
        Key.Space => null,
        > Key.Space and < Key.Special => char.ConvertFromUtf32((int)key).ToUpperInvariant(),
        _ => OS.GetKeycodeString(key),
    };

    public static string Name(JoyButton pad) => pad switch
    {
        JoyButton.LeftShoulder => "LB",
        JoyButton.RightShoulder => "RB",
        JoyButton.LeftStick => "L3",
        JoyButton.RightStick => "R3",
        JoyButton.Back => "View",
        JoyButton.Start => "Start",
        JoyButton.X or JoyButton.Y => pad.ToString(),
        _ => $"{(int)pad}",
    };
}
