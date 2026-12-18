using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// Player-made hazards that live in the world: lobbed spores and their poison clouds, toxin mines,
/// plus short visual traces for beams and whip swings. All run in single loops and draw in one node.
/// </summary>
public partial class HazardManager : Node2D
{
    class Spore { public Vector2 From, To; public float T, Time, Dmg, Tick, Duration, Radius; public Sprite2D Spr; }
    class Cloud { public Vector2 Pos; public float Radius, Dmg, Tick, TickT, Life, MaxLife, Seed; }
    class Mine { public Vector2 Pos; public float Dmg, Radius, Knock, Arm, Life; public object Owner; public Sprite2D Spr; public bool Alive; }
    class Trace { public Vector2 A, B; public float Width, T, Life; public Color C; }
    class ArcTrace { public Vector2 Center; public float R, A0, A1, T, Life; }

    readonly List<Spore> spores = new();
    readonly List<Cloud> clouds = new();
    readonly List<Mine> mines = new();
    readonly List<Trace> traces = new();
    readonly List<ArcTrace> arcs = new();
    readonly Stack<Sprite2D> pool = new();
    readonly List<Enemy> tmp = new();
    float time;

    static readonly Color CloudColor = new("#8a3cc8");
    static readonly Color CloudDot = new("#c6ff8a");

    Sprite2D TakeSprite(string tex)
    {
        var s = pool.Count > 0 ? pool.Pop() : NewSprite();
        s.Texture = GameData.Tex(tex);
        s.Visible = true;
        s.Scale = Vector2.One;
        s.Modulate = Colors.White;
        s.Rotation = 0;
        s.ZIndex = 1;
        return s;
    }

    Sprite2D NewSprite()
    {
        var s = new Sprite2D { ZIndex = 1 };
        AddChild(s);
        return s;
    }

    void Release(Sprite2D s)
    {
        s.Visible = false;
        pool.Push(s);
    }

    // ---- Spawners (called by WeaponSystem) ----

    public void Lob(string tex, Vector2 from, Vector2 to, float dmg, float tick, float duration, float radius)
    {
        float flight = Mathf.Clamp(from.DistanceTo(to) / 220f, 0.2f, 0.6f);
        spores.Add(new Spore { From = from, To = to, Time = flight, Dmg = dmg, Tick = tick, Duration = duration, Radius = radius, Spr = TakeSprite(tex) });
    }

    public void PlaceMine(string tex, Vector2 pos, float dmg, float radius, float knock, float arm, float life, object owner, int maxForOwner)
    {
        // Too many from this weapon: the oldest fizzles out.
        int count = 0;
        foreach (var m in mines) if (m.Alive && m.Owner == owner) count++;
        for (int i = 0; i < mines.Count && count >= maxForOwner; i++)
        {
            if (!mines[i].Alive || mines[i].Owner != owner) continue;
            KillMine(mines[i]);
            count--;
        }
        var spr = TakeSprite(tex);
        spr.Position = pos;
        spr.ZIndex = -1; // under enemies
        mines.Add(new Mine { Pos = pos, Dmg = dmg, Radius = radius, Knock = knock, Arm = arm, Life = life, Owner = owner, Spr = spr, Alive = true });
    }

    /// <summary>Removes every mine belonging to a weapon (used when it is sold or combined).</summary>
    public void RemoveMines(object owner)
    {
        foreach (var m in mines) if (m.Alive && m.Owner == owner) KillMine(m);
    }

    public void BeamTrace(Vector2 a, Vector2 b, float width) =>
        traces.Add(new Trace { A = a, B = b, Width = width, Life = 0.14f, C = new Color("#c6ff8a") });

    public void WhipTrace(Vector2 center, float r, float a0, float a1) =>
        arcs.Add(new ArcTrace { Center = center, R = r, A0 = a0, A1 = a1, Life = 0.18f });

    // ---- Tick ----

