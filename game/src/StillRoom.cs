using Godot;

namespace Sonntag;

/// <summary>
/// Hinter Notizbuch und Lupe steht das Zimmer still. Dann wird es einmal in ein Bild gerechnet, und dieses Bild liegt dort, wo sonst jedes
/// Mal neu gerechnet würde. Es liegt unter dem Raster und sieht deshalb gleich aus.
/// </summary>
public partial class StillRoom : TextureRect
{
    private SubViewport? _picture;
    private Vector2I _size;
    private bool _stale;

    /// <summary>Steht das Zimmer gerade als Bild da?</summary>
    public bool Holds => _picture is not null;

    public StillRoom()
    {
        (Visible, MouseFilter, ExpandMode, StretchMode) = (false, MouseFilterEnum.Ignore, ExpandModeEnum.IgnoreSize, StretchModeEnum.Scale);
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Am Zimmer hat sich etwas geändert, das Bild muss neu entstehen.</summary>
    public void Refresh() => _stale = true;

    /// <summary>Jedes Bild aufrufen, nachdem das Zimmer seinen Stand hat.</summary>
    public void Hold(bool still)
    {
        var root = GetViewport();
        if (!still)
        {
            if (_picture is { } old)
            {
                (Texture, Visible, root.Disable3D) = (null, false, false);
                old.QueueFree();
                _picture = null;
            }

            return;
        }

        var size = (Vector2I)root.GetTexture().GetSize();
        if (size.X < 2 || size.Y < 2)
        {
            return;     // minimiertes Fenster
        }

        if (_picture is null)
        {
            // Dieselbe Welt und dieselbe Kamera wie im Hauptfenster. Der eigene Schattenplatz ist ab Werk leer, ohne ihn fehlen die Schatten.
            var seen = root.GetCamera3D();
            _picture = new SubViewport
            {
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false,
                PositionalShadowAtlasSize = root.PositionalShadowAtlasSize, PositionalShadowAtlas16Bits = root.PositionalShadowAtlas16Bits,
                PositionalShadowAtlasQuad0 = root.PositionalShadowAtlasQuad0, PositionalShadowAtlasQuad1 = root.PositionalShadowAtlasQuad1,
                PositionalShadowAtlasQuad2 = root.PositionalShadowAtlasQuad2, PositionalShadowAtlasQuad3 = root.PositionalShadowAtlasQuad3,
                ScreenSpaceAA = root.ScreenSpaceAA, UseDebanding = root.UseDebanding, UseTaa = root.UseTaa, UseHdr2D = root.UseHdr2D,
                AnisotropicFilteringLevel = root.AnisotropicFilteringLevel, TextureMipmapBias = root.TextureMipmapBias, MeshLodThreshold = root.MeshLodThreshold,
                Scaling3DMode = root.Scaling3DMode, FsrSharpness = root.FsrSharpness,
            };
            AddChild(_picture);
            var camera = (Camera3D)seen.Duplicate();
            _picture.AddChild(camera);
            camera.GlobalTransform = seen.GlobalTransform;
            camera.Current = true;
            (Texture, Visible, root.Disable3D, _stale) = (_picture.GetTexture(), true, true, true);
        }

        if (_stale || size != _size)
        {
            (_picture.Size, _size, _stale) = (size, size, false);
            (_picture.Msaa3D, _picture.Scaling3DScale) = (root.Msaa3D, root.Scaling3DScale);
            _picture.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }
}
