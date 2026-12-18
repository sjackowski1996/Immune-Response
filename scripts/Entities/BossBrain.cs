using Godot;

namespace ImmuneResponse;

/// <summary>
/// Drives a boss enemy: pursue, then the next attack in its pattern (lunge, burst, summon), then rest.
/// Below phase2_at HP it enrages: faster, shorter rests, double rings.
/// The body is a normal Enemy in EnemyManager, so weapons, hit flashes and contact damage just work.
/// This node only decides movement and draws attack warnings under the enemies.
/// </summary>
public partial class BossBrain : Node2D
{
    enum S { Pursue, LungeWindup, Lunge, BurstWindup, SummonWindup, Rest }

    public Enemy Body;
    public BossDef Def;
    public bool Enraged, Dead;
    public float FightTime, DeadTime;
    public bool Telegraphing => state == S.LungeWindup;
    public bool Relunging => state == S.LungeWindup && lungesLeft >= 1 && Enraged && lungesLeft < Def.Phase2Lunges;
    public float SinceEnragedBurst = 99f; // dev autopilot screenshots

    S state = S.Pursue;
    float timer = 1.5f;
    int cycle;
    Vector2 lungeDir;
    int ringsQueued, lungesLeft;
    float ringTimer, ringOffset, ringStep;

    float SpeedMult => Enraged ? Def.Phase2SpeedMult : 1f;
    float RestMult => Enraged ? Def.Phase2RestMult : 1f;
    float DmgMult => Body.Dmg / Mathf.Max(0.01f, Def.Damage);
    float LungeLength => Def.LungeSpeed * SpeedMult * Def.LungeTime;

    public void Attach(Enemy e)
    {
        Body = e;
        Def = (BossDef)e.Def;
        e.Brain = this;
    }

    /// <summary>Called by EnemyManager each frame. Returns the boss velocity.</summary>
    public Vector2 Move(Enemy e, Vector2 dir, float dist, float dt)
    {
        FightTime += dt;
        SinceEnragedBurst += dt;
        if (!Enraged && e.Hp <= e.MaxHp * Def.Phase2At) Enrage();

        timer -= dt;
        if (ringsQueued > 0 && (ringTimer -= dt) <= 0)
        {
            ringsQueued--;
            ringTimer = 0.35f;
            Ring(e.Pos, ringOffset += ringStep);
        }

        Vector2 v = Vector2.Zero;
        switch (state)
        {
            case S.Pursue:
                v = dir * Def.Speed * SpeedMult;
                if (timer <= 0) NextAttack(e, dir, dist);
                break;
            case S.LungeWindup:
                if (timer <= 0)
                {
                    state = S.Lunge;
                    timer = Def.LungeTime;
                    e.State = 0;
                    Main.I.Shake(2f);
                }
                break;
            case S.Lunge:
                v = lungeDir * Def.LungeSpeed * SpeedMult;
                if (timer <= 0)
                {
                    if (--lungesLeft > 0)
                    {
                        // Follow-up lunge: re-aim at the player with a short warning.
                        state = S.LungeWindup;
                        timer = Def.Phase2RelungeWindup;
                        lungeDir = dir == Vector2.Zero ? lungeDir : dir;
                        e.State = 1;
                    }
                    else Rest(e);
                }
                break;
            case S.BurstWindup:
                if (timer <= 0)
                {
                    int rings = Enraged ? Mathf.Max(1, Def.Phase2Rings) : 1;
                    ringStep = 1f / rings; // rotate each ring so the gaps don't line up
                    ringOffset = (float)Main.Rng.NextDouble();
                    Ring(e.Pos, ringOffset);
                    ringsQueued = rings - 1;
                    if (Enraged) SinceEnragedBurst = 0;
                    ringTimer = 0.35f;
                    Rest(e);
                }
                break;
            case S.SummonWindup:
                if (timer <= 0) { Summon(e.Pos); Rest(e); }
                break;
            case S.Rest:
                v = dir * Def.Speed * 0.3f;
                if (timer <= 0) { state = S.Pursue; timer = Def.PursueTime * RestMult; }
                break;
        }
        QueueRedraw();
        return v;
    }

