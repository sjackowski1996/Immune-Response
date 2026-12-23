using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Your germ in the shop, idling and wearing everything you have bought.</summary>
public partial class GermPortrait : Control
{
    GermRig rig;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 76);
        MouseFilter = MouseFilterEnum.Ignore;
        rig = new GermRig(false) { Scale = Vector2.One * 2.1f };
        AddChild(rig);
        Resized += () => rig.Position = Size / 2; // before the first draw, so he never flashes in the corner
    }

    public void Dress(ICollection<string> worn) => rig.Dress(worn);

    public override void _Process(double delta)
    {
        rig.Animate((float)delta, Vector2.Zero, false, false);
    }
}