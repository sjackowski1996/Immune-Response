using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmuneResponse;

public class Offer
{
    public WeaponDef Weapon;
    public UpgradeDef Mutation;
    public int Price;
    public bool Locked;
    public string Name => Weapon?.Name ?? Mutation.Name;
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
            return new Offer { Weapon = w, Price = Scale(w.Price) };
        }
        var m = GameData.Mutations[rng.Next(GameData.Mutations.Count)];
        return new Offer { Mutation = m, Price = Scale(m.Price) };
    }

    int Scale(int basePrice) => (int)Math.Round(basePrice * (1 + 0.15 * (Wave - 1)));
}
