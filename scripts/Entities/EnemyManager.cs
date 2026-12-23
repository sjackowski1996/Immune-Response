using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

public class Enemy
{
    public EnemyDef Def;
    public Sprite2D Spr;
    public Vector2 Pos, Knock, ChargeDir;
    public float Hp, MaxHp, Dmg, Flash, Wobble, Timer;
    public int State; // charge AI: 0 approach, 1 windup, 2 charging (bosses use 1 for any windup)
    public bool Alive;
    public BossBrain Brain; // set for bosses only
}

/// <summary>
/// Runs every enemy in one loop (no per-enemy nodes or physics) with a spatial grid,
/// so hundreds of cells stay cheap. Sprites are pooled.
/// </summary>
public partial class EnemyManager : Node2D
{
    public readonly List<Enemy> Active = new();

    readonly Stack<Sprite2D> pool = new();
    readonly Dictionary<long, List<Enemy>> grid = new();
    readonly Stack<List<Enemy>> listPool = new();
    const float Cell = 32f;
    const float MaxRadius = 22f; // largest enemy radius (bosses), used to widen hit queries

    static long CellKey(int x, int y) => ((long)x << 32) ^ (uint)y;
    static int CellOf(float v) => Mathf.FloorToInt(v / Cell);

    public Enemy Spawn(EnemyDef def, Vector2 pos, float hpMult, float dmgMult)
    {
        Sprite2D s = pool.Count > 0 ? pool.Pop() : NewSprite();
        Art.Dress(s, def.Sprite);
        if (def.Radius > 15) Boil.Apply(s, 0, 0.8f, 7f); // bosses: bigger, slower-looking wobbles
        else Boil.Apply(s, Boil.NextSeed());
        s.Rotation = 0;
        s.Visible = true;
        s.Position = pos;
        s.Offset = Vector2.Zero;
        s.Modulate = Colors.White;
        var e = new Enemy
        {
            Def = def, Spr = s, Pos = pos,
            Hp = def.Hp * hpMult, MaxHp = def.Hp * hpMult, Dmg = def.Damage * dmgMult,
            Alive = true, Wobble = (float)Main.Rng.NextDouble() * 6f,
            Timer = (float)Main.Rng.NextDouble(),
        };
        Active.Add(e);
        return e;
    }

    Sprite2D NewSprite()
    {
        var s = new Sprite2D();
        AddChild(s);
        return s;
    }

    void Release(Sprite2D s)
    {
        s.Visible = false;
        pool.Push(s);
    }

    void RebuildGrid()
    {
        foreach (var list in grid.Values) { list.Clear(); listPool.Push(list); }
        grid.Clear();
        foreach (var e in Active)
        {
            if (!e.Alive) continue;
            long k = CellKey(CellOf(e.Pos.X), CellOf(e.Pos.Y));
            if (!grid.TryGetValue(k, out var list))
            {
                list = listPool.Count > 0 ? listPool.Pop() : new List<Enemy>();
                grid[k] = list;
            }
            list.Add(e);
        }
    }

    public void Tick(float dt)
    {
        RebuildGrid();
        var player = Main.I.Player;
        Vector2 pp = player.Position;
        Rect2 arena = Main.I.ArenaRect;

        foreach (var e in Active)
        {
            if (!e.Alive) continue;
            Vector2 to = pp - e.Pos;
            float dist = to.Length();
            Vector2 dir = dist > 0.01f ? to / dist : Vector2.Zero;

            Vector2 move = e.Brain != null ? e.Brain.Move(e, dir, dist, dt)
                : e.Def.Behavior == "charge" ? ChargeAI(e, dir, dist, dt)
                : dir * e.Def.Speed;

            // Soft separation so swarms spread out instead of stacking.
            Vector2 sep = Vector2.Zero;
            int cx = CellOf(e.Pos.X), cy = CellOf(e.Pos.Y);
            for (int gx = -1; gx <= 1; gx++)
            for (int gy = -1; gy <= 1; gy++)
            {
                if (!grid.TryGetValue(CellKey(cx + gx, cy + gy), out var list)) continue;
                foreach (var o in list)
                {
                    if (o == e || !o.Alive) continue;
                    Vector2 d = e.Pos - o.Pos;
                    float min = e.Def.Radius + o.Def.Radius;
                    float l2 = d.LengthSquared();
                    if (l2 >= min * min) continue;
                    if (l2 < 0.0001f) { sep += new Vector2((float)Main.Rng.NextDouble() - 0.5f, (float)Main.Rng.NextDouble() - 0.5f); continue; }
                    float l = Mathf.Sqrt(l2);
                    sep += d / l * (min - l);
                }
            }

            if (e.Brain != null) sep *= 0.05f; // small fry barely nudge a boss
            e.Pos += (move + e.Knock) * dt + sep * 0.35f;
            e.Knock = e.Knock.Lerp(Vector2.Zero, Mathf.Min(1f, 10f * dt));
            e.Pos = Arena.Keep(arena, e.Pos, e.Def.Radius);

            if (pp.DistanceTo(e.Pos) < e.Def.Radius + Player.Radius) player.TakeDamage(e.Dmg);

            // Visuals
            e.Flash -= dt;
            e.Wobble += dt * 6f;
            float w = 0.06f * Mathf.Sin(e.Wobble);
            e.Spr.Position = e.Pos;
            if (Art.Cartoon) w += CartoonMotion(e, dt);
            e.Spr.Scale = new Vector2(1 + w, 1 - w) * Art.Scale;
            if (Mathf.Abs(dir.X) > 0.1f) e.Spr.FlipH = dir.X < 0;
            if (e.State == 1)
            {
                e.Spr.Offset = new Vector2(Main.Rng.Next(-1, 2), Main.Rng.Next(-1, 2)) / Art.Scale;
                e.Spr.Modulate = new Color(1.6f, 0.8f, 0.8f);
            }
            else
            {
                e.Spr.Offset = Vector2.Zero;
                e.Spr.Modulate = e.Flash > 0 ? new Color(4, 4, 4) : Colors.White;
            }
        }
        Active.RemoveAll(e => !e.Alive);
    }

