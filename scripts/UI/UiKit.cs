using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

public interface IAutoPanel
{
    /// <summary>Used by the dev autopilot to make one choice on this panel.</summary>
    void AutoAct();
}

/// <summary>Shared UI palette, theme and small builders.</summary>
public static class UiKit
{
    public static readonly Color Ink = new("#f2f4ff");
    public static readonly Color Muted = new("#cdb4d6");
    public static readonly Color Green = new("#6fd64a");
    public static readonly Color GreenLight = new("#c6ff8a");
    public static readonly Color Purple = new("#c07af0");
    public static readonly Color Red = new("#ff4a5a");
    public static readonly Color Biomass = new("#b6f03c");
    public static readonly Color Panel = new("#35194a");
    public static readonly Color Outline = new("#241133");

    static Theme theme;
    static Font font;

    /// <summary>The default font, thickened to match the ink outlines.</summary>
    public static Font Font => font ??= new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.7f };

    /// <summary>A cartoon sprite scaled to fit a box in the UI.</summary>
    public static TextureRect Icon(string name, float w, float h) => new()
    {
        Texture = GameData.Tex(name, "cartoon"),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(w, h),
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>Makes a button green, for the action the player most likely wants.</summary>
    public static Button Primary(Button b)
    {
        b.AddThemeStyleboxOverride("normal", Box(new Color("#2f8433"), Outline));
        b.AddThemeStyleboxOverride("hover", Box(new Color("#3f9a3a"), Outline));
        return b;
    }

    public static Theme Theme => theme ??= BuildTheme();

    static Theme BuildTheme()
    {
        var t = new Theme { DefaultFontSize = 10, DefaultFont = Font };

        t.SetStylebox("normal", "Button", Box(new Color("#5c2f7c"), Outline));
        t.SetStylebox("hover", "Button", Box(new Color("#7a42a0"), Outline));
        t.SetStylebox("pressed", "Button", Box(new Color("#3f9a3a"), Outline));
        t.SetStylebox("disabled", "Button", Box(new Color("#2b1539"), Outline));
        var focus = Box(new Color(0, 0, 0, 0), GreenLight);
        focus.DrawCenter = false;
        focus.SetBorderWidthAll(2);
        t.SetStylebox("focus", "Button", focus);
        t.SetColor("font_color", "Button", Ink);
        t.SetColor("font_hover_color", "Button", GreenLight);
        t.SetColor("font_pressed_color", "Button", GreenLight);
        t.SetColor("font_focus_color", "Button", Ink);
        t.SetColor("font_disabled_color", "Button", new Color("#8a6f96"));

        t.SetStylebox("panel", "PanelContainer", Box(new Color(Panel, 0.98f), Outline, 8, 8));
        t.SetColor("font_color", "Label", Ink);
        t.SetColor("font_outline_color", "Label", Outline);
        return t;
    }

    public static StyleBoxFlat Box(Color bg, Color border, int radius = 5, int pad = 5)
    {
        var b = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
        };
        b.SetBorderWidthAll(1);
        b.BorderWidthBottom = 3; // chunky ink edge, like the drawings
        b.SetCornerRadiusAll(radius);
        b.CornerDetail = 8;
        b.ContentMarginLeft = b.ContentMarginRight = pad;
        b.ContentMarginTop = b.ContentMarginBottom = pad - 1;
        return b;
    }

    public static Label Label(string text, int size = 10, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        if (color.HasValue) l.AddThemeColorOverride("font_color", color.Value);
        return l;
    }

    public static Button Button(string text, System.Action onPress, int size = 10)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", size);
        b.Pressed += onPress;
        return b;
    }

    /// <summary>A larger button for menus.</summary>
    public static Button MenuButton(string text, System.Action onPress, int size = 13)
    {
        var b = Button(text, onPress, size);
        b.CustomMinimumSize = new Vector2(0, size + 15);
        return b;
    }

    /// <summary>A menu button that asks once more before throwing the run away.</summary>
    public static Button ConfirmButton(string text, System.Action onConfirm)
    {
        bool armed = false;
        Button b = null;
        b = MenuButton(text, () =>
        {
            if (armed) { onConfirm(); return; }
            armed = true;
            b.Text = "Sure? You lose this run";
            b.AddThemeColorOverride("font_color", Red);
            b.AddThemeColorOverride("font_focus_color", Red);
            b.AddThemeColorOverride("font_hover_color", Red);
        });
        b.FocusExited += () =>
        {
            armed = false;
            b.Text = text;
            foreach (var c in new[] { "font_color", "font_focus_color", "font_hover_color" }) b.RemoveThemeColorOverride(c);
        };
        return b;
    }

    /// <summary>One line per stat change, green for buffs and red for drawbacks.</summary>
    public static VBoxContainer Effects(List<StatMod> mods, int size = 9)
    {
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 0);
        foreach (var m in mods)
            box.AddChild(Label(Stats.Format(m), size, m.Amount >= 0 ? Green : Red));
        return box;
    }

    /// <summary>Full-screen dimmer with a centered container for a modal panel.</summary>
    public static (Control root, CenterContainer center) Modal(Control owner)
    {
        owner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        owner.MouseFilter = Control.MouseFilterEnum.Stop;
        var dim = new ColorRect { Color = new Color(0.05f, 0.01f, 0.06f, 0.7f), MouseFilter = Control.MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        owner.AddChild(dim);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        owner.AddChild(center);
        return (owner, center);
    }

    public static void ClearChildren(Node n)
    {
        foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
    }
}
