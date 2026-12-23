using Godot;
using System;

namespace ImmuneResponse;

public partial class Player : Node2D
{
    public event Action Died;

    public Stats Stats = new();
    public float Hp;
    /// <summary>Ids of shop mutations bought this run; the germ wears each of them.</summary>
    public readonly System.Collections.Generic.HashSet<string> Worn = new();
    public const float Radius = 6f;

    Sprite2D spr; // pixel style
    GermRig rig;  // cartoon style
    float invuln, flash, regenTimer, bob;

    public override void _Ready()
    {
        if (Art.Cartoon) AddChild(rig = new GermRig(true) { Position = new Vector2(0, -3) }); // hit circle on his belly, not his forehead
        else AddChild(spr = new Sprite2D { Texture = GameData.Tex("germ_bacterium") });
        Hp = Stats.MaxHp;
    }

    public void Tick(float dt)
    {
        var main = Main.I;
        Vector2 input = main.Auto != null
            ? main.Auto.Move
            : Input.GetVector("move_left", "move_right", "move_up", "move_down");

        Position += input * Stats.MoveSpeed * dt;
        var r = main.ArenaRect.Grow(-Radius);
        Position = Position.Clamp(r.Position, r.End);

        invuln -= dt;
        flash -= dt;
        if (rig != null) rig.Animate(dt, input, flash > 0, invuln > 0);
        else AnimatePixel(dt, input);

        // hp_regen = HP restored every 5 seconds
        float regen = Stats["hp_regen"];
        if (regen > 0 && Hp < Stats.MaxHp)
        {
            regenTimer += dt;
            float interval = 5f / regen;
            while (regenTimer >= interval) { regenTimer -= interval; Heal(1); }
        }
    }

    void AnimatePixel(float dt, Vector2 input)
    {
        if (Mathf.Abs(input.X) > 0.1f) spr.FlipH = input.X < 0;

        // Squishy cell wobble, faster while swimming.
        bob += dt * (input == Vector2.Zero ? 3f : 12f);
        float w = 0.07f * Mathf.Sin(bob);
        spr.Scale = new Vector2(1 + w, 1 - w);
        spr.Modulate = flash > 0 ? new Color(4, 4, 4)
            : invuln > 0 ? new Color(1, 1, 1, 0.55f)
            : Colors.White;
    }

    public void TakeDamage(float amount)
    {
        if (invuln > 0 || Hp <= 0) return;
        var fx = Main.I.Fx;
        if (Main.Rng.NextDouble() < Stats.DodgeChance)
        {
            fx.Text(Position, "dodge", new Color("#c6ff8a"));
            invuln = 0.2f;
            return;
        }
        int dmg = Math.Max(1, (int)MathF.Round(amount * Stats.ArmorFactor));
        if (Main.I.Auto?.God == true) dmg = 0;
        Hp -= dmg;
        invuln = 0.4f;
        flash = 0.08f;
        rig?.Hit();
        Main.I.Shake(3f);
        fx.Text(Position, dmg.ToString(), new Color("#ff4a5a"));
        if (Hp <= 0)
        {
            Hp = 0;
            Died?.Invoke();
        }
    }

    public void Wear(string mutationId)
    {
        if (Worn.Add(mutationId)) rig?.Dress(Worn);
    }

    public void Heal(float amount)
    {
        if (Hp <= 0) return;
        float before = Hp;
        Hp = Mathf.Min(Hp + amount, Stats.MaxHp);
        if (Hp > before) Main.I.Fx.Text(Position, $"+{Hp - before:0}", new Color("#6fd64a"));
    }

    public void FullHeal() => Hp = Stats.MaxHp;
}