    /// <summary>Waddle, charge spin and a squash when hit (or just spawned). Returns extra squash.</summary>
    static float CartoonMotion(Enemy e, float dt)
    {
        if (e.Brain == null && e.State == 2) e.Spr.Rotation += (e.ChargeDir.X < 0 ? -20f : 20f) * dt;
        else e.Spr.Rotation = (e.Brain != null ? 0.03f : 0.13f) * Mathf.Sin(e.Wobble * 1.3f);
        float sinceHit = 0.08f - e.Flash;
        return (e.Brain != null ? 0.05f : 0.28f) * Mathf.Max(0, 1f - sinceHit / 0.2f);
    }

    static Vector2 ChargeAI(Enemy e, Vector2 dir, float dist, float dt)
    {
        e.Timer -= dt;
        switch (e.State)
        {
            case 0:
                if (dist < e.Def.ChargeRange && e.Timer <= 0) { e.State = 1; e.Timer = e.Def.Windup; }
                return dir * e.Def.Speed;
            case 1:
                if (e.Timer <= 0) { e.State = 2; e.Timer = e.Def.ChargeTime; e.ChargeDir = dir; }
                return Vector2.Zero;
            default:
                if (e.Timer <= 0) { e.State = 0; e.Timer = e.Def.ChargeCooldown; }
                return e.ChargeDir * e.Def.ChargeSpeed;
        }
    }

    public Enemy Nearest(Vector2 pos, float range)
    {
        Enemy best = null;
        float bestD = range * range;
        foreach (var e in Active)
        {
            if (!e.Alive) continue;
            float d = pos.DistanceSquaredTo(e.Pos);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    /// <summary>Enemies whose body overlaps the circle. Uses last frame's grid.</summary>
    public void QueryCircle(Vector2 c, float radius, List<Enemy> results)
    {
        results.Clear();
        float reach = radius + MaxRadius;
        int x0 = CellOf(c.X - reach), x1 = CellOf(c.X + reach);
        int y0 = CellOf(c.Y - reach), y1 = CellOf(c.Y + reach);
        for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
        {
            if (!grid.TryGetValue(CellKey(x, y), out var list)) continue;
            foreach (var e in list)
            {
                if (!e.Alive) continue;
                float rr = radius + e.Def.Radius;
                if (c.DistanceSquaredTo(e.Pos) < rr * rr) results.Add(e);
            }
        }
    }

    /// <summary>Returns true if the hit killed the enemy.</summary>
    public bool Damage(Enemy e, float amount, Vector2 dir, float knock)
    {
        if (!e.Alive) return false;
        e.Hp -= amount;
        e.Flash = 0.08f;
        e.Knock += dir * knock * 12f * (1f - e.Def.KnockbackResist);
        if (e.Hp > 0) return false;
        e.Alive = false;
        Release(e.Spr);
        Main.I.OnEnemyKilled(e);
        e.Brain?.OnDeath();
        return true;
    }

    public void ClearAll()
    {
        foreach (var e in Active)
        {
            if (!e.Alive) continue;
            e.Alive = false;
            Main.I.Fx.Ring(e.Pos, e.Def.Radius + 4, new Color("#bfe6ff"));
            Release(e.Spr);
        }
        Active.Clear();
    }
}
