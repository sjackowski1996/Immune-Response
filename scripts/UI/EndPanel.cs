using Godot;

namespace ImmuneResponse;

/// <summary>Victory or defeat summary with a restart button.</summary>
public partial class EndPanel : Control, IAutoPanel
{
    readonly bool won;

    public EndPanel(bool victory) { won = victory; }
    public EndPanel() { }

    public override void _Ready()
    {
        var (_, center) = UiKit.Modal(this);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(220, 0) };
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);

        var m = Main.I;
        var title = UiKit.Label(won ? "Infection Spread!" : "Neutralized", 20,
            won ? UiKit.GreenLight : UiKit.Red, HorizontalAlignment.Center);
        title.AddThemeConstantOverride("outline_size", 4);
        box.AddChild(title);
        box.AddChild(UiKit.Label(won ? "The immune system couldn't stop you." : "The immune system wins this time.",
            9, UiKit.Muted, HorizontalAlignment.Center));
        box.AddChild(UiKit.Label(
            $"Wave reached: {m.WaveIndex + 1} / {m.WaveCount}\nLevel: {m.Level}\nCells destroyed: {m.Kills}\nBiomass left: {m.Biomass}",
            10, UiKit.Ink, HorizontalAlignment.Center));

        var again = UiKit.Button("Infect again", () => GetTree().ReloadCurrentScene(), 12);
        again.CustomMinimumSize = new Vector2(0, 26);
        box.AddChild(UiKit.Primary(again));
        var title2 = UiKit.Button("Title screen", () => GetTree().ChangeSceneToFile(Title.ScenePath), 12);
        title2.CustomMinimumSize = new Vector2(0, 26);
        box.AddChild(title2);
        again.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void AutoAct() { }
}
