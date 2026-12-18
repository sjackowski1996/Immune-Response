using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Player shots (hit enemies) and hostile shots (hit the player), pooled and run in one loop.</summary>
public partial class ProjectileManager : Node2D
{
    class Proj
    {
        public Vector2 Pos, Vel;
        public float Dmg, Knock, Life, Turn;
        public int Pierce;
        public bool Hostile;
        public Sprite2D Spr;
        public readonly List<Enemy> Hit = new();
        public bool Alive;
    }

    const float HostileRadius = 3f;

    readonly List<Proj> active = new();
    readonly Stack<Proj> pool = new();
    readonly List<Enemy> tmp = new();
    bool ticking, clearRequested;

    Proj Take(string sprite, Vector2 pos, Vector2 vel, float life)
    {
        Proj p;
        if (pool.Count > 0) p = pool.Pop();
        else
        {
            p = new Proj { Spr = new Sprite2D() };
            AddChild(p.Spr);
        }
        p.Spr.Texture = GameData.Tex(sprite);
        p.Spr.Visible = true;
        p.Pos = pos; p.Vel = vel; p.Life = life;
        p.Hit.Clear();
        p.Alive = true;
        p.Spr.Position = pos;
        p.Spr.Rotation = vel.Angle();
        active.Add(p);
        return p;
    }

    /// <summary>A player shot. turn &gt; 0 makes it curve toward the nearest enemy (radians per second).</summary>
    public void Fire(string sprite, Vector2 pos, Vector2 vel, float dmg, int pierce, float knock, float life, float turn = 0)
    {
        var p = Take(sprite, pos, vel, life);
        p.Dmg = dmg; p.Pierce = pierce; p.Knock = knock; p.Hostile = false; p.Turn = turn;
    }

    /// <summary>An enemy shot that damages the player on touch.</summary>
    public void FireHostile(string sprite, Vector2 pos, Vector2 vel, float dmg, float life)
    {
        var p = Take(sprite, pos, vel, life);
        p.Dmg = dmg; p.Pierce = 0; p.Knock = 0; p.Hostile = true; p.Turn = 0;
    }

    public void Tick(float dt)
    {
        var enemies = Main.I.Enemies;
        var player = Main.I.Player;
        var bounds = Main.I.ArenaRect.Grow(24);
        ticking = true;
        foreach (var p in active)
        {
            if (!p.Alive || clearRequested) continue;
            p.Pos += p.Vel * dt;
            p.Life -= dt;
            if (p.Life <= 0 || !bounds.HasPoint(p.Pos)) { Kill(p); continue; }

            if (p.Hostile)
            {
                p.Spr.Rotation += dt * 6f;
                if (p.Pos.DistanceTo(player.Position) < HostileRadius + Player.Radius)
                {
                    player.TakeDamage(p.Dmg);
                    Kill(p);
                    continue;
                }
            }
            else
            {
                if (p.Turn > 0)
                {
                    var target = enemies.Nearest(p.Pos, 140f);
                    if (target != null)
                    {
                        float cur = p.Vel.Angle();
                        float want = (target.Pos - p.Pos).Angle();
                        float diff = Mathf.Wrap(want - cur, -Mathf.Pi, Mathf.Pi);
                        float step = Mathf.Clamp(diff, -p.Turn * dt, p.Turn * dt);
                        p.Vel = p.Vel.Rotated(step);
                        p.Spr.Rotation = p.Vel.Angle();
                    }
                }
                enemies.QueryCircle(p.Pos, 3f, tmp);
                foreach (var e in tmp)
                {
                    if (p.Hit.Contains(e)) continue;
                    p.Hit.Add(e);
                    Main.I.DealDamage(e, p.Dmg, p.Vel.Normalized(), p.Knock);
                    if (--p.Pierce < 0) { Kill(p); break; }
                }
            }
            p.Spr.Position = p.Pos;
        }
        ticking = false;
        if (clearRequested) { clearRequested = false; ClearAll(); }
        active.RemoveAll(p => !p.Alive);
    }

    /// <summary>Positions of live hostile shots (used by the dev autopilot).</summary>
    public void HostilePositions(List<Vector2> into)
    {
        into.Clear();
        foreach (var p in active)
            if (p.Alive && p.Hostile) into.Add(p.Pos);
    }

    void Kill(Proj p)
    {
        if (!p.Alive) return;
        p.Alive = false;
        p.Spr.Visible = false;
        pool.Push(p);
    }

    public void ClearAll()
    {
        // Can be triggered mid-loop (a shot kills the boss): finish the loop first.
        if (ticking) { clearRequested = true; return; }
        foreach (var p in active) Kill(p);
        active.Clear();
    }
}
