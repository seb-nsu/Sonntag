using Godot;

namespace Sonntag;

/// <summary>Einstellungen dieses Rechners, getrennt vom Spielstand.</summary>
public static class Settings
{
    private const string Path = "user://einstellungen.cfg";
    private static readonly ConfigFile File = new();

    public const string MusicBus = "Musik";

    /// <summary>Prüfläufe ändern keine echten Einstellungen.</summary>
    public static bool Locked { get; set; }

    public static float Volume
    {
        get => (float)File.GetValue("ton", "lautstaerke", 0.8);
        set => Set("ton", "lautstaerke", value);
    }

    public static float Music
    {
        get => (float)File.GetValue("ton", "musik", 0.6);
        set => Set("ton", "musik", value);
    }

    public static string Language
    {
        get => (string)File.GetValue("spiel", "sprache", OS.GetLocaleLanguage() == "de" ? "de" : "en");
        set => Set("spiel", "sprache", value);
    }

    /// <summary>Raster, Umrisse und wenige Farben wie auf einem alten Plakat.</summary>
    public static bool Poster
    {
        get => (bool)File.GetValue("grafik", "plakat", true);
        set => Set("grafik", "plakat", value);
    }

    /// <summary>
    /// Sparsame Grafik, siehe <see cref="SparseGraphics"/>. Solange niemand gewählt hat, ist sie an, wenn die Grafik im Prozessor steckt.
    /// </summary>
    public static bool Sparse
    {
        get => (bool)File.GetValue("grafik", "sparsam", RenderingServer.GetVideoAdapterType() is RenderingDevice.DeviceType.IntegratedGpu or RenderingDevice.DeviceType.Cpu);
        set => Set("grafik", "sparsam", value);
    }

    /// <summary>Merkzettel an den ersten Sonntagen und Randnotizen im Notizbuch.</summary>
    public static bool Help
    {
        get => (bool)File.GetValue("spiel", "hilfe", true);
        set => Set("spiel", "hilfe", value);
    }

    public static bool Fullscreen
    {
        get => (bool)File.GetValue("grafik", "vollbild", false);
        set => Set("grafik", "vollbild", value);
    }

    /// <summary>Stufe der Schriftgröße, siehe <see cref="Style.Scales"/>.</summary>
    public static int TextSize
    {
        get => Mathf.Clamp((int)File.GetValue("grafik", "schrift", 0), 0, Style.Scales.Length - 1);
        set => Set("grafik", "schrift", value);
    }

    public static long Binding(string device, string action, long standard) => (long)File.GetValue(device, action, standard);

    public static void Bind(string device, string action, long code) => Set(device, action, code);

    public static void Load()
    {
        if (!Locked)
        {
            File.Load(Path);
        }

        Apply();
    }

    private static void Set(string section, string key, Variant value)
    {
        File.SetValue(section, key, value);
        Apply();
        if (!Locked)
        {
            File.Save(Path);
        }
    }

    private static void Apply()
    {
        if (AudioServer.GetBusIndex(MusicBus) < 0)
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, MusicBus);
        }

        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(MusicBus), Mathf.LinearToDb(Mathf.Max(Music, 0.0001f)));
        TranslationServer.SetLocale(Language);
        var full = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (full != Fullscreen)
        {
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        }

        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(Volume, 0.0001f)));
    }
}
