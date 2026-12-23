using Godot;

namespace ImmuneResponse;

/// <summary>Registers input actions in code: WASD, arrow keys, gamepad stick and d-pad.</summary>
public static class GameInput
{
    public static void Setup()
    {
        Add("move_left", Key(Godot.Key.A), Key(Godot.Key.Left), Axis(JoyAxis.LeftX, -1), Pad(JoyButton.DpadLeft));
        Add("move_right", Key(Godot.Key.D), Key(Godot.Key.Right), Axis(JoyAxis.LeftX, 1), Pad(JoyButton.DpadRight));
        Add("move_up", Key(Godot.Key.W), Key(Godot.Key.Up), Axis(JoyAxis.LeftY, -1), Pad(JoyButton.DpadUp));
        Add("move_down", Key(Godot.Key.S), Key(Godot.Key.Down), Axis(JoyAxis.LeftY, 1), Pad(JoyButton.DpadDown));
        Add("pause", Key(Godot.Key.Escape), Key(Godot.Key.P), Pad(JoyButton.Start));
    }

    static void Add(string name, params InputEvent[] events)
    {
        if (InputMap.HasAction(name)) return;
        InputMap.AddAction(name, 0.2f);
        foreach (var e in events) InputMap.ActionAddEvent(name, e);
    }

    static InputEventKey Key(Key k) => new() { PhysicalKeycode = k };
    static InputEventJoypadMotion Axis(JoyAxis a, float v) => new() { Axis = a, AxisValue = v };
    static InputEventJoypadButton Pad(JoyButton b) => new() { ButtonIndex = b };
}
