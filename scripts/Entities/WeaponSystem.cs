using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// Up to 6 weapons that orbit the germ and attack on their own. Each weapon has a tier (I-IV);
/// two of the same weapon and tier combine into one of the next tier.
/// </summary>
public partial class WeaponSystem : Node2D
{
    public const int MaxSlots = 6;
    const float MeleeDuration = 0.22f;
    const float WhipDuration = 0.24f;

    public class Slot
    {
        public WeaponDef Def;
        public int Tier = 1;
        public Sprite2D Spr;
        public float Cd, AtkT = -1, Recoil, ThrustLen;
        public Vector2 Aim = Vector2.Right, ThrustDir, Base;
        public float Side = 1; // cartoon style: which side a lone weapon is held on, eased from -1 to 1
        public readonly List<Enemy> Hit = new();
    }

    public readonly List<Slot> Slots = new();
    readonly List<Enemy> tmp = new();

    public bool Full => Slots.Count >= MaxSlots;

    public Slot Add(WeaponDef def, int tier = 1)
    {
        if (Full) return null;
        var s = new Sprite2D();
        Art.Dress(s, def.Sprite);
        AddChild(s);
        var slot = new Slot { Def = def, Tier = tier, Spr = s, Cd = (float)Main.Rng.NextDouble() * 0.4f };
        Slots.Add(slot);
        ApplyTierLook(slot);
        return slot;
    }

    public void Remove(Slot slot)
    {
        if (!Slots.Remove(slot)) return;
        Main.I.Hazards.RemoveMines(slot);
        slot.Spr.QueueFree();
    }

    /// <summary>Another weapon with the same id and tier, if any (and not already max tier).</summary>
    public Slot FindPartner(Slot slot)
    {
        if (slot.Tier >= Tiers.Max) return null;
        foreach (var o in Slots)
            if (o != slot && o.Def.Id == slot.Def.Id && o.Tier == slot.Tier) return o;
        return null;
    }

    public Slot FindPartner(WeaponDef def, int tier)
    {
        if (tier >= Tiers.Max) return null;
        foreach (var o in Slots)
            if (o.Def.Id == def.Id && o.Tier == tier) return o;
        return null;
    }

    /// <summary>Merges slot with its partner into one weapon of the next tier.</summary>
    public bool Combine(Slot slot)
    {
        var partner = FindPartner(slot);
        if (partner == null) return false;
        Remove(partner);
        Promote(slot);
        return true;
    }

    /// <summary>Raises a weapon one tier (combining, or buying a copy when slots are full).</summary>
    public void Promote(Slot slot)
    {
        if (slot.Tier >= Tiers.Max) return;
        Main.I.Hazards.RemoveMines(slot);
        slot.Tier++;
        ApplyTierLook(slot);
        Main.I.Fx.Ring(slot.Spr.GlobalPosition, 8, Tiers.Color(slot.Tier));
    }

