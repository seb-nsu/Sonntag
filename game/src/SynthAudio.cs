using System;
using System.Collections.Generic;
using Godot;
using Sonntag.Core.Random;

namespace Sonntag;

/// <summary>Alle Geräusche der Graubox, beim Start berechnet. Keine Dateien, keine Lizenzen.</summary>
public partial class SynthAudio : Node
{
    private const int Rate = 22050;
    private AudioStreamPlayer _tick = null!, _chime = null!, _newChime = null!, _crash = null!, _dial = null!, _stamp = null!, _paper = null!, _bell = null!, _laugh = null!;
    private AudioStreamPlayer _voice = null!;
    private readonly List<double> _loudness = [];

    /// <summary>Lautester Wert jedes Tons vor der Begrenzung auf 1, für den Prüflauf.</summary>
    public IReadOnlyList<double> Loudness => _loudness;

    public override void _Ready()
    {
        _tick = Add(Sound(0.05, t => 0.35 * Math.Exp(-t * 130) * (Math.Sin(t * Math.Tau * 2100) + Noise(t))), -16);
        _chime = Add(Sound(0.9, t => Ring(t, 1319) + 0.6 * Ring(t - 0.08, 1760)), -10);
        _newChime = Add(Sound(1.1, t => Ring(t, 1760) + 0.7 * Ring(t - 0.09, 2349) + 0.5 * Ring(t - 0.18, 2637)), -8);
        var low = 0.0;
        _crash = Add(Sound(3.2, t =>
        {
            low += 0.06 * (Noise(t) - low);
            var cracks = Math.Exp(-t * 14) + 0.8 * After(t, 0.32, 12) + 0.9 * After(t, 0.75, 9) + After(t, 1.1, 2.2);
            return 2.6 * low * cracks + 0.35 * After(t, 1.1, 3) * Math.Sin(t * Math.Tau * 48);
        }), -2);
        _dial = Add(Sound(1.5, t =>
        {
            var click = t * 22 % 1;
            var turning = t % 0.5 < 0.34 ? 1 : 0;
            return turning * 0.4 * Math.Exp(-click * 9) * Noise(t);
        }), -10);
        _stamp = Add(Sound(0.35, t => 0.9 * Math.Exp(-t * 32) * Math.Sin(t * Math.Tau * 85) + 0.35 * Math.Exp(-t * 60) * Noise(t)), -2);
        _paper = Add(Sound(0.25, t => 0.16 * Math.Sin(Math.PI * t / 0.25) * Noise(t) * (0.5 + 0.5 * Math.Sin(t * Math.Tau * 31))), -10);
        _bell = Add(Sound(3, t => 0.35 * Math.Exp(-t * 1.5) * (Math.Sin(t * Math.Tau * 330) + 0.5 * Math.Sin(t * Math.Tau * 792) + 0.25 * Math.Sin(t * Math.Tau * 1320))), -20);
        _laugh = Add(Sound(2.6, t => Giggle(t, 0, 620) + 0.8 * Giggle(t, 0.35, 760) + 0.6 * Giggle(t, 1.1, 690)), -12);
        _voice = new AudioStreamPlayer { VolumeDb = -9 };
        AddChild(_voice);
    }

    public void Tick() => _tick.Play();

    public void Chime(bool neverSeen) => (neverSeen ? _newChime : _chime).Play();

    public void Crash() => _crash.Play();

    /// <summary>Kinder, weit weg.</summary>
    public void Laugh() => _laugh.Play();

    public void Stamp() => _stamp.Play();

    public void Paper() => _paper.Play();

    public void Bell() => _bell.Play();

    /// <summary>Wählscheibe, danach kurze Laute statt Sprache. Jede Person hat ihre eigene Tonhöhe.</summary>
    public void Call(int personId)
    {
        _dial.Play();
        var pitch = 105 + (int)(StableHash.Hash(7, personId, "stimme", 0) % 150);
        _voice.Stream = Sound(3, t =>
        {
            var at = t - 1.6;
            if (at < 0)
            {
                return 0;
            }

            var syllable = (int)(at / 0.17);
            var inside = at / 0.17 - syllable;
            var roll = StableHash.Hash(11, personId, "silbe", syllable);
            var tone = pitch * (1 + (roll % 5) * 0.06);
            var open = 2 + (int)(roll / 5 % 4);
            return syllable > 6 || roll % 7 == 0 ? 0
                : 0.28 * Math.Sin(Math.PI * inside) * (Math.Sin(at * Math.Tau * tone) + 0.6 * Math.Sin(at * Math.Tau * tone * open) + 0.3 * Math.Sin(at * Math.Tau * tone * (open + 3)));
        });
        _voice.Play();
    }

    private static double Ring(double t, double hertz) =>
        t < 0 ? 0 : 0.3 * Math.Exp(-t * 6) * (Math.Sin(t * Math.Tau * hertz) + 0.3 * Math.Sin(t * Math.Tau * hertz * 2.76));

    /// <summary>Kurze, fallende Laute hintereinander.</summary>
    private static double Giggle(double t, double start, double hertz)
    {
        var at = t - start;
        var syllable = (int)(at / 0.15);
        if (at < 0 || syllable > 7)
        {
            return 0;
        }

        var inside = at / 0.15 - syllable;
        var tone = hertz * (1.25 - 0.05 * syllable) * (1 - 0.12 * inside);
        return 0.3 * (1 - syllable * 0.09) * Math.Pow(Math.Sin(Math.PI * inside), 2) * (Math.Sin(at * Math.Tau * tone) + 0.4 * Math.Sin(at * Math.Tau * tone * 2) + 0.08 * Noise(t));
    }

    private static double After(double t, double start, double fade) => t < start ? 0 : Math.Exp(-(t - start) * fade);

    private static double Noise(double t) => StableHash.Hash(3, 0, "rauschen", (int)(t * Rate)) % 20001 / 10000.0 - 1;

    private AudioStreamWav Sound(double seconds, Func<double, double> wave)
    {
        var data = new byte[(int)(seconds * Rate) * 2];
        var peak = 0.0;
        for (var i = 0; i < data.Length / 2; i++)
        {
            var value = wave(i / (double)Rate);
            peak = Math.Max(peak, Math.Abs(value));
            BitConverter.TryWriteBytes(data.AsSpan(i * 2), (short)(Math.Clamp(value, -1, 1) * 32000));
        }

        _loudness.Add(peak);
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
    }

    private AudioStreamPlayer Add(AudioStreamWav sound, float volume)
    {
        var player = new AudioStreamPlayer { Stream = sound, VolumeDb = volume };
        AddChild(player);
        return player;
    }
}
