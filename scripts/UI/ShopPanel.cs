using Godot;
using System;

namespace ImmuneResponse;

/// <summary>Mutation phase: buy weapons and mutations with biomass, reroll, lock, then start the next wave.</summary>
public partial class ShopPanel : Control, IAutoPanel
{
    readonly Action next;
    Label biomassLabel;
    GridContainer statsGrid;
    HBoxContainer offerRow;
    VBoxContainer weaponList;
    Button rerollBtn, nextBtn;

    public ShopPanel(Action onNext) { next = onNext; }
    public ShopPanel() { }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var bg = new ColorRect { Color = new Color(0.07f, 0.02f, 0.08f, 0.94f), MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var edge in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride($"margin_{edge}", 12);
        AddChild(margin);

        var cols = new HBoxContainer();
        cols.AddThemeConstantOverride("separation", 10);
        margin.AddChild(cols);

        // Left: header, offers, buttons
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 8);
        cols.AddChild(left);

        var header = new HBoxContainer();
        var title = UiKit.Label("Mutation Phase", 16, UiKit.GreenLight);
        title.AddThemeConstantOverride("outline_size", 3);
        header.AddChild(title);
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        header.AddChild(new TextureRect
        {
            Texture = GameData.Tex("biomass"),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(10, 10),
        });
        biomassLabel = UiKit.Label("", 14, UiKit.Biomass);
        header.AddChild(biomassLabel);
        left.AddChild(header);
        left.AddChild(UiKit.Label($"Wave {Main.I.WaveIndex + 1} survived. Spend biomass to mutate.", 9, UiKit.Muted));

        offerRow = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        offerRow.AddThemeConstantOverride("separation", 6);
        left.AddChild(offerRow);

        var buttons = new HBoxContainer();
        rerollBtn = UiKit.Button("", Reroll);
        nextBtn = UiKit.Button("Next wave  >", () => next?.Invoke(), 12);
        nextBtn.CustomMinimumSize = new Vector2(110, 24);
        buttons.AddChild(rerollBtn);
        buttons.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        buttons.AddChild(nextBtn);
        left.AddChild(buttons);

        // Right: stats and weapons
        var side = new PanelContainer { CustomMinimumSize = new Vector2(176, 0) };
        cols.AddChild(side);
        var sideBox = new VBoxContainer();
        sideBox.AddThemeConstantOverride("separation", 4);
        side.AddChild(sideBox);
        sideBox.AddChild(UiKit.Label("Stats", 11, UiKit.GreenLight));
        statsGrid = new GridContainer { Columns = 2 };
        statsGrid.AddThemeConstantOverride("h_separation", 6);
        statsGrid.AddThemeConstantOverride("v_separation", 0);
        sideBox.AddChild(statsGrid);
        sideBox.AddChild(UiKit.Label("Weapons", 11, UiKit.GreenLight));
        weaponList = new VBoxContainer();
        weaponList.AddThemeConstantOverride("separation", 2);
        sideBox.AddChild(weaponList);

