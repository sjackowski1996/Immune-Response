using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// Switches the game between the pixel sprites (assets/sprites) and the cartoon test sprites (assets/cartoon).
/// Start with "--cartoon" after "--", or press F2 in game (restarts the run). Only looks change, not balance.
/// </summary>
public static class Art
{
    public static bool Cartoon = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--cartoon") >= 0;

    /// <summary>Cartoon sprites hold this many texture pixels per game unit (TEXELS in export_sprites.py).</summary>
    public const float TexelsPerUnit = 8f;

    /// <summary>Multiply every sprite scale by this so both styles come out at the right size.</summary>
    public static float Scale => Cartoon ? 1f / TexelsPerUnit : 1f;

    const int TileScale = 4;
    static readonly Dictionary<string, Texture2D> tiles = new();

    /// <summary>Where a hand holds each weapon, in game units from the sprite centre (GRIP x 7.5 in weapons.py, y down).</summary>
    static readonly Dictionary<string, Vector2> grips = new()
    {
        ["weapon_toxin_spitter"] = new(-3.2f, 2.6f),
        ["weapon_spike_protein"] = new(-4.1f, -0.2f),
        ["weapon_spore_cloud"] = new(-3.5f, 2.7f),
        ["weapon_enzyme_beam"] = new(-3.3f, 2.6f),
        ["weapon_toxin_mine"] = new(0f, 4.2f),
        ["weapon_flagellum_whip"] = new(-5.7f, 3.3f),
        ["weapon_virion_swarm"] = new(-4.1f, 2.9f),
        ["weapon_cell_burst"] = new(-4.4f, 2.4f),
    };

    public static Vector2 Grip(string sprite) => grips.TryGetValue(sprite, out var g) ? g : Vector2.Zero;

    /// <summary>Gives a world sprite its texture and base scale in the current style.</summary>
    public static void Dress(Sprite2D s, string name)
    {
        s.Texture = Cartoon ? GameData.Tex(name, "cartoon") : GameData.Tex(name);
        s.TextureFilter = Cartoon ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.ParentNode;
        s.Scale = new Vector2(Scale, Scale);
    }

    /// <summary>A map SVG. In cartoon mode it is redrawn at 4x so it stays sharp at 1080p; TileSize gives the scale to undo that.</summary>
    public static Texture2D Tile(string name)
    {
        string path = $"res://assets/tiles/{name}.svg";
        if (!Cartoon) return GD.Load<Texture2D>(path);
        if (tiles.TryGetValue(name, out var t)) return t;
        var img = new Image();
        img.LoadSvgFromString(FileAccess.GetFileAsString(path), TileScale);
        return tiles[name] = ImageTexture.CreateFromImage(img);
    }

    public static float TileSize => Cartoon ? 1f / TileScale : 1f;
    public static CanvasItem.TextureFilterEnum TileFilter =>
        Cartoon ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.ParentNode;
}
