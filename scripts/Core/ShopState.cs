using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmuneResponse;

public class Offer
{
    public WeaponDef Weapon;
    public int Tier = 1;
    public UpgradeDef Mutation;
    public int Price;
    public bool Locked;
    public string Name => Weapon != null ? $"{Weapon.Name} {Tiers.Roman(Tier)}" : Mutation.Name;
}

/// <summary>Mutation shop between waves: 4 offers, reroll, lock (locked offers carry to the next shop).</summary>
public class ShopState
{
    public const int OfferCount = 4;
    const double WeaponChance = 0.3;

    /// <summary>null entries are sold-out slots.</summary>
    public List<Offer> Offers = new();
    public int Rerolls;
    public int Wave;

    public int RerollCost => Wave + 1 + Rerolls;

    public void Open(int wave)
    {
        Wave = wave;
        Rerolls = 0;
        Offers = Offers.Where(o => o != null && o.Locked).ToList();
        Fill();
    }

    public void Reroll()
    {
        Rerolls++;
        Offers = Offers.Where(o => o != null && o.Locked).ToList();
        Fill();
    }

    void Fill()
    {
        while (Offers.Count < OfferCount) Offers.Add(RandomOffer());
    }

    Offer RandomOffer()
    {
        var rng = Main.Rng;
        if (rng.NextDouble() < WeaponChance)
        {
            var weapons = GameData.Weapons.Values.ToList();
            var w = weapons[rng.Next(weapons.Count)];
            // From the shop before wave 3 on, some weapons come at tier II.
            int tier = Wave >= 2 && rng.NextDouble() < TierTwoChance ? 2 : 1;
            return new Offer { Weapon = w, Tier = tier, Price = Scale(w.PriceAt(tier)) };
        }
        var m = GameData.Mutations[rng.Next(GameData.Mutations.Count)];
        return new Offer { Mutation = m, Price = Scale(m.Price) };
    }

    const double TierTwoChance = 0.2;

    public int Scale(int basePrice) => (int)Math.Round(basePrice * (1 + 0.15 * (Wave - 1)));

    /// <summary>Selling returns half of what the weapon would cost in this shop.</summary>
    public int SellPrice(WeaponSystem.Slot s) => Math.Max(1, Scale(s.Def.PriceAt(s.Tier)) / 2);
}
