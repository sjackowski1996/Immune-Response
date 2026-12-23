using Godot;
using System;

namespace ImmuneResponse;

public enum Phase { Wave, Evolve, Shop, GameOver, Victory }

/// <summary>Owns one run: builds the world, ticks every system in order, and moves between phases.</summary>
public partial class Main : Node2D
{
    public static Main I { get; private set; }
    public static readonly Random Rng = new();

    public Rect2 ArenaRect = new(0, 0, 960, 640);

    public Player Player;
    public EnemyManager Enemies;
    public ProjectileManager Projectiles;
    public PickupManager Pickups;
    public HazardManager Hazards;
    public WeaponSystem Weapons;
    public WaveDirector Director;
    public Fx Fx;
    public Hud Hud;
    public Camera2D Cam;
    public AutoTest Auto;

    public Phase Phase;
    public int WaveIndex;
    public int Biomass, Level = 1, Xp, PendingLevels, Kills;
    public int XpToNext => (Level + 3) * (Level + 3);
    public int WaveCount => GameData.Waves.Count;
    public readonly ShopState Shop = new();
    public IAutoPanel Panel;

    float shake;

    public override void _Ready()
    {
        I = this;
        GameInput.Setup();
        GameData.Load();

        var arena = new Arena();
        AddChild(arena);
        arena.Build(ArenaRect);

        if (Art.Cartoon) Add(new Shadows());
        Pickups = Add(new PickupManager());
        Hazards = Add(new HazardManager());
        Enemies = Add(new EnemyManager());
        Director = Add(new WaveDirector());
        Player = Add(new Player());
        Player.Position = ArenaRect.GetCenter();
        Player.Died += OnPlayerDied;
        Weapons = Add(new WeaponSystem());
        if (Art.Cartoon) Add(new GermRig.Hands());
        Projectiles = Add(new ProjectileManager());
        Fx = Add(new Fx());

        Cam = new Camera2D
        {
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 8f,
            LimitLeft = (int)ArenaRect.Position.X - Arena.WallView,
            LimitTop = (int)ArenaRect.Position.Y - Arena.WallView - Arena.TopMargin, // keeps the HUD off the play area
            LimitRight = (int)ArenaRect.End.X + Arena.WallView,
            LimitBottom = (int)ArenaRect.End.Y + Arena.WallView,
            Position = Player.Position,
            Zoom = Vector2.One * (Art.Cartoon ? 1.3f : 1f), // closer, so the faces read
        };
        AddChild(Cam);
        Cam.MakeCurrent();

        Hud = new Hud();
        AddChild(Hud);

        Weapons.Add(GameData.Weapons["toxin_spitter"]);

        Auto = AutoTest.FromArgs();
        if (Auto != null) AddChild(Auto);
        Settings.Start(Auto == null); // already done by the title screen, unless this scene was run on its own
        AddChild(new WindowKeys());
        if (Auto != null) foreach (var id in Auto.StartWorn) Player.Wear(id);
        if (Auto?.StartWeapons != null)
        {
            foreach (var s in Weapons.Slots.ToArray()) Weapons.Remove(s);
            foreach (var spec in Auto.StartWeapons)
            {
                var parts = spec.Split(':');
                int tier = parts.Length > 1 ? int.Parse(parts[1]) : 1;
                Weapons.Add(GameData.Weapons[parts[0]], tier);
            }
        }

        StartWave(Auto == null ? 0 : Mathf.Clamp(Auto.StartWave, 0, WaveCount - 1));
    }

    T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (Phase == Phase.Wave)
        {
            Player.Tick(dt);
            Director.Tick(dt);
            Enemies.Tick(dt);
            Weapons.Tick(dt);
            Projectiles.Tick(dt);
            Hazards.Tick(dt);
            Pickups.Tick(dt);
            if (Phase == Phase.Wave && Director.Done) EndWave();
        }
        Fx.Tick(dt);

        Cam.Position = Player.Position;
        shake = Mathf.MoveToward(shake, 0, 20f * dt);
        Cam.Offset = shake > 0
            ? new Vector2((float)Rng.NextDouble() - 0.5f, (float)Rng.NextDouble() - 0.5f) * 2f * shake
            : Vector2.Zero;