    public void Tick(float dt)
    {
        time += dt;
        var enemies = Main.I.Enemies;

        for (int i = spores.Count - 1; i >= 0; i--)
        {
            var s = spores[i];
            s.T += dt;
            float k = Mathf.Min(1f, s.T / s.Time);
            Vector2 p = s.From.Lerp(s.To, k);
            s.Spr.Position = p + new Vector2(0, -Mathf.Sin(k * Mathf.Pi) * 18f); // arc through the air
            s.Spr.Rotation += dt * 8f;
            if (k < 1f) continue;
            clouds.Add(new Cloud { Pos = s.To, Radius = s.Radius, Dmg = s.Dmg, Tick = s.Tick, TickT = 0, Life = s.Duration, MaxLife = s.Duration, Seed = (float)Main.Rng.NextDouble() * 10f });
            Main.I.Fx.Ring(s.To, s.Radius, CloudDot);
            Release(s.Spr);
            spores.RemoveAt(i);
        }

        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            var c = clouds[i];
            c.Life -= dt;
            c.TickT -= dt;
            if (c.TickT <= 0)
            {
                c.TickT += c.Tick;
                enemies.QueryCircle(c.Pos, c.Radius, tmp);
                foreach (var e in tmp) Main.I.DealDamage(e, c.Dmg, Vector2.Zero, 0);
            }
            if (c.Life <= 0) clouds.RemoveAt(i);
        }

        foreach (var m in mines)
        {
            if (!m.Alive) continue;
            m.Life -= dt;
            m.Arm -= dt;
            if (m.Life <= 0) { KillMine(m); continue; }
            bool armed = m.Arm <= 0;
            // Armed mines blink their core.
            m.Spr.Modulate = armed && ((int)(time * 4) % 2 == 0) ? new Color(1.4f, 1.4f, 1.4f) : new Color(1, 1, 1, armed ? 1f : 0.6f);
            if (!armed) continue;
            enemies.QueryCircle(m.Pos, 4f, tmp);
            if (tmp.Count == 0) continue;
            enemies.QueryCircle(m.Pos, m.Radius, tmp);
            foreach (var e in tmp)
            {
                Vector2 dir = (e.Pos - m.Pos).Normalized();
                Main.I.DealDamage(e, m.Dmg, dir, m.Knock);
            }
            Main.I.Fx.Ring(m.Pos, m.Radius, new Color("#b6f03c"));
            Main.I.Fx.Ring(m.Pos, m.Radius * 0.5f, new Color("#eaff9a"));
            Main.I.Shake(1.5f);
            KillMine(m);
        }
        mines.RemoveAll(m => !m.Alive);

        foreach (var t in traces) t.T += dt;
        traces.RemoveAll(t => t.T >= t.Life);
        foreach (var a in arcs) a.T += dt;
        arcs.RemoveAll(a => a.T >= a.Life);

        QueueRedraw();
    }

    void KillMine(Mine m)
    {
        if (!m.Alive) return;
        m.Alive = false;
        Release(m.Spr);
    }

    public void ClearAll()
    {
        foreach (var s in spores) Release(s.Spr);
        spores.Clear();
        clouds.Clear();
        foreach (var m in mines) KillMine(m);
        mines.Clear();
        traces.Clear();
        arcs.Clear();
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var c in clouds)
        {
            float fade = Mathf.Min(1f, c.Life / 0.4f) * Mathf.Min(1f, (c.MaxLife - c.Life) / 0.15f + 0.3f);
            DrawCircle(c.Pos, c.Radius, new Color(CloudColor, 0.22f * fade));
            DrawArc(c.Pos, c.Radius, 0, Mathf.Tau, 24, new Color(CloudColor, 0.55f * fade), 1f);
            // Drifting spores inside the cloud.
            for (int i = 0; i < 7; i++)
            {
                float a = c.Seed + i * 2.4f + time * (0.6f + i * 0.1f);
                float r = c.Radius * (0.25f + 0.6f * ((i * 37) % 10) / 10f);
                Vector2 p = c.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                DrawRect(new Rect2(p.Round(), new Vector2(1, 1)), new Color(CloudDot, 0.8f * fade));
            }
        }
        foreach (var t in traces)
        {
            float k = 1f - t.T / t.Life;
            DrawLine(t.A, t.B, new Color("#6fd64a", 0.6f * k), t.Width * 1.6f);
            DrawLine(t.A, t.B, new Color("#eaff9a", k), Mathf.Max(1f, t.Width * 0.5f));
        }
        foreach (var a in arcs)
        {
            float k = 1f - a.T / a.Life;
            DrawArc(a.Center, a.R, a.A0, a.A1, 16, new Color("#c6ff8a", 0.7f * k), 2f);
            DrawArc(a.Center, a.R - 3f, a.A0, a.A1, 16, new Color("#6fd64a", 0.4f * k), 1f);
        }
    }
}
