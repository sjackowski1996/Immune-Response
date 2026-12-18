using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ImmuneResponse;

public class StatMod
{
    public string Stat;
    public float Amount;
}

public class WeaponDef
{
    public string Id, Name, Kind, Sprite, Projectile, Desc;
    public float Damage, Cooldown, Range, ProjectileSpeed, Knockback;
    public int Pierce, Price;
}

public class EnemyDef
{
    public string Id, Name, Sprite, Behavior = "chase";
    public float Hp, Speed, Damage, Radius = 6, KnockbackResist;
    public int Biomass = 1;
    // "charge" behavior
    public float ChargeSpeed, ChargeRange, Windup, ChargeTime, ChargeCooldown;
}

/// <summary>A boss is an enemy with an attack pattern. Tuning lives in data/bosses.json.</summary>
public class BossDef : EnemyDef
{
    public string[] Pattern = { "lunge", "burst", "lunge", "summon" };
    public float PursueTime = 2.4f, RestTime = 0.7f;
    public float LungeWindup, LungeSpeed, LungeTime, LungeMaxDistance = 260;
    public float BurstWindup, BurstSpeed, BurstDamage;
    public int BurstCount = 16;
    public float SummonWindup;
    public string SummonEnemy = "antibody";
    public int[] SummonCount = { 4, 6 };
    public float Phase2At = 0.5f, Phase2SpeedMult = 1.35f, Phase2RestMult = 0.6f;
    public int Phase2Lunges = 1, Phase2Rings = 2;
    public float Phase2RelungeWindup = 0.35f;
    public string Phase2SummonExtra;
    public int[] Phase2SummonExtraCount = { 0, 0 };
}

public class WaveDef
{
    /// <summary>Boss id. A boss wave has no timer: it ends when the boss dies.</summary>
    public string Boss;
    public float Duration, SpawnInterval, HpMult = 1, DmgMult = 1;
    public int[] GroupSize = { 1, 1 };
    public int MaxAlive = 150;
    public Dictionary<string, float> Enemies;
}

/// <summary>Evolutions (level-up picks) and shop mutations share this shape.</summary>
public class UpgradeDef
{
    public string Id, Name, Desc;
    public int Price;
    public List<StatMod> Effects = new();
}

/// <summary>Loads all game content from res://data/*.json. Add content there, not in code.</summary>
public static class GameData
{
    public static Dictionary<string, WeaponDef> Weapons;
    public static Dictionary<string, EnemyDef> Enemies;
    public static Dictionary<string, BossDef> Bosses;
    public static List<WaveDef> Waves;
    public static List<UpgradeDef> Evolutions;
    public static List<UpgradeDef> Mutations;

    static readonly Dictionary<string, Texture2D> texCache = new();

    static readonly JsonSerializerOptions Opts = new()
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static void Load()
    {
        if (Weapons != null) return;
        Weapons = Read<List<WeaponDef>>("weapons").ToDictionary(w => w.Id);
        Enemies = Read<List<EnemyDef>>("enemies").ToDictionary(e => e.Id);
        Bosses = Read<List<BossDef>>("bosses").ToDictionary(b => b.Id);
        Waves = Read<List<WaveDef>>("waves");
        Evolutions = Read<List<UpgradeDef>>("evolutions");
        Mutations = Read<List<UpgradeDef>>("mutations");
    }

    static T Read<T>(string name)
    {
        string json = FileAccess.GetFileAsString($"res://data/{name}.json");
        if (string.IsNullOrEmpty(json)) GD.PushError($"Missing data file: {name}.json");
        return JsonSerializer.Deserialize<T>(json, Opts);
    }

    /// <summary>Pixel sprite by name from res://assets/sprites. Swap the PNG to change the art.</summary>
    public static Texture2D Tex(string name)
    {
        if (!texCache.TryGetValue(name, out var t))
        {
            t = GD.Load<Texture2D>($"res://assets/sprites/{name}.png");
            texCache[name] = t;
        }
        return t;
    }
}
