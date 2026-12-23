using Godot;

namespace ImmuneResponse;

/// <summary>Top-left HP / XP / biomass, top-center wave and timer, plus a layer for modal panels.</summary>
public partial class Hud : CanvasLayer
{
    Control root, overlay;
    VBoxContainer left, top, bossBox;
    ProgressBar hpBar, xpBar, bossBar;
    Label hpText, levelText, biomassText, waveText, timerText, bossName, banner;
    float bannerT;

    public override void _Ready()
    {
        Layer = 10;
        root = new Control { Theme = UiKit.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        left = new VBoxContainer { Position = new Vector2(8, 8) };
        left.AddThemeConstantOverride("separation", 3);
        root.AddChild(left);

        hpBar = Bar(new Vector2(124, 15), UiKit.Red);
        hpText = UiKit.Label("", 8, null, HorizontalAlignment.Center);
        hpText.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        hpText.VerticalAlignment = VerticalAlignment.Center;
        hpBar.AddChild(hpText);
        left.AddChild(hpBar);

        var xpRow = new HBoxContainer();
        xpRow.AddThemeConstantOverride("separation", 4);
        xpBar = Bar(new Vector2(92, 9), UiKit.Green);
        xpBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        levelText = UiKit.Label("", 8, UiKit.GreenLight);
        levelText.AddThemeConstantOverride("outline_size", 4);
        hpText.AddThemeConstantOverride("outline_size", 3);
        xpRow.AddChild(xpBar);
        xpRow.AddChild(levelText);
        left.AddChild(xpRow);

        var bioRow = new HBoxContainer();
        bioRow.AddThemeConstantOverride("separation", 4);
        bioRow.AddChild(UiKit.Icon("biomass", 13, 13));
        biomassText = UiKit.Label("0", 11, UiKit.Biomass);
        biomassText.AddThemeConstantOverride("outline_size", 4);
        bioRow.AddChild(biomassText);
        left.AddChild(bioRow);

        top = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        top.OffsetTop = 4;
        top.AddThemeConstantOverride("separation", -2);
        waveText = UiKit.Label("", 10, UiKit.Ink, HorizontalAlignment.Center);
        waveText.AddThemeConstantOverride("outline_size", 4);
        timerText = UiKit.Label("", 22, UiKit.Ink, HorizontalAlignment.Center);
        timerText.AddThemeConstantOverride("outline_size", 4);
        top.AddChild(waveText);
        top.AddChild(timerText);

        // Boss health: name over a wide bar, shown in place of the timer.
        bossBox = new VBoxContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        bossBox.AddThemeConstantOverride("separation", 1);
        bossName = UiKit.Label("", 10, UiKit.Ink, HorizontalAlignment.Center);
        bossName.AddThemeConstantOverride("outline_size", 4);
        bossBar = Bar(new Vector2(240, 11), UiKit.Red);
        bossBar.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        bossBox.AddChild(bossName);
        bossBox.AddChild(bossBar);
        top.AddChild(bossBox);
        root.AddChild(top);

        banner = UiKit.Label("", 16, UiKit.Red, HorizontalAlignment.Center);
        banner.AddThemeConstantOverride("outline_size", 6);
        banner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        banner.GrowHorizontal = Control.GrowDirection.Both;
        banner.OffsetTop = -70;
        banner.Visible = false;
        root.AddChild(banner);

        overlay = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(overlay);
    }

    static ProgressBar Bar(Vector2 size, Color fill)
    {
        var b = new ProgressBar { CustomMinimumSize = size, ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        var bg = new StyleBoxFlat { BgColor = new Color("#4a2140"), BorderColor = UiKit.Outline };
        bg.SetBorderWidthAll(2);
        bg.SetCornerRadiusAll(5);
        // The fill carries its own ink border so it sits inside the outline.
        var fg = new StyleBoxFlat { BgColor = fill, BorderColor = UiKit.Outline };
        fg.SetBorderWidthAll(2);
        fg.SetCornerRadiusAll(5);
        b.AddThemeStyleboxOverride("background", bg);
        b.AddThemeStyleboxOverride("fill", fg);
        return b;
    }

    public void ShowPanel(Control panel)
    {
        UiKit.ClearChildren(overlay);
        overlay.AddChild(panel);
    }

    /// <summary>Hides the open shop or evolution panel while the pause menu is up.</summary>
    public void SetPanelVisible(bool on) => overlay.Visible = on;

    public void ClearPanel() => UiKit.ClearChildren(overlay);

    /// <summary>Big blinking message in the middle of the screen.</summary>
    public void Banner(string text, float seconds, Color? color = null)
    {
        banner.Text = text;
        banner.AddThemeColorOverride("font_color", color ?? UiKit.Red);
        bannerT = seconds;
    }

    public override void _Process(double delta)
    {
        bannerT -= (float)delta;
        banner.Visible = bannerT > 0 && Main.I.Phase == Phase.Wave;
        if (banner.Visible) banner.Modulate = new Color(1, 1, 1, ((int)(bannerT * 4) % 2 == 0) ? 1f : 0.55f);
    }

    public void Refresh()
    {
        var m = Main.I;
        var p = m.Player;
        bool inWave = m.Phase == Phase.Wave;
        left.Visible = top.Visible = inWave;
        if (!inWave) return;
        hpBar.MaxValue = p.Stats.MaxHp;
        hpBar.Value = p.Hp;
        hpText.Text = $"{Mathf.CeilToInt(p.Hp)} / {p.Stats.MaxHp}";
        xpBar.MaxValue = m.XpToNext;
        xpBar.Value = m.Xp;
        levelText.Text = $"LV {m.Level}";
        biomassText.Text = m.Biomass.ToString();
        var d = m.Director;
        waveText.Text = d.IsBossWave ? $"Wave {m.WaveIndex + 1} / {m.WaveCount}  -  BOSS" : $"Wave {m.WaveIndex + 1} / {m.WaveCount}";
        timerText.Visible = !d.IsBossWave;
        timerText.Text = Mathf.CeilToInt(d.TimeLeft).ToString();
        timerText.AddThemeColorOverride("font_color", d.TimeLeft <= 5 ? UiKit.Red : UiKit.Ink);

        var boss = d.Boss;
        bossBox.Visible = boss != null;
        if (boss != null)
        {
            bossName.Text = boss.Enraged ? $"{boss.Def.Name}  (ENRAGED)" : boss.Def.Name;
            bossName.AddThemeColorOverride("font_color", boss.Enraged ? UiKit.Red : UiKit.Ink);
            bossBar.MaxValue = boss.Body.MaxHp;
            bossBar.Value = boss.Dead ? 0 : Mathf.Max(0, boss.Body.Hp);
        }
    }
}