    static void ApplyTierLook(Slot s)
    {
        // Slightly bigger at higher tiers so upgrades read at a glance.
        float sc = (1f + 0.08f * (s.Tier - 1)) * Art.Scale;
        s.Spr.Scale = new Vector2(sc, sc);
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
            var d = s.Def;
            float ang = n == 1 ? 0.3f : Mathf.Tau * i / n + 0.3f;
            s.Base = player.Position + (Art.Cartoon ? HeldAt(s, i, n, dt) : new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 12f);

            bool close = d.Kind == "melee" || d.Kind == "whip";
            float range = d.Range + st["range"] * (close ? 0.5f : 1f);
            var target = main.Enemies.Nearest(s.Base, range);
            if (target != null && s.AtkT < 0) s.Aim = (target.Pos - s.Base).Normalized();
            else if (Art.Cartoon && n > 1 && s.AtkT < 0) // rest pointing away from his body
                s.Aim = Vector2.FromAngle(Mathf.LerpAngle(s.Aim.Angle(), i % 2 == 0 ? 0 : Mathf.Pi, Mathf.Min(1f, 8f * dt)));

            s.Cd -= dt;
            float dmg = d.DamageAt(s.Tier) * st.DamageMult;
            float cooldown = d.CooldownAt(s.Tier) / st.AttackSpeedMult;
            bool ready = s.Cd <= 0 && s.AtkT < 0;

            switch (d.Kind)
            {
                case "melee": Melee(s, target, range, dmg, cooldown, dt); break;
                case "whip": Whip(s, target, range, dmg, cooldown, dt); break;
                default:
                    if (ready && Fire(s, target, range, dmg)) { s.Cd = cooldown; s.Recoil = 3f; }
                    s.Recoil = Mathf.MoveToward(s.Recoil, 0, 30f * dt);
                    s.Spr.Position = s.Base - s.Aim * s.Recoil;
                    break;
            }
            s.Spr.Rotation = s.Aim.Angle();
            s.Spr.FlipV = s.Aim.X < 0;
        }
    }

    // Cartoon style: pairs of hands, upper then lower then above the shoulders.
    static readonly Vector2[] Holds = { new(15, -6), new(-15, -6), new(15, 6), new(-15, 6), new(13, -18), new(-13, -18) };

    static Vector2 HeldAt(Slot s, int i, int n, float dt)
    {
        if (n > 1) return Holds[i];
        // A lone weapon swaps to whichever side it is aiming at.
        s.Side = Mathf.MoveToward(s.Side, s.Aim.X < 0 ? -1 : 1, 10f * dt);
        return new Vector2(15 * s.Side, -1);
    }

    /// <summary>Ranged, homing, beam, lob and mine weapons. Returns true if it attacked.</summary>
    bool Fire(Slot s, Enemy target, float range, float dmg)
    {
        var main = Main.I;
        var d = s.Def;
        int count = d.CountAt(s.Tier);
        switch (d.Kind)
        {
            case "mine":
                // No aiming: drop a mine at your feet whenever cells are nearby.
                if (main.Enemies.Nearest(main.Player.Position, range) == null) return false;
                main.Hazards.PlaceMine(d.Projectile, main.Player.Position, dmg, d.AreaAt(s.Tier), d.Knockback,
                    d.ArmTime, d.Duration, s, d.MaxMines + count - 1);
                return true;

            case "lob":
                if (target == null) return false;
                for (int k = 0; k < count; k++)
                {
                    Vector2 off = k == 0 ? Vector2.Zero
                        : new Vector2((float)Main.Rng.NextDouble() - 0.5f, (float)Main.Rng.NextDouble() - 0.5f) * 50f;
                    main.Hazards.Lob(d.Projectile, s.Base, target.Pos + off, dmg, d.Tick, d.Duration, d.AreaAt(s.Tier));
                }
                return true;

            case "beam":
            {
                if (target == null) return false;
                Vector2 a = s.Base + s.Aim * 4f, b = s.Base + s.Aim * range;
                float w = d.Width;
                foreach (var e in main.Enemies.Active)
                {
                    if (!e.Alive) continue;
                    float r = w + e.Def.Radius;
                    if (DistToSegmentSq(e.Pos, a, b) < r * r) tmp.Add(e);
                }
                foreach (var e in tmp) main.DealDamage(e, dmg, s.Aim, d.Knockback);
                tmp.Clear();
                main.Hazards.BeamTrace(a, b, w);
                return true;
            }

            default: // ranged, homing
            {
                if (target == null) return false;
                float speed = d.ProjectileSpeed;
                float life = d.Kind == "homing" ? d.Duration : range / speed * 1.15f + 0.1f;
                float turn = d.Kind == "homing" ? d.Turn : 0f;
                float spread = Mathf.DegToRad(d.Spread);
                for (int k = 0; k < count; k++)
                {
                    float off = count == 1 ? 0 : -spread / 2 + spread * k / (count - 1);
                    if (count > 1) off += ((float)Main.Rng.NextDouble() - 0.5f) * 0.08f;
                    Vector2 dir = s.Aim.Rotated(off);
                    main.Projectiles.Fire(d.Projectile, s.Base + dir * (Art.Cartoon ? 8f : 4f), dir * speed,
                        dmg, d.PierceAt(s.Tier), d.Knockback, life, turn);
                }
                return true;
            }
        }
    }

    void Melee(Slot s, Enemy target, float range, float dmg, float cooldown, float dt)
    {
        var main = Main.I;
        if (s.AtkT < 0 && target != null && s.Cd <= 0)
        {
            s.AtkT = 0;
            s.Hit.Clear();
            s.Cd = cooldown;
            s.ThrustDir = s.Aim;
            s.ThrustLen = range;
        }
        if (s.AtkT < 0) { s.Spr.Position = s.Base; return; }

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

    /// <summary>Sweeps an arc in front of the germ; everything the lash passes over is hit once.</summary>
    void Whip(Slot s, Enemy target, float range, float dmg, float cooldown, float dt)
    {
        var main = Main.I;
        float arc = Mathf.DegToRad(s.Def.Arc);
        Vector2 center = main.Player.Position;
        if (s.AtkT < 0 && target != null && s.Cd <= 0)
        {
            s.AtkT = 0;
            s.Hit.Clear();
            s.Cd = cooldown;
            s.ThrustDir = (target.Pos - center).Normalized();
            s.ThrustLen = range;
            float mid = s.ThrustDir.Angle();
            main.Hazards.WhipTrace(center, range, mid - arc / 2, mid + arc / 2);
        }
        if (s.AtkT < 0) { s.Spr.Position = s.Base; return; }

        s.AtkT += dt;
        float k = Mathf.Min(1f, s.AtkT / WhipDuration);
        float a = s.ThrustDir.Angle() - arc / 2 + arc * k;
        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        s.Aim = dir;
        s.Spr.Position = center + dir * (s.ThrustLen * 0.55f);
        // Sample along the lash so fast swings don't skip enemies.
        for (int j = 1; j <= 3; j++)
        {
            main.Enemies.QueryCircle(center + dir * (s.ThrustLen * j / 3f), 7f, tmp);
            foreach (var e in tmp)
            {
                if (s.Hit.Contains(e)) continue;
                s.Hit.Add(e);
                main.DealDamage(e, dmg, dir, s.Def.Knockback);
            }
        }
        if (s.AtkT >= WhipDuration) s.AtkT = -1;
    }

    static float DistToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp((p - a).Dot(ab) / Mathf.Max(0.0001f, ab.LengthSquared()), 0f, 1f);
        return p.DistanceSquaredTo(a + ab * t);
    }
}