        Hud.Refresh();
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if (!ev.IsActionPressed("pause")) return;
        GetViewport().SetInputAsHandled();
        Pause();
    }

    public override void _Notification(int what)
    {
        // Alt-tabbing away mid-wave pauses, so nobody comes back to a dead germ.
        // Deferred: the scene tree refuses new children while it is sending a notification.
        if (what == NotificationApplicationFocusOut && Phase == Phase.Wave && Auto == null)
            Callable.From(Pause).CallDeferred();
    }

    void Pause()
    {
        if (!IsInsideTree() || GetTree().Paused || Phase is Phase.GameOver or Phase.Victory) return;
        AddChild(new PauseMenu());
    }

    public void Shake(float amount)
    {
        if (Settings.ScreenShake) shake = Mathf.Max(shake, amount);
    }

    // ---- Combat hooks ----

    public void DealDamage(Enemy e, float dmg, Vector2 dir, float knock)
    {
        if (!e.Alive) return;
        if (Settings.DamageNumbers) Fx.Text(e.Pos, Mathf.RoundToInt(dmg).ToString(), Colors.White);
        Enemies.Damage(e, dmg, dir, knock);
        if (Rng.NextDouble() * 100 < Player.Stats["lifesteal"]) Player.Heal(1);
    }

    public void OnEnemyKilled(Enemy e)
    {
        Kills++;
        Fx.Ring(e.Pos, e.Def.Radius + 3, new Color("#f2f4ff"));
        Pickups.Spawn(e.Pos, e.Def.Biomass);
    }

    public void GainBiomass(int amount)
    {
        Biomass += amount;
        Xp += amount;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            PendingLevels++;
            Player.Stats["max_hp"] += 1;
            Player.Hp += 1;
            if (Phase == Phase.Wave) Fx.Text(Player.Position + new Vector2(0, -10), "EVOLVE!", new Color("#c6ff8a"), 10);
        }
    }

    // ---- Phases ----

    void StartWave(int index)
    {
        WaveIndex = index;
        Phase = Phase.Wave;
        Panel = null;
        Hud.ClearPanel();
        Player.FullHeal();
        Director.Begin(GameData.Waves[index]);
    }

    void EndWave()
    {
        Director.Stop();
        Enemies.ClearAll();
        Projectiles.ClearAll();
        Hazards.ClearAll();
        GainBiomass(Pickups.CollectAll());

        if (WaveIndex >= WaveCount - 1) { ShowEnd(true); return; }
        if (PendingLevels > 0) OpenEvolve();
        else OpenShop();
    }

    void OpenEvolve()
    {
        Phase = Phase.Evolve;
        var panel = new EvolutionPanel(PendingLevels, () =>
        {
            PendingLevels = 0;
            OpenShop();
        });
        Panel = panel;
        Hud.ShowPanel(panel);
    }

    void OpenShop()
    {
        Phase = Phase.Shop;
        Shop.Open(WaveIndex + 1);
        var panel = new ShopPanel(() => StartWave(WaveIndex + 1));
        Panel = panel;
        Hud.ShowPanel(panel);
    }

    void OnPlayerDied()
    {
        if (Phase != Phase.Wave) return;
        Director.Stop();
        Fx.Ring(Player.Position, 20, new Color("#6fd64a"));
        ShowEnd(false);
    }

    void ShowEnd(bool won)
    {
        Phase = won ? Phase.Victory : Phase.GameOver;
        var panel = new EndPanel(won);
        Panel = panel;
        Hud.ShowPanel(panel);
    }

    /// <summary>Applies a list of stat changes; extra max HP also heals by the same amount.</summary>
    public void ApplyUpgrade(UpgradeDef u)
    {
        Player.Stats.Apply(u.Effects);
        foreach (var m in u.Effects)
            if (m.Stat == "max_hp" && m.Amount > 0) Player.Hp += m.Amount;
        Player.Hp = Mathf.Min(Player.Hp, Player.Stats.MaxHp);
    }
}
