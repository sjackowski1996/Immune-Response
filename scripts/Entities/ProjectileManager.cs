using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

public partial class ProjectileManager : Node2D
{
    class Proj
    {
        public Vector2 Pos, Vel;
        public float Dmg, Knock, Life;
        public int Pierce;
        public Sprite2D Spr;
        public readonly List<Enemy> Hit = new();
        public bool Alive;
    }

    readonly List<Proj> active = new();
    readonly Stack<Proj> pool = new();
    readonly List<Enemy> tmp = new();

    public void Fire(string sprite, Vector2 pos, Vector2 vel, float dmg, int pierce, float knock, float life)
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
        p.Pos = pos; p.Vel = vel; p.Dmg = dmg; p.Pierce = pierce; p.Knock = knock; p.Life = life;
        p.Hit.Clear();
        p.Alive = true;
        p.Spr.Position = pos;
        p.Spr.Rotation = vel.Angle();
        active.Add(p);
    }

    public void Tick(float dt)
    {
        var enemies = Main.I.Enemies;
        var bounds = Main.I.ArenaRect.Grow(24);
        foreach (var p in active)
        {
            p.Pos += p.Vel * dt;
            p.Life -= dt;
            if (p.Life <= 0 || !bounds.HasPoint(p.Pos)) { Kill(p); continue; }

            enemies.QueryCircle(p.Pos, 3f, tmp);
            foreach (var e in tmp)
            {
                if (p.Hit.Contains(e)) continue;
                p.Hit.Add(e);
                Main.I.DealDamage(e, p.Dmg, p.Vel.Normalized(), p.Knock);
                if (--p.Pierce < 0) { Kill(p); break; }
            }
            p.Spr.Position = p.Pos;
        }
        active.RemoveAll(p => !p.Alive);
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
        foreach (var p in active) Kill(p);
        active.Clear();
    }
}
