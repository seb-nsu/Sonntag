using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Random;
using Sonntag.Core.Simulation;

namespace Sonntag;

/// <summary>Alle Geräusche. Die Dateien rechnet tools/ton/geraeusche.py aus, es sind keine Aufnahmen.</summary>
public partial class Sounds : Node3D
{
    private const float Silent = -60;
    private const float Band = -15;
    private static readonly string[] Parades = [Rules.ParadeStreet, Rules.ParadeBridge, Rules.ParadeMarket];

    private readonly Dictionary<string, AudioStream> _streams = [];
    private readonly HashSet<string> _played = [];
    private readonly List<(double In, string Name, float Volume, string? Place)> _soon = [];
    private AudioStreamPlayer _tick = null!;
    private AudioStreamPlayer _near = null!;
    private AudioStreamPlayer _voice = null!;
    private AudioStreamPlayer3D _band = null!;
    private float _bandLevel = Silent;
    private AudioStreamPlayer _music = null!;
    private double _rest = 6;
    private int _piece;
    private bool _tock;
    private int _sheet;

    /// <summary>Geräusche, die bisher in keinem Aufruf vorkamen. Für den Prüflauf.</summary>
    public IEnumerable<string> Unused => _streams.Keys.Except(_played);

    /// <summary>Hört man gerade die Kapelle? Für den Prüflauf.</summary>
    public bool BandPlays => _bandLevel > Silent;

    public override void _Ready()
    {
        foreach (var file in ResourceLoader.ListDirectory("res://sounds").Where(f => f.EndsWith(".ogg")))
        {
            var stream = GD.Load<AudioStreamOggVorbis>("res://sounds/" + file);
            var name = file[..^4];
            stream.Loop = name is "kapelle" or "raumton";
            _streams[name] = stream;
        }

        AddChild(_tick = new AudioStreamPlayer { VolumeDb = -20 });
        AddChild(_near = new AudioStreamPlayer { MaxPolyphony = 6 });
        AddChild(_voice = new AudioStreamPlayer { VolumeDb = -11 });
        AddChild(_music = new AudioStreamPlayer { Bus = Settings.MusicBus, VolumeDb = Silent });
        AddChild(_band = Outside(null));
        _band.Stream = _streams["kapelle"];
        var room = new AudioStreamPlayer { Stream = Take("raumton"), VolumeDb = -16, Autoplay = true };
        AddChild(room);
    }

    public override void _Process(double delta)
    {
        for (var i = _soon.Count - 1; i >= 0; i--)
        {
            var next = _soon[i];
            _soon[i] = next = next with { In = next.In - delta };
            if (next.In <= 0)
            {
                _soon.RemoveAt(i);
                Start(next.Name, next.Volume, next.Place);
            }
        }

        // Die Kapelle blendet, statt zu springen, und wartet, solange die Uhr steht.
        _band.VolumeDb = Mathf.MoveToward(_band.VolumeDb, _bandLevel, (float)delta * (_bandLevel > _band.VolumeDb ? 30 : 60));
        if (_bandLevel > Silent && (!_band.Playing || _band.StreamPaused))
        {
            _band.StreamPaused = false;
            if (!_band.Playing)
            {
                _band.Play();
            }
        }
        else if (_band.VolumeDb <= Silent && _band.Playing)
        {
            _band.StreamPaused = true;
        }
    }

    /// <summary>
    /// Leise Musik mit Pausen. Alle zwei Sonntage spielt ein Instrument weniger, vom Quintett bis zum Klavier allein.
    /// Sobald der Umzug loszieht, schweigt sie bis zum nächsten Morgen.
    /// </summary>
    public void Music(int loop, bool silent, double delta)
    {
        var players = Mathf.Clamp(5 - (loop - 1) / 2, 1, 5);
        _music.VolumeDb = Mathf.MoveToward(_music.VolumeDb, silent ? Silent : 0, (float)delta * (silent ? 12 : 40));
        if (silent || _music.Playing)
        {
            if (_music.VolumeDb <= Silent)
            {
                _music.Stop();
                _rest = 6;
            }

            return;
        }

        if ((_rest -= delta) > 0)
        {
            return;
        }

        _music.Stream = GD.Load<AudioStream>($"res://music/besetzung_{players}_{(char)('a' + _piece++ % 2)}.ogg");
        _music.VolumeDb = 0;
        _music.Play();
        _rest = 25;
    }

    /// <summary>Wanduhr, abwechselnd hoch und tief.</summary>
    public void Tick()
    {
        _tock = !_tock;
        _tick.Stream = Take(_tock ? "tick" : "tack");
        _tick.Play();
    }

