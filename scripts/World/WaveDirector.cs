using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Spawns enemy groups for the current wave. Each spawn is telegraphed by a red marker first.</summary>
public partial class WaveDirector : Node2D
{
    class Marker
    {
        public Vector2 Pos;
        public EnemyDef Def;
        public float T;
        public Sprite2D Spr;
    }

    const float MarkerTime = 0.9f;
    const float SafeDistance = 150f;

    public WaveDef Wave;
    public float Elapsed;
    public bool Running;
    public float TimeLeft => Wave == null ? 0 : Mathf.Max(0, Wave.Duration - Elapsed);
    public bool Done => Running && Elapsed >= Wave.Duration;

    float spawnTimer;
    readonly List<Marker> markers = new();
    readonly Stack<Sprite2D> pool = new();

    public void Begin(WaveDef wave)
    {
        Wave = wave;
        Elapsed = 0;
        spawnTimer = 0.4f;
        Running = true;
    }

    public void Stop()
    {
        Running = false;
        foreach (var m in markers) Release(m.Spr);
        markers.Clear();
    }

    public void Tick(float dt)
    {
        if (!Running) return;
        Elapsed += dt;
        spawnTimer -= dt;
        if (spawnTimer <= 0 && Elapsed < Wave.Duration - 1.5f)
        {
            spawnTimer = Wave.SpawnInterval;
            SpawnGroup();
        }

        for (int i = markers.Count - 1; i >= 0; i--)
        {
            var m = markers[i];
            m.T -= dt;
            m.Spr.Modulate = new Color(1, 1, 1, ((int)(m.T * 12) % 2 == 0) ? 1f : 0.35f);
            if (m.T > 0) continue;
            Main.I.Enemies.Spawn(m.Def, m.Pos, Wave.HpMult, Wave.DmgMult);
            Release(m.Spr);
            markers.RemoveAt(i);
        }
    }

    void SpawnGroup()
    {
        var main = Main.I;
        if (main.Enemies.Active.Count + markers.Count >= Wave.MaxAlive) return;

        var def = GameData.Enemies[PickWeighted()];
        int count = Main.Rng.Next(Wave.GroupSize[0], Wave.GroupSize[1] + 1);
        var area = main.ArenaRect.Grow(-24);
        Vector2 center = RandomPoint(area);
        for (int tries = 0; tries < 12 && center.DistanceTo(main.Player.Position) < SafeDistance; tries++)
            center = RandomPoint(area);

        for (int i = 0; i < count; i++)
        {
            float a = (float)Main.Rng.NextDouble() * Mathf.Tau;
            float r = (float)Main.Rng.NextDouble() * 26f;
            Vector2 pos = (center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r).Clamp(area.Position, area.End);
            Sprite2D s = pool.Count > 0 ? pool.Pop() : NewSprite();
            s.Visible = true;
            s.Position = pos;
            markers.Add(new Marker { Pos = pos, Def = def, T = MarkerTime, Spr = s });
        }
    }

    string PickWeighted()
    {
        float total = 0;
        foreach (var w in Wave.Enemies.Values) total += w;
        float roll = (float)Main.Rng.NextDouble() * total;
        foreach (var kv in Wave.Enemies)
        {
            roll -= kv.Value;
            if (roll <= 0) return kv.Key;
        }
        foreach (var k in Wave.Enemies.Keys) return k;
        return "antibody";
    }

    static Vector2 RandomPoint(Rect2 r) => new(
        r.Position.X + (float)Main.Rng.NextDouble() * r.Size.X,
        r.Position.Y + (float)Main.Rng.NextDouble() * r.Size.Y);

    Sprite2D NewSprite()
    {
        var s = new Sprite2D { Texture = GameData.Tex("spawn_marker") };
        AddChild(s);
        return s;
    }

    void Release(Sprite2D s)
    {
        s.Visible = false;
        pool.Push(s);
    }
}
