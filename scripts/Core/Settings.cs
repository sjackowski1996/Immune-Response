using Godot;

namespace ImmuneResponse;

/// <summary>Player options, saved to user://settings.cfg.</summary>
public static class Settings
{
    const string Path = "user://settings.cfg";

    public static bool Fullscreen { get; private set; } = true;
    public static bool ScreenShake { get; private set; } = true;
    public static bool DamageNumbers { get; private set; } = true;

    static bool loaded;

    /// <summary>Loads options and applies the window mode, once per launch. Test runs keep their own window.</summary>
    public static void Start(bool applyWindow)
    {
        if (loaded) return;
        loaded = true;
        var c = new ConfigFile();
        if (c.Load(Path) == Error.Ok)
        {
            Fullscreen = c.GetValue("video", "fullscreen", true).AsBool();
            ScreenShake = c.GetValue("game", "screen_shake", true).AsBool();
            DamageNumbers = c.GetValue("game", "damage_numbers", true).AsBool();
        }
        // "--windowed" after "--" is for testing: it skips fullscreen without changing the saved option.
        if (applyWindow && Fullscreen && System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--windowed") < 0) ApplyWindow();
    }

    public static void SetFullscreen(bool on) { Fullscreen = on; ApplyWindow(); Save(); }
    public static void SetScreenShake(bool on) { ScreenShake = on; Save(); }
    public static void SetDamageNumbers(bool on) { DamageNumbers = on; Save(); }

    static void ApplyWindow() => DisplayServer.WindowSetMode(
        Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);

    static void Save()
    {
        var c = new ConfigFile();
        c.SetValue("video", "fullscreen", Fullscreen);
        c.SetValue("game", "screen_shake", ScreenShake);
        c.SetValue("game", "damage_numbers", DamageNumbers);
        var err = c.Save(Path);
        if (err != Error.Ok) GD.PushWarning($"Could not save settings: {err}");
    }
}

/// <summary>F11 toggles fullscreen everywhere, even while paused. Added by the title screen and the game.</summary>
public partial class WindowKeys : Node
{
    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _UnhandledKeyInput(InputEvent ev)
    {
        if (ev is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) return;
        Settings.SetFullscreen(DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Fullscreen);
        GetViewport().SetInputAsHandled();
    }
}
