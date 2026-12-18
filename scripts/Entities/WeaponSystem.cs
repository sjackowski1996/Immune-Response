using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Up to 6 weapons that orbit the germ and fire on their own at the nearest enemy.</summary>
public partial class WeaponSystem : Node2D
{
    public const int MaxSlots = 6;
    const float MeleeDuration = 0.22f;

    public class Slot
    {
        public WeaponDef Def;
        public Sprite2D Spr;
        public float Cd, AtkT = -1, Recoil, ThrustLen;
        public Vector2 Aim = Vector2.Right, ThrustDir, Base;
        public readonly List<Enemy> Hit = new();
    }

    public readonly List<Slot> Slots = new();
    readonly List<Enemy> tmp = new();

    public bool Full => Slots.Count >= MaxSlots;

    public void Add(WeaponDef def)
    {
        if (Full) return;
        var s = new Sprite2D { Texture = GameData.Tex(def.Sprite) };
        AddChild(s);
        Slots.Add(new Slot { Def = def, Spr = s, Cd = (float)Main.Rng.NextDouble() * 0.4f });
    }

    public void Tick(float dt)
    {
        var main = Main.I;
        var player = main.Player;
        var st = player.Stats;
        int n = Slots.Count;
        for (int i = 0; i < n; i++)
        {
            var s = Slots[i];
            float ang = n == 1 ? 0.3f : Mathf.Tau * i / n + 0.3f;
            s.Base = player.Position + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 12f;

            bool melee = s.Def.Kind == "melee";
            float range = s.Def.Range + st["range"] * (melee ? 0.5f : 1f);
            var target = main.Enemies.Nearest(s.Base, range);
            if (target != null && s.AtkT < 0) s.Aim = (target.Pos - s.Base).Normalized();

            s.Cd -= dt;
            float dmg = s.Def.Damage * st.DamageMult;
            float cooldown = s.Def.Cooldown / st.AttackSpeedMult;

            if (!melee)
            {
                if (target != null && s.Cd <= 0)
                {
                    float speed = s.Def.ProjectileSpeed;
                    main.Projectiles.Fire(s.Def.Projectile, s.Base + s.Aim * 4f, s.Aim * speed,
                        dmg, s.Def.Pierce, s.Def.Knockback, range / speed * 1.15f + 0.1f);
                    s.Cd = cooldown;
                    s.Recoil = 3f;
                }
                s.Recoil = Mathf.MoveToward(s.Recoil, 0, 30f * dt);
                s.Spr.Position = s.Base - s.Aim * s.Recoil;
            }
            else
            {
                if (s.AtkT < 0 && target != null && s.Cd <= 0)
                {
                    s.AtkT = 0;
                    s.Hit.Clear();
                    s.Cd = cooldown;
                    s.ThrustDir = s.Aim;
                    s.ThrustLen = range;
                }
                if (s.AtkT >= 0)
                {
                    s.AtkT += dt;
                    float k = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, s.AtkT / MeleeDuration));
                    Vector2 pos = s.Base + s.ThrustDir * (k * (s.ThrustLen - 6f));
                    s.Spr.Position = pos;
                    if (s.AtkT < MeleeDuration * 0.6f)
                    {
                        main.Enemies.QueryCircle(pos + s.ThrustDir * 6f, 7f, tmp);
                        foreach (var e in tmp)
                        {
                            if (s.Hit.Contains(e)) continue;
                            s.Hit.Add(e);
                            main.DealDamage(e, dmg, s.ThrustDir, s.Def.Knockback);
                        }
                    }
                    if (s.AtkT >= MeleeDuration) s.AtkT = -1;
                }
                else s.Spr.Position = s.Base;
            }
            s.Spr.Rotation = s.Aim.Angle();
            s.Spr.FlipV = s.Aim.X < 0;
        }
    }
}
