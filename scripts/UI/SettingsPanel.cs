using Godot;
using System;

namespace ImmuneResponse;

/// <summary>Options shared by the title screen and the pause menu. Changes save right away.</summary>
public partial class SettingsPanel : PanelContainer
{
    readonly Action back;
    Button fullscreen;

    public SettingsPanel(Action onBack) { back = onBack; }
    public SettingsPanel() { }

    public override void _Ready()
    {
        Theme = UiKit.Theme;
        CustomMinimumSize = new Vector2(210, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);

        var title = UiKit.Label("Settings", 18, UiKit.GreenLight, HorizontalAlignment.Center);
        title.AddThemeConstantOverride("outline_size", 4);
        box.AddChild(title);

        fullscreen = Toggle(box, "Fullscreen", () => Settings.Fullscreen, Settings.SetFullscreen);
        Toggle(box, "Screen shake", () => Settings.ScreenShake, Settings.SetScreenShake);
        Toggle(box, "Damage numbers", () => Settings.DamageNumbers, Settings.SetDamageNumbers);

        box.AddChild(UiKit.MenuButton("Back", () => back?.Invoke()));
        fullscreen.CallDeferred(Control.MethodName.GrabFocus);
    }

    static Button Toggle(VBoxContainer box, string name, Func<bool> get, Action<bool> set)
    {
        string Text() => $"{name}:  {(get() ? "On" : "Off")}";
        Button b = null;
        b = UiKit.Button(Text(), () => set(!get()), 11);
        b.CustomMinimumSize = new Vector2(0, 24);
        // Kept in step so F11 also updates the Fullscreen row.
        var sync = new Timer { WaitTime = 0.05, Autostart = true };
        sync.Timeout += () => b.Text = Text();
        b.AddChild(sync);
        box.AddChild(b);
        return b;
    }
}
