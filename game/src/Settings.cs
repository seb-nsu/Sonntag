using Godot;

namespace Sonntag;

/// <summary>Einstellungen dieses Rechners, getrennt vom Spielstand.</summary>
public static class Settings
{
    private const string Path = "user://einstellungen.cfg";
    private static readonly ConfigFile File = new();

    public const string MusicBus = "Musik";
    public const string VoiceBus = "Stimmen";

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

    /// <summary>Stimmen am Telefon, samt Wählscheibe.</summary>
    public static float Voices
    {
        get => (float)File.GetValue("ton", "stimmen", 1.0);
        set => Set("ton", "stimmen", value);
    }

    /// <summary>Was man aus der Stadt hört, steht auch als Zeile unten im Bild.</summary>
    public static bool Captions
    {
        get => (bool)File.GetValue("ton", "als_text", false);
        set => Set("ton", "als_text", value);
    }

    /// <summary>Demo und ganzes Spiel teilen sich die Einstellungen, aber nicht die Spielstände.</summary>
    private static string SlotKey => Office.Demo ? "platz_demo" : "platz";

    /// <summary>Speicherplatz, auf dem zuletzt gespielt wurde, ab 1.</summary>
    public static int Slot
    {
        get => Mathf.Clamp((int)File.GetValue("spiel", SlotKey, 1), 1, SaveSlots.Count);
        set => Set("spiel", SlotKey, value);
    }

    public static string Language
    {
        get => (string)File.GetValue("spiel", "sprache", OS.GetLocaleLanguage() is ("de" or "es") and var system ? system : "en");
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
        Mix(MusicBus, Music);
        Mix(VoiceBus, Voices);
        TranslationServer.SetLocale(Language);
        var full = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (full != Fullscreen)
        {
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        }

        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(Volume, 0.0001f)));

        static void Mix(string bus, float level)
        {
            if (AudioServer.GetBusIndex(bus) < 0)
            {
                AudioServer.AddBus();
                AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
            }

            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(bus), Mathf.LinearToDb(Mathf.Max(level, 0.0001f)));
        }
    }
}
