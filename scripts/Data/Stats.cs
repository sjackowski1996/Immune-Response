using System;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Player stats. Every evolution and mutation is just a list of StatMods applied here.</summary>
public class Stats
{
    public static readonly (string Key, string Label, bool Percent)[] All =
    {
        ("max_hp", "Max HP", false),
        ("hp_regen", "HP Regen", false),
        ("armor", "Armor", false),
        ("dodge", "Dodge", true),
        ("damage", "Damage", true),
        ("attack_speed", "Attack Speed", true),
        ("speed", "Speed", true),
        ("range", "Range", false),
        ("pickup_range", "Pickup Range", false),
        ("lifesteal", "Life Steal", true),
    };

    public const float BaseMoveSpeed = 90f;

    readonly Dictionary<string, float> v = new();

    public Stats()
    {
        foreach (var s in All) v[s.Key] = 0;
        v["max_hp"] = 10;
        v["pickup_range"] = 40;
    }

    public float this[string key]
    {
        get => v.TryGetValue(key, out var x) ? x : 0;
        set => v[key] = value;
    }

    public void Apply(List<StatMod> mods)
    {
        foreach (var m in mods) this[m.Stat] += m.Amount;
    }

    public int MaxHp => Math.Max(1, (int)this["max_hp"]);
    public float DamageMult => Math.Max(0.1f, 1 + this["damage"] / 100f);
    public float AttackSpeedMult => Math.Max(0.2f, 1 + this["attack_speed"] / 100f);
    public float MoveSpeed => BaseMoveSpeed * Math.Max(0.2f, 1 + this["speed"] / 100f);
    public float DodgeChance => Math.Clamp(this["dodge"] / 100f, 0f, 0.6f);

    /// <summary>Multiplier on damage taken. Positive armor has diminishing returns.</summary>
    public float ArmorFactor
    {
        get
        {
            float a = this["armor"];
            return a >= 0 ? 15f / (15f + a) : (15f - a) / 15f;
        }
    }

    public static string Label(string key)
    {
        foreach (var s in All) if (s.Key == key) return s.Label;
        return key;
    }

    public static string Format(StatMod m)
    {
        bool pct = false;
        foreach (var s in All) if (s.Key == m.Stat) pct = s.Percent;
        string sign = m.Amount >= 0 ? "+" : "";
        return $"{sign}{m.Amount:0.#}{(pct ? "%" : "")} {Label(m.Stat)}";
    }

    public string FormatValue(string key)
    {
        bool pct = false;
        foreach (var s in All) if (s.Key == key) pct = s.Percent;
        return $"{this[key]:0.#}{(pct ? "%" : "")}";
    }
}
