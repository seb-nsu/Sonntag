using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Der Raum: Tisch, Fenster, Wanduhr und die Fundstücke. Jedes Fundstück hat seinen festen Platz, der auch leer bleiben kann.</summary>
public partial class Desk(TownState town) : Node3D
{
    private const int Columns = 6;
    private readonly int[] _places = [.. town.AllItems.Where(i => !town.Kind(i.Item).NeverLost && i.SharesPlaceWith is null && town.Chains.All(c => c.Own?.Slip.Id != i.Id)).Select(i => i.Id).Order()];
    private readonly Dictionary<int, Node3D> _items = [];
    private Camera3D _camera = null!;
    private DirectionalLight3D _sun = null!;
    private StandardMaterial3D _sky = null!;
    private Node3D _minuteHand = null!;
    private Node3D _hourHand = null!;
    private Node3D _table = null!;
    private double _shake;

    private StandardMaterial3D _roofs = null!;
    private OmniLight3D _lamp = null!;

    private static readonly Color Oak = new(0.52f, 0.33f, 0.20f);
    private static readonly Color DarkOak = new(0.33f, 0.20f, 0.12f);
    private static readonly Color Black = new(0.09f, 0.09f, 0.10f);

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.10f, 0.08f, 0.07f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.80f, 0.74f, 0.66f), AmbientLightEnergy = 0.42f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.15f,
                SsaoEnabled = true, SsaoRadius = 0.25f, SsaoIntensity = 2.2f, GlowEnabled = true, GlowIntensity = 0.35f, GlowHdrThreshold = 1.1f,
            },
        });
        _sun = new DirectionalLight3D { ShadowEnabled = true, ShadowBlur = 1.6f, DirectionalShadowMaxDistance = 6 };
        AddChild(_sun);
        _camera = new Camera3D { Position = new Vector3(0, 1.42f, 1.18f), Fov = 53 };
        AddChild(_camera);
        _camera.LookAt(new Vector3(0, 0.10f, -0.20f));

        BuildTable();
        BuildWall();
    }

    private void BuildTable()
    {
        _table = new Node3D();
        AddChild(_table);
        Models.Box(_table, new(2.4f, 0.05f, 1.30f), Oak, new(0, -0.025f, 0), Surface.Wood);
        Models.Box(_table, new(2.46f, 0.035f, 1.36f), DarkOak, new(0, -0.060f, 0), Surface.Wood);

        // Schreibunterlage: Leder mit Messinglinie, darauf Filz
        Models.Box(_table, new(1.80f, 0.006f, 1.08f), new(0.24f, 0.14f, 0.09f), new(0, 0.001f, 0.06f), Surface.Leather);
        Models.Box(_table, new(1.70f, 0.002f, 0.98f), Style.Brass, new(0, 0.004f, 0.06f));
        Models.Box(_table, new(1.69f, 0.003f, 0.97f), new(0.20f, 0.33f, 0.28f), new(0, 0.0045f, 0.06f), Surface.Felt);

        // Telefon
        var phone = new Node3D { Position = new Vector3(-1.03f, 0, 0.0f), RotationDegrees = new Vector3(0, 12, 0) };
        _table.AddChild(phone);
        Models.Box(phone, new(0.21f, 0.035f, 0.19f), Black, new(0, 0.018f, 0));
        Models.Box(phone, new(0.17f, 0.045f, 0.15f), Black, new(0, 0.055f, -0.01f));
        Models.Tube(phone, 0.060f, 0.010f, Models.Metal, new(0, 0.082f, 0.012f));
        Models.Tube(phone, 0.024f, 0.012f, Models.PaperWhite, new(0, 0.084f, 0.012f));
        for (var i = 0; i < 10; i++)
        {
            Models.Tube(phone, 0.0075f, 0.012f, Black, new Vector3(0, 0.0825f, 0.012f) + new Vector3(0, 0, -0.043f).Rotated(Vector3.Up, -Mathf.Tau * i / 12));
        }

        Models.Box(phone, new(0.20f, 0.022f, 0.030f), Black, new(0, 0.118f, -0.075f));
        Models.Tube(phone, 0.030f, 0.034f, Black, new(-0.105f, 0.105f, -0.075f));
        Models.Tube(phone, 0.030f, 0.034f, Black, new(0.105f, 0.105f, -0.075f));

        // Karteikasten mit Reitern
        var index = new Node3D { Position = new Vector3(1.04f, 0, -0.16f), RotationDegrees = new Vector3(0, -8, 0) };
        _table.AddChild(index);
        Models.Box(index, new(0.21f, 0.10f, 0.29f), Oak, new(0, 0.05f, 0), Surface.Wood);
        Models.Box(index, new(0.18f, 0.004f, 0.26f), DarkOak, new(0, 0.101f, 0));
        for (var i = 0; i < 9; i++)
        {
            Models.Box(index, new(0.165f, 0.055f, 0.006f), Models.PaperWhite, new(0, 0.115f, -0.11f + i * 0.026f), Surface.Paper);
            Models.Box(index, new(0.040f, 0.016f, 0.006f), i % 3 == 0 ? Style.Stamp : Style.Brass, new(-0.055f + i % 4 * 0.036f, 0.150f, -0.11f + i * 0.026f));
        }

        Models.Box(index, new(0.07f, 0.030f, 0.004f), Style.Brass, new(0, 0.055f, 0.147f), Surface.Metal);

        // Notizbuch mit Leseband und Stift
        var book = new Node3D { Position = new Vector3(1.05f, 0, 0.27f), RotationDegrees = new Vector3(0, 9, 0) };
        _table.AddChild(book);
        Models.Box(book, new(0.18f, 0.020f, 0.25f), Models.PaperWhite, new(0.004f, 0.014f, 0), Surface.Paper);
        Models.Box(book, new(0.19f, 0.005f, 0.26f), new(0.50f, 0.10f, 0.09f), new(0, 0.0265f, 0), Surface.Leather);
        Models.Box(book, new(0.19f, 0.004f, 0.26f), new(0.50f, 0.10f, 0.09f), new(0, 0.002f, 0), Surface.Leather);
        Models.Box(book, new(0.10f, 0.001f, 0.045f), Models.PaperWhite, new(0, 0.0295f, -0.05f), Surface.Paper);
        Models.Box(book, new(0.010f, 0.001f, 0.05f), Style.Brass, new(0.05f, 0.003f, 0.15f));
        Models.Tube(book, 0.005f, 0.17f, Black, new(0.0f, 0.034f, 0.06f), lying: true).RotateY(0.5f);

        // Stempel mit Kissen
        var stamp = new Node3D { Position = new Vector3(-1.05f, 0, -0.36f) };
        _table.AddChild(stamp);
        Models.Box(stamp, new(0.12f, 0.018f, 0.085f), Black, new(0, 0.009f, 0));
        Models.Box(stamp, new(0.10f, 0.004f, 0.065f), Style.Stamp, new(0, 0.019f, 0), Surface.Felt);
        Models.Tube(stamp, 0.020f, 0.020f, DarkOak, new(0.13f, 0.010f, 0.01f));
        Models.Tube(stamp, 0.010f, 0.055f, Oak, new(0.13f, 0.045f, 0.01f));
        Models.Tube(stamp, 0.017f, 0.020f, Oak, new(0.13f, 0.078f, 0.01f));

        // Schreibtischlampe
        var lamp = new Node3D { Position = new Vector3(0.88f, 0, -0.50f) };
        _table.AddChild(lamp);
        Models.Tube(lamp, 0.075f, 0.018f, Style.Brass, new(0, 0.009f, 0), surface: Surface.Metal);
        Models.Tube(lamp, 0.009f, 0.30f, Style.Brass, new(0, 0.16f, 0), surface: Surface.Metal);
        Models.Tube(lamp, 0.055f, 0.26f, new(0.10f, 0.32f, 0.24f), new(-0.02f, 0.32f, 0.02f), lying: true);
        _lamp = new OmniLight3D { Position = new Vector3(-0.04f, 0.25f, 0.10f), LightColor = new Color(1, 0.76f, 0.46f), OmniRange = 1.9f, OmniAttenuation = 1.3f, ShadowEnabled = true };
        lamp.AddChild(_lamp);
    }

    private void BuildWall()
    {
        const float Wall = -1.45f;
        Models.Box(this, new(7, 3, 0.05f), new(0.60f, 0.57f, 0.45f), new(0, 0.9f, Wall), Surface.Plaster);
        Models.Box(this, new(7, 0.9f, 0.07f), DarkOak, new(0, -0.62f, Wall + 0.01f), Surface.Wood);
        Models.Box(this, new(7, 0.05f, 0.10f), Oak, new(0, -0.15f, Wall + 0.02f), Surface.Wood);
        Models.Box(this, new(7, 0.04f, 4), new(0.27f, 0.18f, 0.12f), new(0, -0.95f, 0.4f), Surface.Wood);

        // Fenster: Himmel, davor die Dächer der Stadt, dann Rahmen und Vorhänge
        var window = new Node3D { Position = new Vector3(-0.74f, 0.27f, Wall + 0.03f) };
        AddChild(window);
        _sky = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _roofs = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        Models.Box(window, new(0.86f, 0.68f, 0.004f), Colors.White, Vector3.Zero).MaterialOverride = _sky;
        foreach (var (x, width, height) in new[] { (-0.36f, 0.14f, 0.16f), (-0.24f, 0.10f, 0.24f), (-0.12f, 0.13f, 0.13f), (0.02f, 0.05f, 0.33f), (0.12f, 0.15f, 0.18f), (0.26f, 0.12f, 0.12f), (0.37f, 0.12f, 0.21f) })
        {
            Models.Box(window, new(width, height, 0.004f), Colors.White, new(x, -0.34f + height / 2, 0.005f)).MaterialOverride = _roofs;
        }

        foreach (var (size, at) in new (Vector3, Vector3)[]
        {
            (new(0.96f, 0.05f, 0.06f), new(0, 0.355f, 0.02f)), (new(1.04f, 0.05f, 0.13f), new(0, -0.360f, 0.05f)),
            (new(0.05f, 0.74f, 0.06f), new(-0.455f, 0, 0.02f)), (new(0.05f, 0.74f, 0.06f), new(0.455f, 0, 0.02f)),
            (new(0.030f, 0.70f, 0.035f), new(0, 0, 0.02f)), (new(0.90f, 0.022f, 0.030f), new(0, 0.12f, 0.02f)),
        })
        {
            Models.Box(window, size, new(0.86f, 0.82f, 0.70f), at);
        }

        Models.Tube(window, 0.012f, 1.30f, Style.Brass, new(0, 0.42f, 0.09f), lying: true, surface: Surface.Metal);
        for (var i = 0; i < 5; i++)
        {
            foreach (var side in new[] { -1, 1 })
            {
                Models.Tube(window, 0.026f, 0.86f, new(0.47f, 0.17f, 0.13f), new(side * (0.62f - i * 0.036f), 0, 0.09f + i % 2 * 0.014f), surface: Surface.Felt);
            }
        }

        BuildClock(new Vector3(0.58f, 0.27f, Wall + 0.05f));

        // Schwarzes Brett zwischen Fenster und Uhr
        var board = new Node3D { Position = new Vector3(0.08f, 0.22f, Wall + 0.04f) };
        AddChild(board);
        Models.Box(board, new(0.42f, 0.50f, 0.02f), Oak, Vector3.Zero, Surface.Wood);
        Models.Box(board, new(0.38f, 0.46f, 0.024f), new(0.66f, 0.48f, 0.30f), Vector3.Zero, Surface.Felt);
        foreach (var (x, y, w, h, turn) in new[] { (-0.09f, 0.11f, 0.13f, 0.17f, 3f), (0.08f, 0.13f, 0.12f, 0.10f, -4f), (0.08f, -0.06f, 0.14f, 0.19f, 2f), (-0.10f, -0.12f, 0.12f, 0.12f, -3f) })
        {
            Models.Box(board, new(w, h, 0.003f), Models.PaperWhite, new(x, y, 0.015f), Surface.Paper).RotationDegrees = new Vector3(0, 0, turn);
            Models.Box(board, new(0.012f, 0.012f, 0.012f), Style.Stamp, new(x, y + h / 2 - 0.015f, 0.020f));
        }

        // Regal mit Fächern für das, was niemand abgeholt hat
        var shelf = new Node3D { Position = new Vector3(1.42f, 0.24f, Wall + 0.12f) };
        AddChild(shelf);
        Models.Box(shelf, new(0.86f, 0.86f, 0.02f), DarkOak, new(0, 0, -0.08f), Surface.Wood);
        for (var i = 0; i < 4; i++)
        {
            Models.Box(shelf, new(0.88f, 0.025f, 0.20f), Oak, new(0, -0.42f + i * 0.28f, 0), Surface.Wood);
            Models.Box(shelf, new(0.025f, 0.86f, 0.20f), Oak, new(-0.43f + i * 0.2867f, 0, 0), Surface.Wood);
        }

        Color[] colors = [Models.Leather, new(0.34f, 0.42f, 0.40f), new(0.72f, 0.58f, 0.38f), new(0.55f, 0.20f, 0.16f), new(0.24f, 0.30f, 0.42f)];
        for (var i = 0; i < 9; i++)
        {
            var (w, h) = (0.12f + i * 5 % 4 * 0.025f, 0.09f + i * 7 % 5 * 0.026f);
            Models.Box(shelf, new(w, h, 0.13f), colors[i % 5], new(-0.287f + i % 3 * 0.287f, -0.405f + i / 3 * 0.28f + h / 2, 0), i % 5 == 2 ? Surface.Paper : Surface.Leather);
            Models.Box(shelf, new(0.045f, 0.030f, 0.002f), Models.PaperWhite, new(-0.287f + i % 3 * 0.287f, -0.405f + i / 3 * 0.28f + h * 0.5f, 0.067f));
        }

        // Garderobe mit dem Mantel, den er am Ende anzieht
        Models.Box(this, new(0.46f, 0.07f, 0.03f), Oak, new(-1.68f, 0.52f, Wall + 0.04f), Surface.Wood);
        Models.Box(this, new(0.26f, 0.62f, 0.08f), new(0.25f, 0.27f, 0.32f), new(-1.72f, 0.17f, Wall + 0.09f), Surface.Felt);
        Models.Box(this, new(0.07f, 0.50f, 0.07f), new(0.22f, 0.24f, 0.29f), new(-1.88f, 0.20f, Wall + 0.09f), Surface.Felt);
        Models.Box(this, new(0.07f, 0.50f, 0.07f), new(0.22f, 0.24f, 0.29f), new(-1.56f, 0.20f, Wall + 0.09f), Surface.Felt);
    }

    private void BuildClock(Vector3 at)
    {
        var clock = new Node3D { Position = at, RotationDegrees = new Vector3(90, 0, 0) };
        AddChild(clock);
        Models.Tube(clock, 0.25f, 0.05f, DarkOak, Vector3.Zero, surface: Surface.Wood);
        Models.Tube(clock, 0.225f, 0.054f, Style.Brass, Vector3.Zero, surface: Surface.Metal);
        Models.Tube(clock, 0.212f, 0.058f, new(0.95f, 0.92f, 0.84f), Vector3.Zero);
        for (var i = 0; i < 60; i++)
        {
            var (width, length) = i % 15 == 0 ? (0.014f, 0.040f) : i % 5 == 0 ? (0.009f, 0.026f) : (0.003f, 0.010f);
            var mark = Models.Box(clock, new(width, 0.003f, length), Style.Ink, new Vector3(0, 0.030f, -0.200f + length / 2).Rotated(Vector3.Up, -Mathf.Tau * i / 60));
            mark.Rotation = new Vector3(0, -Mathf.Tau * i / 60, 0);
        }

        _hourHand = Pointer(clock, 0.12f, 0.016f);
        _minuteHand = Pointer(clock, 0.18f, 0.009f);
        Models.Tube(clock, 0.012f, 0.070f, Style.Brass, Vector3.Zero, surface: Surface.Metal);
    }

    private static Node3D Pointer(Node3D clock, float length, float width)
    {
        var pivot = new Node3D { Position = new Vector3(0, 0.033f, 0) };
        Models.Box(pivot, new(width, 0.003f, length), Style.Ink, new(0, 0, -length / 2 + 0.02f));
        clock.AddChild(pivot);
        return pivot;
    }

    /// <summary>Gleicht die Gegenstände mit dem Tisch ab.</summary>
    public void Show(IReadOnlyList<FoundItem> items)
    {
        foreach (var gone in _items.Keys.Except(items.Select(i => i.Loss.Item.Id)).ToList())
        {
            _items[gone].QueueFree();
            _items.Remove(gone);
        }

        foreach (var item in items.Where(i => !_items.ContainsKey(i.Loss.Item.Id)))
        {
            var id = item.Loss.Item.Id;
            var place = Array.IndexOf(_places, item.Loss.Item.SharesPlaceWith ?? id);
            var model = Models.Item(item.Kind);
            model.Position = new Vector3((place % Columns - (Columns - 1) / 2f) * 0.285f, 0.007f, place / Columns * 0.50f - 0.27f);
            if (place < 0)
            {
                // Der eigene Zettel liegt nicht bei den Fundstücken, sondern dort, wo man selbst schreibt.
                model.Position = new Vector3(-1.04f, 0.003f, 0.235f);
            }

            model.RotationDegrees = new Vector3(0, id * 37 % 50 - 25, 0);
            model.Scale = Vector3.One * 1.15f;
            _table.AddChild(model);
            _items.Add(id, model);
        }
    }

    /// <summary>Wo ein Fundstück auf dem Bildschirm liegt.</summary>
    public Vector2 OnScreen(int itemId) => _camera.UnprojectPosition(_items[itemId].GlobalPosition);

    public void Shake() => _shake = 0.35;

    /// <param name="minute">Uhrzeit in Minuten seit Mitternacht, auch dazwischen.</param>
    public void SetTime(double minute, double delta)
    {
        _minuteHand.Rotation = new Vector3(0, -(float)(minute % 60 / 60 * Math.Tau), 0);
        _hourHand.Rotation = new Vector3(0, -(float)(minute % 720 / 720 * Math.Tau), 0);

        // Morgens flach und warm von links, mittags hell, nach 16 Uhr fahl.
        var noon = 1 - Math.Abs(minute - 750) / 330;
        var warm = new Color(1, 0.80f, 0.58f).Lerp(new Color(1, 0.97f, 0.90f), (float)Math.Clamp(noon, 0, 1));
        var after = (float)Math.Clamp((minute - 955) / 15, 0, 1);
        _sun.LightColor = warm.Lerp(new Color(0.68f, 0.72f, 0.80f), after);
        _sun.LightEnergy = (float)(0.65 + 0.45 * Math.Clamp(noon, 0, 1)) * (1 - 0.35f * after);
        _sun.RotationDegrees = new Vector3((float)(-28 - 32 * Math.Clamp(noon, 0, 1)), (float)(-60 + (minute - 420) / 540 * 110), 0);
        _sky.AlbedoColor = new Color(0.96f, 0.78f, 0.60f).Lerp(new Color(0.68f, 0.83f, 0.93f), (float)Math.Clamp(noon * 1.6, 0, 1))
            .Lerp(new Color(0.52f, 0.55f, 0.60f), after);

        _roofs.AlbedoColor = _sky.AlbedoColor.Darkened(0.45f);
        _lamp.LightEnergy = (float)(0.9 - 0.45 * Math.Clamp(noon, 0, 1)) + 0.5f * after;

        _shake = Math.Max(0, _shake - delta);
        _table.Position = new Vector3(0, (float)(Math.Sin(_shake * 90) * 0.006 * _shake), 0);
    }
}
