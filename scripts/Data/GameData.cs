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
    public int Count = 1;
    public float Spread, Width = 4, Arc = 120, Turn, Tick = 0.5f, Duration, Area, ArmTime = 0.4f;
    public int MaxMines = 5;
    public float CountPerTier, PiercePerTier, AreaPerTier;

    // Values at a tier (1-4). Fractional per-tier bonuses round down.
    public float DamageAt(int tier) => Damage * Tiers.DamageMult(tier);
    public float CooldownAt(int tier) => Cooldown * Tiers.CooldownMult(tier);
    public int CountAt(int tier) => Count + (int)(CountPerTier * (tier - 1));
    public int PierceAt(int tier) => Pierce + (int)(PiercePerTier * (tier - 1));
    public float AreaAt(int tier) => Area + AreaPerTier * (tier - 1);
    public int PriceAt(int tier) => (int)System.Math.Round(Price * Tiers.PriceMult(tier));
}

/// <summary>Weapon tiers I-IV. Two of the same weapon and tier combine into the next tier.</summary>
public static class Tiers
{
    public const int Max = 4;
    static readonly float[] dmg = { 1f, 1.6f, 2.5f, 4f };
    static readonly float[] cd = { 1f, 0.92f, 0.85f, 0.78f };
    static readonly float[] price = { 1f, 1.9f, 3.4f, 6f };
    static readonly string[] roman = { "I", "II", "III", "IV" };
    static readonly Color[] colors = { new("#f2f4ff"), new("#6aa8ff"), new("#c07af0"), new("#ff4a5a") };

    static int I(int tier) => Mathf.Clamp(tier, 1, Max) - 1;
    public static float DamageMult(int tier) => dmg[I(tier)];
    public static float CooldownMult(int tier) => cd[I(tier)];
    public static float PriceMult(int tier) => price[I(tier)];
    public static string Roman(int tier) => roman[I(tier)];
    public static Color Color(int tier) => colors[I(tier)];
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

    /// <summary>Sprite by name from res://assets/(folder). Swap the PNG to change the art. World sprites use Art.Dress.</summary>
    public static Texture2D Tex(string name, string folder = "sprites")
    {
        string key = $"{folder}/{name}";
        if (!texCache.TryGetValue(key, out var t))
        {
            t = GD.Load<Texture2D>($"res://assets/{key}.png");
            texCache[key] = t;
        }
        return t;
    }
}
