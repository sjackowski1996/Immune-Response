using Godot;

namespace ImmuneResponse;

/// <summary>Pauses the whole game while it exists. Opened by Main; removes itself on resume.</summary>
public partial class PauseMenu : CanvasLayer
{
    CenterContainer center;
    Control menu;
    SettingsPanel settings;
    Button resume, settingsBtn;
    Control focusBefore;

    public override void _Ready()
    {
        Layer = 20;
        ProcessMode = ProcessModeEnum.Always;
        // Hide the shop or evolution cards so the keyboard and gamepad can't reach them behind this menu.
        focusBefore = GetViewport().GuiGetFocusOwner();
        Main.I.Hud.SetPanelVisible(false);
        GetTree().Paused = true;

        var root = new Control { Theme = UiKit.Theme };
        AddChild(root);
        (_, center) = UiKit.Modal(root);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(210, 0) };
        menu = panel;
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);

        var m = Main.I;
        var title = UiKit.Label("Paused", 20, UiKit.GreenLight, HorizontalAlignment.Center);
        title.AddThemeConstantOverride("outline_size", 4);
        box.AddChild(title);
        box.AddChild(UiKit.Label($"Wave {m.WaveIndex + 1} / {m.WaveCount}   -   Level {m.Level}   -   {m.Kills} cells destroyed",
            8, UiKit.Muted, HorizontalAlignment.Center));

        resume = UiKit.Primary(UiKit.MenuButton("Resume", Resume));
        settingsBtn = UiKit.MenuButton("Settings", OpenSettings);
        box.AddChild(resume);
        box.AddChild(settingsBtn);
        box.AddChild(UiKit.ConfirmButton("Restart run", () => Leave(() => GetTree().ReloadCurrentScene())));
        box.AddChild(UiKit.ConfirmButton("Quit to title", () => Leave(() => GetTree().ChangeSceneToFile(Title.ScenePath))));
        resume.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if (!ev.IsActionPressed("pause") && !ev.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled(); // before resuming, or the game would pause again on the same press
        if (settings != null) CloseSettings();
        else Resume();
    }

    void OpenSettings()
    {
        menu.Visible = false;
        settings = new SettingsPanel(CloseSettings);
        center.AddChild(settings);
    }

    void CloseSettings()
    {
        settings.QueueFree();
        settings = null;
        menu.Visible = true;
        settingsBtn.GrabFocus();
    }

    void Resume()
    {
        GetTree().Paused = false;
        Main.I.Hud.SetPanelVisible(true);
        if (IsInstanceValid(focusBefore) && focusBefore.IsVisibleInTree()) focusBefore.GrabFocus();
        QueueFree();
    }

    void Leave(System.Action go)
    {
        GetTree().Paused = false;
        go();
    }
}
