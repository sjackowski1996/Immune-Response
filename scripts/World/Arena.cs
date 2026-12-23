using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// The bloodstream map, built from the inked pieces in assets/cartoon (map_*.png, drawn by export_map.py):
/// a repeating floor, a vessel wall with rounded corners, and drifting blood cells.
/// </summary>
public partial class Arena : Node2D
{
    // These match the constants in tools/concept_art/export_map.py.
    const float Texels = 6f, CornerRadius = 40f, WallOuter = 40f, WallInner = 12f;

    /// <summary>How much wall the camera shows outside the arena.</summary>
    public const int WallView = 34;
    /// <summary>Extra vessel tissue shown above the top wall, behind the HUD and boss bar.</summary>
    public const int TopMargin = 20;

    class Drifter
    {
        public Sprite2D Spr;
        public Vector2 Vel;
        public float Spin;
    }

    readonly List<Drifter> drifters = new();
    Rect2 rect;

    public void Build(Rect2 r)
    {
        rect = r;
        ZIndex = -10;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;

        AddChild(Piece("map_floor", r.Position, 0, new Rect2(0, 0, r.Size)));

        // Ambient blood cells drift with the flow (left to right) and wrap around.
        string[] decor = { "map_cell", "map_cell", "map_cell_side", "map_cell", "map_platelet" };
        for (int i = 0; i < 60; i++)
        {
            float tint = 0.82f + Randf() * 0.18f;
            var s = new Sprite2D
            {
                Texture = GameData.Tex(decor[i % decor.Length], "cartoon"),
                Scale = Vector2.One / Texels * (0.85f + Randf() * 0.25f),
                Position = new Vector2(r.Position.X + Randf() * r.Size.X, r.Position.Y + Randf() * r.Size.Y),
                Rotation = (Randf() - 0.5f) * 1.2f,
                Modulate = new Color(tint, tint, tint),
            };
            AddChild(s);
            drifters.Add(new Drifter
            {
                Spr = s,
                Vel = new Vector2(6f + Randf() * 10f, (Randf() - 0.5f) * 4f),
                Spin = (Randf() - 0.5f) * 0.3f,
            });
        }

        var walls = new Node2D { ZIndex = 1 };
        AddChild(walls);
        // Plain tissue beyond the wall pieces.
        const float far = 300f, lap = WallOuter - 3f;
        foreach (var side in new[]
        {
            new Rect2(r.Position.X - far, r.Position.Y - far, r.Size.X + 2 * far, far - lap),
            new Rect2(r.Position.X - far, r.End.Y + lap, r.Size.X + 2 * far, far - lap),
            new Rect2(r.Position.X - far, r.Position.Y - far, far - lap, r.Size.Y + 2 * far),
            new Rect2(r.End.X + lap, r.Position.Y - far, far - lap, r.Size.Y + 2 * far),
        })
            walls.AddChild(new Polygon2D
            {
                Color = new Color("#611c37"), // WALL_OUT in export_map.py
                Polygon = new[] { side.Position, new Vector2(side.End.X, side.Position.Y), side.End, new Vector2(side.Position.X, side.End.Y) },
            });

        // One straight strip and one corner per side, turning clockwise from the top left.
        // Straight parts are whole ripples long (WAVE = 40), so everything lines up.
        Vector2[] corners = { r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y) };
        for (int i = 0; i < 4; i++)
        {
            float rot = i * Mathf.Pi / 2;
            float length = (i % 2 == 0 ? r.Size.X : r.Size.Y) - 2 * CornerRadius;
            // Starts one unit early, tucked under the corner, and skips the outer unit of the texture,
            // which would blend with its opposite edge: either would show as a hairline.
            walls.AddChild(Piece("map_wall", corners[i] + new Vector2(CornerRadius - 1, 1 - WallOuter).Rotated(rot), rot,
                new Rect2(39, 1, length + 2, WallOuter + WallInner - 2)));
        }
        for (int i = 0; i < 4; i++)
        {
            float rot = i * Mathf.Pi / 2, size = WallOuter + CornerRadius;
            walls.AddChild(Piece("map_corner", corners[i] + new Vector2(-WallOuter, -WallOuter).Rotated(rot), rot,
                new Rect2(0, 0, size, size), false));
        }
    }

    /// <summary>A map texture with its top left at pos. area is in game units; repeating textures may run past their edge.</summary>
    static Sprite2D Piece(string name, Vector2 pos, float rot, Rect2 area, bool repeat = true) => new()
    {
        Texture = GameData.Tex(name, "cartoon"),
        Centered = false,
        RegionEnabled = true,
        RegionRect = new Rect2(area.Position * Texels, area.Size * Texels),
        Scale = Vector2.One / Texels,
        TextureRepeat = repeat ? TextureRepeatEnum.Enabled : TextureRepeatEnum.Disabled,
        Position = pos,
        Rotation = rot,
    };

    /// <summary>Moves a point back inside the arena, at least margin from the wall, following the rounded corners.</summary>
    public static Vector2 Keep(Rect2 arena, Vector2 p, float margin)
    {
        var r = arena.Grow(-margin);
        p = p.Clamp(r.Position, r.End);
        float radius = CornerRadius - margin;
        if (radius <= 0) return p;
        var core = arena.Grow(-CornerRadius);
        var nearest = p.Clamp(core.Position, core.End);
        var d = p - nearest;
        return d.X != 0 && d.Y != 0 && d.LengthSquared() > radius * radius ? nearest + d.Normalized() * radius : p;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        foreach (var d in drifters)
        {
            var p = d.Spr.Position + d.Vel * dt;
            if (p.X > rect.End.X + 12) p.X = rect.Position.X - 12;
            if (p.Y < rect.Position.Y - 12) p.Y = rect.End.Y + 12;
            if (p.Y > rect.End.Y + 12) p.Y = rect.Position.Y - 12;
            d.Spr.Position = p;
            d.Spr.Rotation += d.Spin * dt;
        }
    }

    static float Randf() => (float)Main.Rng.NextDouble();
}

/// <summary>A soft shadow on the ground under the germ and every enemy.</summary>
public partial class Shadows : Node2D
{
    static readonly Color Tint = new("#2a0712", 0.6f);

    // Feet below the sprite's centre, and half the shadow's width, in game units.
    static readonly Dictionary<string, Vector2> feet = new()
    {
        ["antibody"] = new(9f, 6f),
        ["neutrophil"] = new(11f, 9f),
        ["macrophage"] = new(9f, 15f),
        ["giant_leukocyte"] = new(20f, 22f),
    };

    Texture2D tex;

    public override void _Ready()
    {
        ZIndex = -8; // above the map, below everything else
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        tex = GameData.Tex("shadow", "cartoon");
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var m = Main.I;
        foreach (var e in m.Enemies.Active)
        {
            if (!e.Alive) continue;
            var f = feet.TryGetValue(e.Def.Sprite, out var v) ? v : new Vector2(e.Def.Radius * 1.3f, e.Def.Radius);
            Under(e.Pos, f.X, f.Y);
        }
        Under(m.Player.Position, 15f, 9f);
    }

    void Under(Vector2 pos, float down, float half)
    {
        // The drawn ellipse fills 96% of the texture's width; its height is 30% of its width.
        var size = new Vector2(half * 2 / 0.96f, half * 2 / 0.96f * 0.3f);
        DrawTextureRect(tex, new Rect2(pos + new Vector2(0, down) - size / 2, size), false, Tint);
    }
}