        Refresh();
        nextBtn.CallDeferred(Control.MethodName.GrabFocus);
    }

    void Refresh()
    {
        var m = Main.I;
        var shop = m.Shop;
        biomassLabel.Text = m.Biomass.ToString();
        rerollBtn.Text = $"Reroll  ({shop.RerollCost})";
        rerollBtn.Disabled = m.Biomass < shop.RerollCost;

        UiKit.ClearChildren(offerRow);
        for (int i = 0; i < shop.Offers.Count; i++) offerRow.AddChild(Card(shop.Offers[i], i));

        var st = m.Player.Stats;
        UiKit.ClearChildren(statsGrid);
        foreach (var s in Stats.All)
        {
            float v = st[s.Key];
            var c = s.Key is "max_hp" or "pickup_range" ? UiKit.Ink : v > 0 ? UiKit.Green : v < 0 ? UiKit.Red : UiKit.Muted;
            statsGrid.AddChild(UiKit.Label($"{s.Label}: {st.FormatValue(s.Key)}", 7, c));
        }

        UiKit.ClearChildren(weaponList);
        weaponList.AddChild(UiKit.Label($"{m.Weapons.Slots.Count} / {WeaponSystem.MaxSlots} slots", 8, UiKit.Muted));
        foreach (var w in m.Weapons.Slots) weaponList.AddChild(WeaponRow(w));
    }

    /// <summary>Icon, name with tier colour, and Combine / Sell buttons.</summary>
    Control WeaponRow(WeaponSystem.Slot w)
    {
        var m = Main.I;
        var row = new VBoxContainer();
        row.AddThemeConstantOverride("separation", 1);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 4);
        top.AddChild(new TextureRect
        {
            Texture = GameData.Tex(w.Def.Sprite),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(14, 10),
        });
        var name = UiKit.Label($"{w.Def.Name} {Tiers.Roman(w.Tier)}", 8, Tiers.Color(w.Tier));
        name.ClipText = true;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(name);
        row.AddChild(top);

        var btns = new HBoxContainer();
        btns.AddThemeConstantOverride("separation", 3);
        btns.AddChild(new Control { CustomMinimumSize = new Vector2(14, 0) });
        var partner = m.Weapons.FindPartner(w);
        if (partner != null)
        {
            var combine = SmallButton($"Combine > {Tiers.Roman(w.Tier + 1)}", () =>
            {
                m.Weapons.Combine(w);
                Refresh();
                nextBtn.GrabFocus();
            });
            combine.AddThemeColorOverride("font_color", Tiers.Color(w.Tier + 1));
            btns.AddChild(combine);
        }
        int sell = m.Shop.SellPrice(w);
        var sellBtn = SmallButton($"Sell {sell}", () =>
        {
            m.Weapons.Remove(w);
            m.Biomass += sell;
            Refresh();
            nextBtn.GrabFocus();
        });
        sellBtn.Disabled = m.Weapons.Slots.Count <= 1; // always keep one weapon
        btns.AddChild(sellBtn);
        row.AddChild(btns);
        return row;
    }

    static Button SmallButton(string text, Action onPress)
    {
        var b = UiKit.Button(text, onPress, 7);
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            if (UiKit.Theme.GetStylebox(state, "Button") is StyleBoxFlat sb)
            {
                var copy = (StyleBoxFlat)sb.Duplicate();
                copy.ContentMarginTop = copy.ContentMarginBottom = 1;
                copy.ContentMarginLeft = copy.ContentMarginRight = 3;
                b.AddThemeStyleboxOverride(state, copy);
            }
        }
        return b;
    }

    Control Card(Offer o, int index)
    {
        var card = new PanelContainer { CustomMinimumSize = new Vector2(104, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        card.AddChild(box);

        if (o == null)
        {
            box.AddChild(UiKit.Label("Absorbed", 10, UiKit.Muted, HorizontalAlignment.Center));
            return card;
        }

        var m = Main.I;
        bool isWeapon = o.Weapon != null;
        if (isWeapon)
        {
            var icon = new TextureRect
            {
                Texture = GameData.Tex(o.Weapon.Sprite),
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = new Vector2(0, 14),
            };
            box.AddChild(icon);
        }
        var name = UiKit.Label(o.Name, 10, UiKit.Ink);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(name);
        box.AddChild(isWeapon
            ? UiKit.Label($"Weapon  -  Tier {Tiers.Roman(o.Tier)}", 8, Tiers.Color(o.Tier))
            : UiKit.Label("Mutation", 8, UiKit.Muted));

        if (isWeapon)
        {
            var w = o.Weapon;
            int count = w.CountAt(o.Tier);
            string dmgText = count > 1 ? $"{w.DamageAt(o.Tier):0} x{count}" : $"{w.DamageAt(o.Tier):0}";
            if (w.Kind == "lob") dmgText += " / tick";
            box.AddChild(UiKit.Label($"{dmgText} dmg  /  {w.CooldownAt(o.Tier):0.##}s", 8, UiKit.Green));
            var d = UiKit.Label(w.Desc, 8, UiKit.Muted);
            d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            box.AddChild(d);
        }
        else box.AddChild(UiKit.Effects(o.Mutation.Effects, 8));

        box.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });

        bool full = isWeapon && m.Weapons.Full;
        bool merge = full && m.Weapons.FindPartner(o.Weapon, o.Tier) != null;
        string label = !full ? $"Buy  {o.Price}" : merge ? $"Buy + merge  {o.Price}" : "Slots full";
        var buy = UiKit.Button(label, () => Buy(index), merge ? 8 : 10);
        buy.Disabled = (full && !merge) || m.Biomass < o.Price;
        if (!buy.Disabled) buy.AddThemeColorOverride("font_color", UiKit.Biomass);
        box.AddChild(buy);

        var lockBtn = UiKit.Button(o.Locked ? "Locked" : "Lock", () => { o.Locked = !o.Locked; Refresh(); }, 8);
        if (o.Locked) lockBtn.AddThemeColorOverride("font_color", UiKit.Purple);
        box.AddChild(lockBtn);
        return card;
    }

    void Buy(int index)
    {
        var m = Main.I;
        var o = m.Shop.Offers[index];
        if (o == null || m.Biomass < o.Price) return;
        if (o.Weapon != null)
        {
            if (m.Weapons.Full)
            {
                // Full: a copy of an owned weapon merges straight into it.
                var partner = m.Weapons.FindPartner(o.Weapon, o.Tier);
                if (partner == null) return;
                m.Weapons.Promote(partner);
            }
            else m.Weapons.Add(o.Weapon, o.Tier);
        }
        else m.ApplyUpgrade(o.Mutation);
        m.Biomass -= o.Price;
        m.Shop.Offers[index] = null;
        Refresh();
        nextBtn.GrabFocus();
    }

    void Reroll()
    {
        var m = Main.I;
        int cost = m.Shop.RerollCost;
        if (m.Biomass < cost) return;
        m.Biomass -= cost;
        m.Shop.Reroll();
        Refresh();
        rerollBtn.GrabFocus();
    }

    public void AutoAct()
    {
        var m = Main.I;
        // Dev autopilot: combine first, then prefer weapons, then anything affordable.
        foreach (var s in m.Weapons.Slots)
        {
            if (m.Weapons.FindPartner(s) == null) continue;
            m.Weapons.Combine(s);
            GD.Print($"[autotest] combined {s.Def.Name} -> {Tiers.Roman(s.Tier)}");
            Refresh();
            return;
        }
        var offers = m.Shop.Offers;
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            if (o == null || m.Biomass < o.Price) continue;
            if (pass == 0 && o.Weapon == null) continue;
            if (o.Weapon != null && m.Weapons.Full && m.Weapons.FindPartner(o.Weapon, o.Tier) == null) continue;
            if (o.Weapon != null) GD.Print($"[autotest] bought {o.Name}");
            Buy(i);
            return;
        }
        next?.Invoke();
    }
}
