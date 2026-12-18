using Godot;

namespace ImmuneResponse;

/// <summary>Top-left HP / XP / biomass, top-center wave and timer, plus a layer for modal panels.</summary>
public partial class Hud : CanvasLayer
{
    Control root, overlay;
    VBoxContainer left, top;
    ProgressBar hpBar, xpBar;
    Label hpText, levelText, biomassText, waveText, timerText;

    public override void _Ready()
    {
        Layer = 10;
        root = new Control { Theme = UiKit.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        left = new VBoxContainer { Position = new Vector2(8, 8) };
        left.AddThemeConstantOverride("separation", 3);
        root.AddChild(left);

        hpBar = Bar(new Vector2(120, 12), UiKit.Red);
        hpText = UiKit.Label("", 8, null, HorizontalAlignment.Center);
        hpText.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        hpText.VerticalAlignment = VerticalAlignment.Center;
        hpBar.AddChild(hpText);
        left.AddChild(hpBar);

        var xpRow = new HBoxContainer();
        xpRow.AddThemeConstantOverride("separation", 4);
        xpBar = Bar(new Vector2(92, 6), UiKit.Green);
        xpBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        levelText = UiKit.Label("", 8, UiKit.GreenLight);
        xpRow.AddChild(xpBar);
        xpRow.AddChild(levelText);
        left.AddChild(xpRow);

        var bioRow = new HBoxContainer();
        bioRow.AddThemeConstantOverride("separation", 4);
        bioRow.AddChild(new TextureRect
        {
            Texture = GameData.Tex("biomass"),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(9, 9),
        });
        biomassText = UiKit.Label("0", 10, UiKit.Biomass);
        bioRow.AddChild(biomassText);
        left.AddChild(bioRow);

        top = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        top.OffsetTop = 4;
        top.AddThemeConstantOverride("separation", -2);
        waveText = UiKit.Label("", 10, UiKit.Muted, HorizontalAlignment.Center);
        timerText = UiKit.Label("", 22, UiKit.Ink, HorizontalAlignment.Center);
        timerText.AddThemeConstantOverride("outline_size", 4);
        top.AddChild(waveText);
        top.AddChild(timerText);
        root.AddChild(top);

        overlay = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(overlay);
    }

    static ProgressBar Bar(Vector2 size, Color fill)
    {
        var b = new ProgressBar { CustomMinimumSize = size, ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        var bg = new StyleBoxFlat { BgColor = new Color("#1a0a1e"), BorderColor = UiKit.Outline };
        bg.SetBorderWidthAll(1);
        bg.SetCornerRadiusAll(2);
        var fg = new StyleBoxFlat { BgColor = fill };
        fg.SetCornerRadiusAll(2);
        b.AddThemeStyleboxOverride("background", bg);
        b.AddThemeStyleboxOverride("fill", fg);
        return b;
    }

    public void ShowPanel(Control panel)
    {
        UiKit.ClearChildren(overlay);
        overlay.AddChild(panel);
    }

    public void ClearPanel() => UiKit.ClearChildren(overlay);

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
        waveText.Text = $"Wave {m.WaveIndex + 1} / {m.WaveCount}";
        timerText.Text = m.Phase == Phase.Wave ? Mathf.CeilToInt(m.Director.TimeLeft).ToString() : "";
        timerText.AddThemeColorOverride("font_color", m.Director.TimeLeft <= 5 ? UiKit.Red : UiKit.Ink);
    }
}
