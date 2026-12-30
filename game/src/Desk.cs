using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Items;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Der Raum: Tisch, Fenster, Wanduhr und die Fundstücke. Jedes Fundstück hat seinen festen Platz, der auch leer bleiben kann.</summary>
/// <param name="town">Alle Akte, auch in der Demo. So hat jedes Ding dort denselben Platz wie im ganzen Spiel.</param>
public partial class Desk(TownState town) : Node3D
{
    private const int Columns = 8;
    private readonly int[] _places = [.. town.AllItems.Where(i => !town.Kind(i.Item).NeverLost && i.SharesPlaceWith is null && town.Chains.All(c => c.Own?.Slip.Id != i.Id && c.Signal?.LeftBehind.Id != i.Id)).Select(i => i.Id).Order()];
    private readonly Dictionary<int, Node3D> _items = [];
    private readonly Dictionary<int, int> _strayPlaces = [];
    private readonly Dictionary<int, string> _stains = [];
    private Camera3D _camera = null!;
    private DirectionalLight3D _sun = null!;
    private Node3D _minuteHand = null!;
    private Node3D _hourHand = null!;
    private Node3D _table = null!;
    private double _shake;

    private OmniLight3D _glow = null!;
    private SpotLight3D _lamp = null!;
    private SpotLight3D _beam = null!;
    private Godot.Environment _air = null!;
    private SparseGraphics _sparse = null!;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = _air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.05f, 0.04f, 0.04f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.72f, 0.75f, 0.82f), AmbientLightEnergy = 0.42f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, Sky = RoomReflection(),
                TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.25f,
                SsaoEnabled = true, SsaoRadius = 0.18f, SsaoIntensity = 2.6f, SsaoPower = 1.4f,
                GlowEnabled = true, GlowIntensity = 0.45f, GlowBloom = 0.03f, GlowHdrThreshold = 1.2f,
                AdjustmentEnabled = true, AdjustmentContrast = 1.08f, AdjustmentSaturation = 1.12f,
            },
        });
        _camera = new Camera3D { Position = new Vector3(0, 1.45f, 1.95f), RotationDegrees = new Vector3(-33, 0, 0), Fov = 36 };
        AddChild(_camera);

        // Das Büro kommt aus Blender (tools/buero/buero_bauen.py), Farbe und Struktur aus Surfaces.
        var office = Surfaces.Load("res://models/buero.glb");
        AddChild(office);
        _table = office.GetNode<Node3D>("Tisch");
        BuildHands();
        BuildLight();
        _sparse = new SparseGraphics(office, _air);
    }

    /// <summary>Was sich in Messing, Lack und Bakelit spiegelt: oben hell, unten dunkel.</summary>
    private static Sky RoomReflection() => new()
    {
        SkyMaterial = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(0.55f, 0.50f, 0.43f), SkyHorizonColor = new Color(0.85f, 0.78f, 0.66f),
            GroundBottomColor = new Color(0.10f, 0.07f, 0.05f), GroundHorizonColor = new Color(0.35f, 0.27f, 0.20f), SunAngleMax = 0,
        },
    };

    private void BuildLight()
    {
        // Weiche Ränder nur über ShadowBlur: LightSize kostet auf schwachen Grafikchips zwei Drittel der Bildrate.
        // Die Sonne wirft keinen eigenen Schatten: Man sah ihn nicht, und er kostete die Grafik im Prozessor fast 5 ms je Bild.
        _sun = new DirectionalLight3D { Name = "Sonne" };
        AddChild(_sun);

        // Sonnenfleck eines zweiten Fensters hinter dem Betrachter. Er wandert über den Tag.
        _beam = new SpotLight3D { Name = "Fensterlicht", Position = new Vector3(-2.4f, 2.6f, 2.2f), SpotRange = 9, SpotAngle = 24, SpotAttenuation = 0.4f, ShadowEnabled = true, ShadowBlur = 3, LightProjector = Panes() };
        AddChild(_beam);

        _lamp = new SpotLight3D { Name = "Tischlampe", Position = new Vector3(1.0f, 0.315f, -0.375f), RotationDegrees = new Vector3(-90, 0, 0), LightColor = new Color(1, 0.74f, 0.42f), SpotRange = 1.6f, SpotAngle = 74, SpotAngleAttenuation = 0.8f, SpotAttenuation = 1.1f, ShadowEnabled = true, ShadowBlur = 3, ShadowBias = 0.02f };
        _table.AddChild(_lamp);
        _glow = new OmniLight3D { Position = new Vector3(0.95f, 0.45f, -0.55f), LightColor = new Color(1, 0.74f, 0.45f), OmniRange = 1.8f, OmniAttenuation = 1.6f, LightSpecular = 0.2f };
        AddChild(_glow);
    }

    /// <summary>Fensterkreuz mit weichen Rändern als Lichtbild.</summary>
    private static ImageTexture Panes()
    {
        const int Edge = 256;
        var image = Image.CreateEmpty(Edge, Edge, true, Image.Format.Rgb8);
        for (var y = 0; y < Edge; y++)
        {
            for (var x = 0; x < Edge; x++)
            {
                var light = Bars(x / (float)Edge, 0.22f, 0.78f, 2) * Bars(y / (float)Edge, 0.18f, 0.82f, 3);
                image.SetPixel(x, y, new Color(light, light, light));
            }
        }

        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);

        static float Bars(float at, float from, float to, int panes)
        {
            var t = (at - from) / (to - from) * panes;
            var inPane = t - MathF.Floor(t);
            var edge = MathF.Min(inPane, 1 - inPane);
            return t < 0 || t >= panes ? 0.12f : 0.55f + 0.45f * Mathf.SmoothStep(0.02f, 0.16f, edge);
        }
    }

    private void BuildHands()
    {
        var clock = new Node3D { Position = new Vector3(0.24f, 0.205f, -1.413f), RotationDegrees = new Vector3(90, 0, 0) };
        AddChild(clock);
        _hourHand = Pointer(clock, 0.088f, 0.012f, 0);
        _minuteHand = Pointer(clock, 0.138f, 0.007f, 0.004f);
        Models.Tube(clock, 0.010f, 0.016f, Style.Brass, Vector3.Zero, surface: Surface.Metal);
    }

    private static Node3D Pointer(Node3D clock, float length, float width, float above)
    {
        var pivot = new Node3D { Position = new Vector3(0, above, 0) };
        Models.Box(pivot, new(width, 0.002f, length + 0.025f), new(0.05f, 0.05f, 0.07f), new(0, 0, -length / 2 + 0.0125f));
        clock.AddChild(pivot);
        return pivot;
    }

    /// <summary>Gleicht die Gegenstände mit dem Tisch ab.</summary>
    /// <param name="losses">Der ganze Tag. Harmlose Dinge bekommen einen Platz, den bis zur Abholung niemand sonst braucht.</param>
    public void Show(IReadOnlyList<FoundItem> items, IReadOnlyList<Stray> strays, IReadOnlyList<Loss> losses)
    {
        foreach (var gone in _items.Keys.Except(items.Select(i => i.Loss.Item.Id)).ToList())
        {
            _items[gone].QueueFree();
            _items.Remove(gone);
            _strayPlaces.Remove(gone);
            _stains.Remove(gone);
        }

        foreach (var stray in strays)
        {
            var taken = losses.Where(l => l.Minute < stray.Collected).Select(l => Place(l.Item)).Concat(_strayPlaces.Where(p => p.Key != stray.Id).Select(p => p.Value)).ToHashSet();
            if (!_strayPlaces.TryGetValue(stray.Id, out var place) || taken.Contains(place))
            {
                // Von der Mitte aus gesucht. Ist wirklich alles belegt, liegt es eben daneben.
                var free = Enumerable.Range(0, Columns * 2).Where(p => !taken.Contains(p)).OrderBy(p => Math.Abs(p % Columns - Columns / 2)).ThenByDescending(p => p).ToList();
                _strayPlaces[stray.Id] = free.Count > 0 ? free[stray.Id % Math.Min(free.Count, 3)] : Columns * 2 - 1;
            }
        }

        foreach (var item in items)
        {
            var id = item.Loss.Item.Id;
            if (!_items.TryGetValue(id, out var model))
            {
                model = Models.OnDesk(item.Kind);
                model.RotationDegrees = new Vector3(0, id * 37 % 50 - 25, 0);
                model.Scale = Vector3.One * 1.15f;
                _table.AddChild(model);
                _items.Add(id, model);
            }

            // Nach einem Anruf kann dasselbe Ding anders aussehen
            var stains = string.Join(',', Stains.Of(item));
            if (_stains.GetValueOrDefault(id) != stains)
            {
                Stains.Apply(model, item);
                _stains[id] = stains;
            }

            var place = _strayPlaces.TryGetValue(id, out var stray) ? stray : Place(item.Loss.Item);
            model.Position = place >= 0 ? new Vector3((place % Columns - (Columns - 1) / 2f) * 0.222f, 0.009f, place / Columns * 0.50f - 0.27f)
                // Der eigene Zettel liegt nicht bei den Fundstücken, sondern dort, wo man selbst schreibt. Die Kelle legt der Schaffner vorne ab.
                : item.Loss.OwnerId == 0 ? new Vector3(-1.04f, 0.003f, 0.235f) : new Vector3(0.93f, 0.003f, 0.50f);
        }

        int Place(ItemInstance item) => Array.IndexOf(_places, item.SharesPlaceWith ?? item.Id);
    }

    /// <summary>Wo ein Fundstück auf dem Bildschirm liegt.</summary>
    public Vector2 OnScreen(int itemId) => _camera.UnprojectPosition(_items[itemId].GlobalPosition);

    // Mitte und Halbmesser der Dinge, die man auch direkt anklicken kann
    private static readonly (string Key, Vector3 At, float Radius)[] Things =
    [
        ("telefon", new(-1.145f, 0.06f, -0.06f), 0.13f), ("kartei", new(1.115f, 0.06f, -0.10f), 0.13f), ("notizbuch", new(1.085f, 0.03f, 0.27f), 0.13f), ("zeitleiste", new(0.24f, 0.205f, -1.413f), 0.17f),
    ];

    /// <summary>Welches Ding auf oder über dem Schreibtisch an dieser Stelle des Bildes ist.</summary>
    public string? ThingAt(Vector2 at) => Things
        .Where(t => _camera.UnprojectPosition(t.At).DistanceTo(at) < _camera.UnprojectPosition(t.At + _camera.Basis.X * t.Radius).DistanceTo(_camera.UnprojectPosition(t.At)))
        .Select(t => t.Key).FirstOrDefault();

    /// <summary>Weniger Aufwand für schwache Rechner.</summary>
    public bool Sparse { set => _sparse.Set(value); }

    /// <summary>Der Tisch wackelt gerade.</summary>
    public bool Shaking => _shake > 0;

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
        var day = (float)Math.Clamp(noon, 0, 1);
        _sun.LightEnergy = (0.30f + 0.25f * day) * (1 - 0.25f * after);
        _sun.RotationDegrees = new Vector3(-48 - 12 * day, (float)(-50 + (minute - 420) / 540 * 90), 0);

        var across = (float)Math.Clamp((minute - 420) / 540, 0, 1);
        (_beam.LightColor, _beam.LightEnergy) = (warm, (4.2f + 1.6f * day) * (1 - 0.92f * after));
        _beam.Position = new Vector3(Mathf.Lerp(-2.9f, 2.3f, across), 2.2f + 0.8f * day, 2.1f);
        _beam.LookAt(new Vector3(Mathf.Lerp(0.45f, -0.55f, across), 0, Mathf.Lerp(-0.45f, -0.10f, day)));

        var sky = new Color(0.98f, 0.80f, 0.62f).Lerp(new Color(0.66f, 0.82f, 0.94f), (float)Math.Clamp(noon * 1.6, 0, 1))
            .Lerp(new Color(0.50f, 0.54f, 0.60f), after);
        Surfaces.Of("himmel").AlbedoColor = sky * 1.25f;
        Surfaces.Of("daecher_fern").AlbedoColor = sky.Lerp(new Color(0.33f, 0.30f, 0.34f), 0.42f);
        Surfaces.Of("daecher_mitte").AlbedoColor = sky.Lerp(new Color(0.34f, 0.22f, 0.20f), 0.64f);
        Surfaces.Of("daecher_nah").AlbedoColor = sky.Lerp(new Color(0.26f, 0.14f, 0.12f), 0.82f);

        var dim = 1 - day;
        _lamp.LightEnergy = 1.3f + 0.9f * dim + 1.2f * after;
        _glow.LightEnergy = 0.18f + 0.15f * dim + 0.25f * after;

        _shake = Math.Max(0, _shake - delta);
        _table.Position = new Vector3(0, (float)(Math.Sin(_shake * 90) * 0.006 * _shake), 0);
    }
}