    void NextAttack(Enemy e, Vector2 dir, float dist)
    {
        string attack = Def.Pattern[cycle++ % Def.Pattern.Length];
        if (attack == "lunge" && dist > Def.LungeMaxDistance) attack = "burst";
        float windMult = Enraged ? 0.8f : 1f;
        e.State = 1; // windup look: shake + red tint (EnemyManager)
        switch (attack)
        {
            case "lunge":
                state = S.LungeWindup;
                timer = Def.LungeWindup * windMult;
                lungeDir = dir == Vector2.Zero ? Vector2.Right : dir;
                lungesLeft = Enraged ? Mathf.Max(1, Def.Phase2Lunges) : 1;
                break;
            case "summon":
                state = S.SummonWindup;
                timer = Def.SummonWindup * windMult;
                break;
            default:
                state = S.BurstWindup;
                timer = Def.BurstWindup * windMult;
                break;
        }
    }

    void Rest(Enemy e)
    {
        e.State = 0;
        state = S.Rest;
        timer = Def.RestTime * RestMult;
    }

    void Ring(Vector2 pos, float offset)
    {
        int n = Def.BurstCount;
        for (int i = 0; i < n; i++)
        {
            float a = (i + offset) / n * Mathf.Tau;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Main.I.Projectiles.FireHostile("proj_antibody", pos + d * (Def.Radius - 2), d * Def.BurstSpeed, Def.BurstDamage * DmgMult, 9f);
        }
        Main.I.Fx.Ring(pos, Def.Radius + 6, new Color("#ff4a5a"));
    }

    void Summon(Vector2 pos)
    {
        var def = GameData.Enemies[Def.SummonEnemy];
        int count = Main.Rng.Next(Def.SummonCount[0], Def.SummonCount[1] + 1);
        for (int i = 0; i < count; i++)
        {
            float a = (i + (float)Main.Rng.NextDouble() * 0.5f) / count * Mathf.Tau;
            Main.I.Director.QueueSpawn(def, pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Def.Radius + 16));
        }
        if (Enraged && Def.Phase2SummonExtra != null)
        {
            var extra = GameData.Enemies[Def.Phase2SummonExtra];
            int n = Main.Rng.Next(Def.Phase2SummonExtraCount[0], Def.Phase2SummonExtraCount[1] + 1);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f + (float)Main.Rng.NextDouble() * 0.3f) / n * Mathf.Tau;
                Main.I.Director.QueueSpawn(extra, pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Def.Radius + 28));
            }
        }
        Main.I.Fx.Ring(pos, Def.Radius + 10, new Color("#bfe6ff"));
    }

    void Enrage()
    {
        Enraged = true;
        Body.Flash = 0.35f;
        Main.I.Shake(6f);
        Main.I.Fx.Ring(Body.Pos, Def.Radius + 14, new Color("#ff4a5a"));
        Main.I.Fx.Text(Body.Pos + new Vector2(0, -Def.Radius), "ENRAGED!", new Color("#ff4a5a"), 12);
        Main.I.Hud.Banner($"The {Def.Name} is enraged!", 1.6f);
    }

    public void OnDeath()
    {
        Dead = true;
        Vector2 pos = Body.Pos;
        Main.I.Shake(10f);
        for (int i = 0; i < 4; i++) Main.I.Fx.Ring(pos, Def.Radius + 6 + i * 10, new Color("#f2f4ff"));
        // Big burst of biomass, split into several drops.
        int drops = 15, left = Def.Biomass;
        for (int i = 0; i < drops && left > 0; i++)
        {
            int v = i == drops - 1 ? left : Mathf.Max(1, Def.Biomass / drops);
            left -= v;
            float a = (float)Main.Rng.NextDouble() * Mathf.Tau;
            Main.I.Pickups.Spawn(pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)Main.Rng.NextDouble() * Def.Radius, v);
        }
        // Without its leader the immune response collapses: adds and their shots dissolve.
        Main.I.Enemies.ClearAll();
        Main.I.Projectiles.ClearAll();
        Main.I.Hud.Banner($"{Def.Name} neutralized!", 1.6f, UiKit.GreenLight);
        GD.Print($"[boss] {Def.Name} defeated after {FightTime:0.0}s");
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (Dead) DeadTime += (float)delta;
    }

    public override void _Draw()
    {
        if (Dead || Body == null || state != S.LungeWindup) return;
        // Red lane where the pseudopod lunge will go.
        float blink = ((int)(timer * 10) % 2 == 0) ? 0.32f : 0.18f;
        float w = Def.Radius * 1.6f;
        DrawSetTransform(Body.Pos, lungeDir.Angle());
        var rect = new Rect2(0, -w / 2, LungeLength + Def.Radius, w);
        DrawRect(rect, new Color(1f, 0.29f, 0.35f, blink));
        DrawRect(rect, new Color(1f, 0.29f, 0.35f, 0.8f), false, 1f);
        DrawSetTransform(Vector2.Zero, 0);
    }
}
