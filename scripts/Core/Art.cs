using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// Loads the cartoon art (assets/cartoon), exported from the Blender drawings.
/// The old pixel placeholders (assets/sprites) can still be seen by starting with "--pixel" after "--".
/// </summary>
public static class Art
{
    public static readonly bool Cartoon = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--pixel") < 0;

    /// <summary>Cartoon sprites hold this many texture pixels per game unit (TEXELS in export_sprites.py).</summary>
    public const float TexelsPerUnit = 8f;

    /// <summary>Multiply every sprite scale by this so both styles come out at the right size.</summary>
    public static float Scale => Cartoon ? 1f / TexelsPerUnit : 1f;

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
        s.TextureFilter = Cartoon ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.Nearest;
        s.Scale = new Vector2(Scale, Scale);
    }
}