    public void Chime(bool neverSeen) => Near(neverSeen ? "klingel_neu" : "klingel", -13);

    public void Stamp() => Near("stempel", -5);

    public void Paper() => Near("papier_" + (_sheet++ % 3 + 1), -14);

    /// <summary>Etwas bricht. Danach ist es draußen still.</summary>
    public void Crash(string place) => Start("krachen", -3, place);

    /// <summary>Die Brücke hält: Jubel, und Kinder, die weiterlachen.</summary>
    public void Cheer(string place)
    {
        Start("jubel", -7, place);
        _soon.Add((3.4, "lachen", -11, place));
    }

    /// <summary>Die Kirchenuhr schlägt die Stunde. Beim Vorspulen nur einmal.</summary>
    public void Bell(int hour, bool once)
    {
        _soon.RemoveAll(s => s.Name == "glocke");
        for (var i = 0; i < (once ? 1 : (hour + 11) % 12 + 1); i++)
        {
            _soon.Add((i * 1.5, "glocke", -21, "rathaus"));
        }
    }

    public void Bus(string place) => Start("bus", -19, place);

    public void Train() => Start("zug", -12, "bahnhof");

    /// <summary>Der Umzug: ab 15:30 immer näher, aus der Richtung, in der er zieht. Bricht etwas, hört er auf.</summary>
    public void Parade(DayResult day, int minute, bool clockStands)
    {
        var start = day.Log.Events.FirstOrDefault(e => Parades.Contains(e.RuleId) && e.Minute <= minute);
        var broken = day.Log.Events.Any(e => e.RuleId is Rules.BridgeCollapse or Rules.StallBreaks && e.Minute <= minute);
        if (start is null || broken || clockStands)
        {
            _bandLevel = Silent;
            return;
        }

        Take("kapelle");
        _band.Position = Direction(day.Town.Place(start.PlaceId).Key);
        _bandLevel = Band - 16 * (1 - Mathf.Clamp((minute - start.Minute) / 28f, 0, 1));
    }

    /// <summary>
    /// Wählscheibe, Begrüßung, kurze Pause für das, was man selbst sagt, dann die Antwort. Liegt für die Sprache keine Aufnahme
    /// in <c>game/voice</c>, murmelt die Person. Gibt zurück, nach wie vielen Sekunden Begrüßung und Antwort beginnen.
    /// </summary>
    public (double Hello, double Answer) Call(int personId, string person, string intent)
    {
        _soon.RemoveAll(s => s.Name.StartsWith("telefon"));
        _voice.Stream = Take("waehlen");
        _voice.PitchScale = 1;
        _voice.Play();
        var roll = StableHash.Hash(7, personId, "stimme", 0);
        var hello = _voice.Stream.GetLength();
        var answer = hello + Speak("hallo", hello) + 1.4;
        Speak(intent, answer);
        return (hello, answer);

        double Speak(string line, double at)
        {
            var file = $"res://voice/{Settings.Language}/{person}_{line.ToLowerInvariant()}.ogg";
            var recorded = ResourceLoader.Exists(file);
            var name = recorded ? file : "stimme_" + (roll % 3 + 1);
            var stream = _streams.TryGetValue(name, out var known) ? known : _streams[name] = GD.Load<AudioStream>(file);
            var pitch = recorded ? 1 : 0.85f + roll / 3 % 60 / 100f;
            _soon.Add((at, "telefon:" + name, pitch, null));
            return stream.GetLength() / pitch;
        }
    }

    private void Start(string name, float volume, string? place)
    {
        if (name.StartsWith("telefon:"))
        {
            // Hier steht in der Lautstärke die Tonhöhe der Person.
            (_voice.Stream, _voice.PitchScale) = (Take(name["telefon:".Length..]), volume);
            _voice.Play();
            return;
        }

        var player = Outside(place);
        (player.Stream, player.VolumeDb) = (Take(name), volume);
        player.Finished += player.QueueFree;
        AddChild(player);
        player.Play();
    }

    private void Near(string name, float volume)
    {
        (_near.Stream, _near.VolumeDb) = (Take(name), volume);
        _near.Play();
    }

    private AudioStream Take(string name)
    {
        _played.Add(name);
        return _streams[name];
    }

    /// <summary>Draußen in der Stadt: Die Richtung stimmt mit dem Stadtplan überein, die Entfernung steckt schon im Ton.</summary>
    private static AudioStreamPlayer3D Outside(string? place) => new()
    {
        Position = Direction(place), AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, AttenuationFilterCutoffHz = 20500, PanningStrength = 0.8f, VolumeDb = Silent,
    };

    private static Vector3 Direction(string? place) => new((TownMap.Where(place).X - 0.5f) * 24, 1.5f, -8);
}
