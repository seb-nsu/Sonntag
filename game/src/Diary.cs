using System;
using System.IO;
using System.Linq;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Loop;

namespace Sonntag;

/// <summary>
/// Mitschrift für Tests mit Fremden, nur nach <c>-- --mitschrift</c>: je Zeile die echte Spielzeit, der Sonntag, die Uhrzeit im Spiel
/// und was geschah. Sie liegt neben dem Spielstand und wird nirgendwohin geschickt.
/// </summary>
public static class Diary
{
    private static readonly bool On = OS.GetCmdlineUserArgs().Contains("--mitschrift");
    private static readonly string Path = ProjectSettings.GlobalizePath($"user://mitschrift-{DateTime.Now:yyyy-MM-dd-HHmm}.csv");

    public static void Write(LoopEngine engine, string what, string detail = "")
    {
        if (!On)
        {
            return;
        }

        if (!File.Exists(Path))
        {
            File.WriteAllText(Path, "echte Zeit;Sonntag;Uhrzeit;was;genauer\n");
        }

        var real = TimeSpan.FromMilliseconds(Time.GetTicksMsec());
        File.AppendAllText(Path, $"{real:hh\\:mm\\:ss};{engine.State.Number};{Clock.Format(engine.State.Minute)};{what};{detail.Replace(';', ',')}\n");
    }
}
