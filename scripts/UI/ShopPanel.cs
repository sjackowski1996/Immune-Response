using Godot;
using System;

namespace ImmuneResponse;

/// <summary>Mutation phase: buy weapons and mutations with biomass, reroll, lock, then start the next wave.</summary>
public partial class ShopPanel : Control, IAutoPanel
{
    readonly Action next;
    Label biomassLabel, statsLabel;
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
        var side = new PanelContainer { CustomMinimumSize = new Vector2(132, 0) };
        cols.AddChild(side);
        var sideBox = new VBoxContainer();
        sideBox.AddThemeConstantOverride("separation", 4);
        side.AddChild(sideBox);
        sideBox.AddChild(UiKit.Label("Stats", 11, UiKit.GreenLight));
        statsLabel = UiKit.Label("", 8);
        sideBox.AddChild(statsLabel);
        sideBox.AddChild(UiKit.Label("Weapons", 11, UiKit.GreenLight));
        weaponList = new VBoxContainer();
        weaponList.AddThemeConstantOverride("separation", 0);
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
        var lines = new System.Collections.Generic.List<string>();
        foreach (var s in Stats.All) lines.Add($"{s.Label}: {st.FormatValue(s.Key)}");
        statsLabel.Text = string.Join("\n", lines);

        UiKit.ClearChildren(weaponList);
        weaponList.AddChild(UiKit.Label($"{m.Weapons.Slots.Count} / {WeaponSystem.MaxSlots} slots", 8, UiKit.Muted));
        foreach (var w in m.Weapons.Slots) weaponList.AddChild(UiKit.Label(w.Def.Name, 9));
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
        box.AddChild(UiKit.Label(isWeapon ? "Weapon" : "Mutation", 8, isWeapon ? UiKit.Purple : UiKit.Muted));

        if (isWeapon)
        {
            var w = o.Weapon;
            box.AddChild(UiKit.Label($"{w.Damage:0} dmg  /  {w.Cooldown:0.##}s", 8, UiKit.Green));
            var d = UiKit.Label(w.Desc, 8, UiKit.Muted);
            d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            box.AddChild(d);
        }
        else box.AddChild(UiKit.Effects(o.Mutation.Effects, 8));

        box.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });

        bool full = isWeapon && m.Weapons.Full;
        var buy = UiKit.Button(full ? "Slots full" : $"Buy  {o.Price}", () => Buy(index));
        buy.Disabled = full || m.Biomass < o.Price;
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
            if (m.Weapons.Full) return;
            m.Weapons.Add(o.Weapon);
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
        var offers = m.Shop.Offers;
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            if (o == null || m.Biomass < o.Price || (o.Weapon != null && m.Weapons.Full)) continue;
            Buy(i);
            return;
        }
        next?.Invoke();
    }
}
