using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// Development autopilot. Run the game with user args after "--":
///   --autotest            plays itself (dodges, grabs biomass, picks evolutions, shops)
///   --god                 player takes no damage
///   --shots=C:/path       saves screenshots at key moments, then quits at the end screen
///   --timescale=2         speeds the game up
/// </summary>
public partial class AutoTest : Node
{
    public Vector2 Move;
    public bool God;

    string shotsDir;
    float t, panelT, endT, enragedT, lungeT, relungeT;
    /// <summary>--wave=N starts the run at wave N (1-based), to test later waves and bosses quickly.</summary>
    public int StartWave;
    /// <summary>--weapons=spore_cloud,enzyme_beam:2 replaces the starting weapon (":N" sets the tier).</summary>
    public string[] StartWeapons;
    /// <summary>--worn=capsule,endospore starts with those mutations worn (looks only, no stats).</summary>
    public string[] StartWorn = System.Array.Empty<string>();
    /// <summary>--burst=0.15 takes 12 screenshots that far apart (game seconds) in the first wave played, then quits.</summary>
    float burstEvery, burstT;
    /// <summary>--stand keeps the germ still so enemies walk into weapon range (use with --god).</summary>
    bool stand;
    int burstN;
    readonly HashSet<string> taken = new();
    readonly List<Vector2> shots = new();

    public static AutoTest FromArgs()
    {
        var args = OS.GetCmdlineUserArgs();
        if (System.Array.IndexOf(args, "--autotest") < 0) return null;
        var a = new AutoTest();
        foreach (var arg in args)
        {
            if (arg == "--god") a.God = true;
            else if (arg.StartsWith("--wave=")) a.StartWave = int.Parse(arg.Substring(7)) - 1;
            else if (arg.StartsWith("--weapons=")) a.StartWeapons = arg.Substring(10).Split(',');
            else if (arg.StartsWith("--worn=")) a.StartWorn = arg.Substring(7).Split(',');
            else if (arg == "--stand") a.stand = true;
            else if (arg.StartsWith("--burst=")) a.burstEvery = float.Parse(arg.Substring(8), System.Globalization.CultureInfo.InvariantCulture);
            else if (arg.StartsWith("--shots=")) a.shotsDir = arg.Substring(8);
            else if (arg.StartsWith("--timescale=")) Engine.TimeScale = double.Parse(arg.Substring(12), System.Globalization.CultureInfo.InvariantCulture);
        }
        return a;
    }

    public override void _Process(double delta)
    {
        var m = Main.I;
        float dt = (float)delta;
        t += dt;

        if (m.Phase == Phase.Wave)
        {
            panelT = 0;
            Steer(m);
            int w = m.WaveIndex + 1;
            if (m.Director.Elapsed > 8f && (w == 1 || w == 3 || w == 5)) Shot($"wave{w}");
            if (burstEvery > 0 && burstN < 12 && m.Director.Elapsed > 12f && (burstT += dt) >= burstEvery)
            {
                burstT = 0;
                Shot($"burst_w{w}_{burstN++:00}");
                if (burstN >= 12) GetTree().Quit(); // burst mode is a quick visual check
            }
            var boss = m.Director.Boss;
            if (m.Director.IsBossWave && m.Director.Elapsed > 1f) Shot("boss_intro");
            if (boss != null)
            {
                // The viewport image is from the previous frame, so wait a moment before each shot.
                lungeT = boss.Telegraphing ? lungeT + dt : 0;
                if (lungeT > 0.3f) Shot("boss_lunge");
                if (boss.Enraged) { enragedT += dt; if (enragedT > 1.5f) Shot("boss_enraged"); }
                relungeT = boss.Relunging ? relungeT + dt : 0;
                if (relungeT > 0.2f) Shot("boss_relunge");
                if (boss.SinceEnragedBurst > 1.0f && boss.SinceEnragedBurst < 1.3f) Shot("boss_rings");
                if (boss.Dead && boss.DeadTime > 0.4f) Shot("boss_dead");
            }
            return;
        }

        Move = Vector2.Zero;
        panelT += dt;
        if (m.Phase == Phase.Victory || m.Phase == Phase.GameOver)
        {
            endT += dt;
            if (endT > 0.5f) Shot(m.Phase == Phase.Victory ? "victory" : "gameover");
            if (endT > 1.2f) GetTree().Quit();
            return;
        }

        string name = $"{(m.Phase == Phase.Shop ? "shop" : "evolve")}_w{m.WaveIndex + 1}";
        if (panelT > 0.4f) Shot(name);
        if (panelT > 0.8f)
        {
            panelT = 0.5f;
            m.Panel?.AutoAct();
        }
    }

    void Steer(Main m)
    {
        if (stand) { Move = Vector2.Zero; return; }
        Vector2 pp = m.Player.Position;
        Vector2 v = Vector2.Zero;
        foreach (var e in m.Enemies.Active)
        {
            Vector2 d = pp - e.Pos;
            float l = d.Length();
            float reach = e.Brain != null ? 170f : 110f;
            float weight = e.Brain != null ? 600f : 90f;
            if (l < reach && l > 0.1f) v += d / (l * l) * weight;
        }
        m.Projectiles.HostilePositions(shots);
        foreach (var s in shots)
        {
            Vector2 d = pp - s;
            float l = d.Length();
            if (l < 40f && l > 0.1f) v += d / (l * l) * 40f;
        }
        float best = 220f * 220f;
        Vector2? target = null;
        foreach (var p in m.Pickups.Active)
        {
            float d = pp.DistanceSquaredTo(p.Pos);
            if (d < best) { best = d; target = p.Pos; }
        }
        if (target.HasValue) v += (target.Value - pp).Normalized() * 0.5f;
        v += (m.ArenaRect.GetCenter() - pp) / 500f;
        v += new Vector2(Mathf.Cos(t * 0.7f), Mathf.Sin(t * 0.9f)) * 0.25f;
        Move = v.Length() > 1f ? v.Normalized() : v;
    }

    void Shot(string name)
    {
        if (shotsDir == null || !taken.Add(name)) return;
        var img = GetViewport().GetTexture().GetImage();
        string path = $"{shotsDir}/{name}.png";
        img.SavePng(path);
        GD.Print($"[autotest] saved {path}");
    }
}
