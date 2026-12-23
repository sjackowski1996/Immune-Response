using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// The bloodstream map, built from the vector (SVG) art in assets/tiles:
/// a repeating floor, vessel walls on all four sides, and drifting blood cells.
/// </summary>
public partial class Arena : Node2D
{
    const float WallThickness = 24f;
    /// <summary>Extra vessel tissue shown above the top wall, behind the HUD and boss bar.</summary>
    public const int TopMargin = 28;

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

        float ts = Art.TileSize;
        TextureFilter = Art.TileFilter;
        var floorTex = Art.Tile("floor_bloodstream");
        AddChild(new Sprite2D
        {
            Texture = floorTex,
            Centered = false,
            RegionEnabled = true,
            RegionRect = new Rect2(0, 0, (r.Size.X + 128) / ts, (r.Size.Y + 128) / ts),
            Scale = new Vector2(ts, ts),
            Position = r.Position - new Vector2(64, 64),
            TextureRepeat = TextureRepeatEnum.Enabled,
        });

        // Ambient blood cells drift with the flow (left to right) and wrap around.
        string[] decor = { "decor_rbc", "decor_rbc", "decor_rbc_side", "decor_platelet" };
        for (int i = 0; i < 46; i++)
        {
            var tex = Art.Tile(decor[i % decor.Length]);
            var s = new Sprite2D
            {
                Texture = tex,
                Scale = new Vector2(ts, ts),
                Position = new Vector2(r.Position.X + Randf() * r.Size.X, r.Position.Y + Randf() * r.Size.Y),
                Rotation = Randf() * Mathf.Tau,
                Modulate = new Color(1, 1, 1, 0.55f + Randf() * 0.3f),
            };
            AddChild(s);
            drifters.Add(new Drifter
            {
                Spr = s,
                Vel = new Vector2(6f + Randf() * 10f, (Randf() - 0.5f) * 4f),
                Spin = (Randf() - 0.5f) * 0.6f,
            });
        }

        // Vessel walls. The SVG strip's bottom edge faces the arena, so each side is rotated/flipped.
        var wallTex = Art.Tile("wall_vessel");
        float t = WallThickness;
        var walls = new Node2D { ZIndex = 1 };
        AddChild(walls);
        walls.AddChild(new ColorRect
        {
            Color = new Color("#6e1c30"), // the outer colour of wall_vessel.svg
            Position = r.Position - new Vector2(200, t + 200),
            Size = new Vector2(r.Size.X + 400, 201),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        walls.AddChild(Wall(wallTex, r.Size.X + 2 * t, new Vector2(r.Position.X - t, r.Position.Y - t), 0, false));
        walls.AddChild(Wall(wallTex, r.Size.X + 2 * t, new Vector2(r.Position.X - t, r.End.Y), 0, true));
        walls.AddChild(Wall(wallTex, r.Size.Y + 2 * t, new Vector2(r.Position.X - t, r.End.Y + t), -Mathf.Pi / 2, false));
        walls.AddChild(Wall(wallTex, r.Size.Y + 2 * t, new Vector2(r.End.X + t, r.Position.Y - t), Mathf.Pi / 2, false));
    }

    static Sprite2D Wall(Texture2D tex, float length, Vector2 pos, float rot, bool flipV) => new()
    {
        Texture = tex,
        Centered = false,
        RegionEnabled = true,
        RegionRect = new Rect2(0, 0, length / Art.TileSize, WallThickness / Art.TileSize),
        Scale = new Vector2(Art.TileSize, Art.TileSize),
        TextureRepeat = TextureRepeatEnum.Enabled,
        Position = pos,
        Rotation = rot,
        FlipV = flipV,
    };

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        foreach (var d in drifters)
        {
            var p = d.Spr.Position + d.Vel * dt;
            if (p.X > rect.End.X + 10) p.X = rect.Position.X - 10;
            if (p.Y < rect.Position.Y - 10) p.Y = rect.End.Y + 10;
            if (p.Y > rect.End.Y + 10) p.Y = rect.Position.Y - 10;
            d.Spr.Position = p;
            d.Spr.Rotation += d.Spin * dt;
        }
    }

    static float Randf() => (float)Main.Rng.NextDouble();
}
