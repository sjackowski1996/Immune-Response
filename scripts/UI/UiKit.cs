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
    public static readonly Color Muted = new("#b39ab8");
    public static readonly Color Green = new("#6fd64a");
    public static readonly Color GreenLight = new("#c6ff8a");
    public static readonly Color Purple = new("#c07af0");
    public static readonly Color Red = new("#ff4a5a");
    public static readonly Color Biomass = new("#b6f03c");
    public static readonly Color Panel = new("#1d0d24");
    public static readonly Color Edge = new("#4a2a52");
    public static readonly Color Outline = new("#241133");

    static Theme theme;

    public static Theme Theme => theme ??= BuildTheme();

    static Theme BuildTheme()
    {
        var t = new Theme { DefaultFontSize = 10 };

        t.SetStylebox("normal", "Button", Box(new Color("#2a1430"), Edge));
        t.SetStylebox("hover", "Button", Box(new Color("#3a1c42"), Green));
        t.SetStylebox("pressed", "Button", Box(new Color("#24402a"), GreenLight));
        t.SetStylebox("disabled", "Button", Box(new Color("#1a0c1f"), new Color("#2e1a34")));
        var focus = Box(new Color(0, 0, 0, 0), GreenLight);
        focus.DrawCenter = false;
        t.SetStylebox("focus", "Button", focus);
        t.SetColor("font_color", "Button", Ink);
        t.SetColor("font_hover_color", "Button", GreenLight);
        t.SetColor("font_pressed_color", "Button", GreenLight);
        t.SetColor("font_focus_color", "Button", Ink);
        t.SetColor("font_disabled_color", "Button", new Color("#6a5570"));

        t.SetStylebox("panel", "PanelContainer", Box(new Color(Panel, 0.96f), Edge, 4, 8));
        t.SetColor("font_color", "Label", Ink);
        t.SetColor("font_outline_color", "Label", Outline);
        return t;
    }

    public static StyleBoxFlat Box(Color bg, Color border, int radius = 3, int pad = 5)
    {
        var b = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
        };
        b.SetBorderWidthAll(1);
        b.SetCornerRadiusAll(radius);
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
