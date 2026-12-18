using Godot;
using System;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>After a wave: pick 1 of 3 evolutions for each level gained.</summary>
public partial class EvolutionPanel : Control, IAutoPanel
{
    readonly Action done;
    int remaining, total;
    Label title;
    HBoxContainer cards;
    readonly List<(Button btn, UpgradeDef def)> current = new();

    public EvolutionPanel(int levels, Action onDone)
    {
        remaining = total = levels;
        done = onDone;
    }

    public EvolutionPanel() { }

    public override void _Ready()
    {
        var (_, center) = UiKit.Modal(this);
        var panel = new PanelContainer();
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);

        title = UiKit.Label("", 16, UiKit.GreenLight, HorizontalAlignment.Center);
        title.AddThemeConstantOverride("outline_size", 3);
        box.AddChild(title);
        box.AddChild(UiKit.Label("Choose how your germ evolves", 9, UiKit.Muted, HorizontalAlignment.Center));

        cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", 6);
        box.AddChild(cards);
        Roll();
    }

    void Roll()
    {
        title.Text = total > 1 ? $"Evolve! ({total - remaining + 1} of {total})" : "Evolve!";
        UiKit.ClearChildren(cards);
        current.Clear();

        var pool = new List<UpgradeDef>(GameData.Evolutions);
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int idx = Main.Rng.Next(pool.Count);
            var def = pool[idx];
            pool.RemoveAt(idx);

            var btn = new Button { CustomMinimumSize = new Vector2(118, 86), FocusMode = FocusModeEnum.All };
            var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(8, 8) };
            inner.AddThemeConstantOverride("separation", 6);
            inner.AddChild(UiKit.Label(def.Name, 11, UiKit.Ink));
            inner.AddChild(UiKit.Effects(def.Effects, 10));
            btn.AddChild(inner);
            btn.Pressed += () => Pick(def);
            cards.AddChild(btn);
            current.Add((btn, def));
        }
        if (current.Count > 0) current[0].btn.CallDeferred(Control.MethodName.GrabFocus);
    }

    void Pick(UpgradeDef def)
    {
        Main.I.ApplyUpgrade(def);
        remaining--;
        if (remaining > 0) Roll();
        else done?.Invoke();
    }

    public void AutoAct()
    {
        if (current.Count > 0) Pick(current[0].def);
    }
}
