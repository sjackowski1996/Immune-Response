using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Biomass drops. Pulled to the player inside pickup range; auto-collected at wave end.</summary>
public partial class PickupManager : Node2D
{
    public class Pickup
    {
        public Vector2 Pos, Vel;
        public int Value;
        public float T, MagnetT;
        public bool Magnet, Alive;
        public Sprite2D Spr;
    }

    public readonly List<Pickup> Active = new();
    readonly Stack<Sprite2D> pool = new();

    public void Spawn(Vector2 pos, int value)
    {
        Sprite2D s = pool.Count > 0 ? pool.Pop() : NewSprite();
        s.Visible = true;
        s.Texture = GameData.Tex("biomass");
        float scale = 1f + Mathf.Min(0.6f, 0.15f * (value - 1));
        s.Scale = new Vector2(scale, scale);
        float a = (float)Main.Rng.NextDouble() * Mathf.Tau;
        Active.Add(new Pickup
        {
            Pos = pos, Value = value, Spr = s, Alive = true,
            Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 40f,
            T = (float)Main.Rng.NextDouble() * 6f,
        });
    }

    Sprite2D NewSprite()
    {
        var s = new Sprite2D();
        AddChild(s);
        return s;
    }

    public void Tick(float dt)
    {
        var player = Main.I.Player;
        Vector2 pp = player.Position;
        float range = player.Stats["pickup_range"];
        foreach (var p in Active)
        {
            p.T += dt;
            Vector2 d = pp - p.Pos;
            float dist = d.Length();
            if (!p.Magnet && dist < range) p.Magnet = true;
            if (p.Magnet)
            {
                p.MagnetT += dt;
                p.Vel = d / Mathf.Max(dist, 0.01f) * Mathf.Min(420f, 140f + p.MagnetT * 700f);
            }
            else p.Vel = p.Vel.Lerp(Vector2.Zero, Mathf.Min(1f, 6f * dt));
            p.Pos += p.Vel * dt;
            if (dist < 6f)
            {
                Collect(p);
                Main.I.GainBiomass(p.Value);
                continue;
            }
            p.Spr.Position = p.Pos + new Vector2(0, Mathf.Sin(p.T * 4f));
        }
        Active.RemoveAll(p => !p.Alive);
    }

    void Collect(Pickup p)
    {
        p.Alive = false;
        p.Spr.Visible = false;
        pool.Push(p.Spr);
    }

    /// <summary>Collects every remaining drop and returns the total value.</summary>
    public int CollectAll()
    {
        int total = 0;
        foreach (var p in Active)
        {
            if (!p.Alive) continue;
            total += p.Value;
            Collect(p);
        }
        Active.Clear();
        return total;
    }
}
