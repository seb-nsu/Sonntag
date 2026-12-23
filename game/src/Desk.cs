using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Der Raum: Tisch, Fenster, Wanduhr und die Fundstücke. Jedes Fundstück hat seinen festen Platz, der auch leer bleiben kann.</summary>
public partial class Desk(TownState town) : Node3D
{
    private const int Columns = 6;

    // Mütze und Bild liegen nie am selben Abend da und teilen sich einen Platz.
    private readonly int[] _shared = [.. town.Chains.Select(c => c.Parade).OfType<Parade>().Select(p => p.Picture.Id)];
    private readonly int[] _places = [.. town.AllItems.Where(i => !town.Kind(i.Item).NeverLost).Select(i => i.Id)
        .Except(town.Chains.Select(c => c.Parade).OfType<Parade>().Select(p => p.Picture.Id)).Order()];
    private readonly Dictionary<int, Node3D> _items = [];
    private Camera3D _camera = null!;
    private DirectionalLight3D _sun = null!;
    private StandardMaterial3D _sky = null!;
    private Node3D _minuteHand = null!;
    private Node3D _hourHand = null!;
    private Node3D _table = null!;
    private double _shake;

    public override void _Ready()
    {
        var wood = new Color(0.40f, 0.26f, 0.16f);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.13f, 0.11f, 0.10f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.80f, 0.74f, 0.66f), AmbientLightEnergy = 0.55f,
            },
        });
        _sun = new DirectionalLight3D { ShadowEnabled = true };
        AddChild(_sun);
        _camera = new Camera3D { Position = new Vector3(0, 1.42f, 1.18f), Fov = 53 };
        AddChild(_camera);
        _camera.LookAt(new Vector3(0, 0.10f, -0.20f));

        _table = new Node3D();
        AddChild(_table);
        Models.Box(_table, new(2.3f, 0.06f, 1.25f), wood, new(0, -0.03f, 0));
        Models.Box(_table, new(1.72f, 0.004f, 1.0f), new(0.22f, 0.33f, 0.27f), new(0, 0.002f, 0.06f));

        // Wand mit Fenster und Uhr
        Models.Box(this, new(5, 3, 0.05f), new(0.55f, 0.50f, 0.41f), new(0, 0.6f, -1.45f));
        Models.Box(this, new(0.92f, 0.72f, 0.03f), new(0.30f, 0.20f, 0.13f), new(-0.72f, 0.24f, -1.41f));
        _sky = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        Models.Box(this, new(0.82f, 0.62f, 0.03f), Colors.White, new(-0.72f, 0.24f, -1.40f)).MaterialOverride = _sky;
        Models.Box(this, new(0.03f, 0.62f, 0.035f), new(0.30f, 0.20f, 0.13f), new(-0.72f, 0.24f, -1.395f));

        var clock = new Node3D { Position = new Vector3(0.62f, 0.24f, -1.40f), RotationDegrees = new Vector3(90, 0, 0) };
        AddChild(clock);
        Models.Tube(clock, 0.27f, 0.05f, new(0.25f, 0.16f, 0.10f), Vector3.Zero);
        Models.Tube(clock, 0.24f, 0.055f, new(0.95f, 0.92f, 0.84f), Vector3.Zero);
        for (var i = 0; i < 12; i++)
        {
            var at = new Vector3(0, 0.03f, -0.205f).Rotated(Vector3.Up, -Mathf.Tau * i / 12);
            Models.Box(clock, new(0.014f, 0.004f, 0.014f), Style.Ink, at);
        }

        _hourHand = Pointer(clock, 0.12f, 0.018f);
        _minuteHand = Pointer(clock, 0.19f, 0.010f);

        // Telefon und Karteikasten stehen links und rechts vom Tuch.
        Models.Box(_table, new(0.20f, 0.07f, 0.18f), new(0.10f, 0.10f, 0.11f), new(-1.0f, 0.035f, 0.05f));
        Models.Tube(_table, 0.055f, 0.012f, new(0.75f, 0.70f, 0.58f), new(-1.0f, 0.076f, 0.07f));
        Models.Box(_table, new(0.25f, 0.035f, 0.045f), new(0.10f, 0.10f, 0.11f), new(-1.0f, 0.10f, -0.03f));
        Models.Box(_table, new(0.20f, 0.12f, 0.28f), new(0.52f, 0.36f, 0.20f), new(1.0f, 0.06f, -0.15f));
        Models.Box(_table, new(0.16f, 0.05f, 0.22f), new(0.93f, 0.90f, 0.80f), new(1.0f, 0.125f, -0.15f));
        Models.Box(_table, new(0.17f, 0.025f, 0.23f), Style.Stamp, new(1.0f, 0.013f, 0.24f));
    }

    private static Node3D Pointer(Node3D clock, float length, float width)
    {
        var pivot = new Node3D { Position = new Vector3(0, 0.032f, 0) };
        Models.Box(pivot, new(width, 0.004f, length), Style.Ink, new(0, 0, -length / 2 + 0.02f));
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
            var place = Array.IndexOf(_places, _shared.Contains(id) ? town.Chains.First(c => c.Parade?.Picture.Id == id).Parade!.Keepsake.Id : id);
            var model = Models.Item(item.Kind);
            model.Position = new Vector3((place % Columns - (Columns - 1) / 2f) * 0.285f, 0.005f, place / Columns * 0.50f - 0.27f);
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

        _shake = Math.Max(0, _shake - delta);
        _table.Position = new Vector3(0, (float)(Math.Sin(_shake * 90) * 0.006 * _shake), 0);
    }
}
