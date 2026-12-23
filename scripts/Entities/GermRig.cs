using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// The cartoon germ: a body on four scuttling flagella, with stretchy arms reaching to each weapon.
/// Purely visual; Player still owns movement and health.
/// </summary>
public partial class GermRig : Node2D
{
    const float Unit = 7.6f; // game units per drawing unit (GERM in export_sprites.py)
    static readonly Color Ink = new("#241133"), Green = new("#6fd64a"), GreenDark = new("#3f9a3a");

    // Hips along the underside of the body, left to right.
    static readonly Vector2[] Hips = { new(-0.56f, 1.27f), new(-0.20f, 1.44f), new(0.20f, 1.44f), new(0.56f, 1.27f) };

    /// <summary>Shop mutations he can wear, innermost first (WEARABLES in tools/concept_art/items.py).</summary>
    static readonly string[] WearOrder =
    {
        "biofilm", "endospore", "glycocalyx", "hypermotile", "quorum_sensing",
        "exotoxin_gland", "siderophores", "lytic_enzymes", "plasmid_swap", "capsule",
    };

    readonly Sprite2D[] legs = new Sprite2D[4];
    readonly bool armed;
    Node2D torso, behind, front; // body plus worn items, squashed and flipped together
    Sprite2D body;
    float phase, moving, lean, facing = 1, sinceHit = 9f;

    /// <summary>armed: draw arms reaching to the weapons (off for the shop portrait).</summary>
    public GermRig(bool armed) { this.armed = armed; }
    public GermRig() { }

    public override void _Ready()
    {
        if (armed) AddChild(new Arms());
        torso = new Node2D();
        behind = new Node2D();
        front = new Node2D();
        AddChild(behind); // capsule tint, wings and antennae sit behind the legs and body
        for (int i = 0; i < 4; i++)
        {
            legs[i] = new Sprite2D { Position = Hips[i] * Unit, FlipH = i < 2 };
            Art.Dress(legs[i], i is 0 or 3 ? "germ_leg_outer" : "germ_leg_inner");
            AddChild(legs[i]);
        }
        body = new Sprite2D();
        Art.Dress(body, "germ_body");
        torso.AddChild(body);
        torso.AddChild(front);
        AddChild(torso);
    }

    /// <summary>Puts on every worn item. Items without art are skipped.</summary>
    public void Dress(ICollection<string> worn)
    {
        UiKit.ClearChildren(behind);
        UiKit.ClearChildren(front);
        Art.Dress(body, worn.Contains("quorum_sensing") ? "germ_body_bald" : "germ_body");
        foreach (var id in WearOrder)
        {
            if (!worn.Contains(id)) continue;
            Layer(behind, $"item_{id}_back");
            Layer(front, $"item_{id}_front");
        }
        // The capsule tint is the outermost layer, so behind him it goes furthest back.
        if (worn.Contains("capsule")) behind.MoveChild(behind.GetChild(-1), 0);
    }

    static void Layer(Node2D parent, string name)
    {
        if (!ResourceLoader.Exists($"res://assets/cartoon/{name}.png")) return;
        var s = new Sprite2D();
        Art.Dress(s, name);
        parent.AddChild(s);
    }

    public void Hit() => sinceHit = 0;

    public void Animate(float dt, Vector2 input, bool flash, bool hurt)
    {
        float speed = Mathf.Min(1f, input.Length());
        moving = Mathf.MoveToward(moving, speed, 8f * dt);
        lean = Mathf.Lerp(lean, input.X, Mathf.Min(1f, 12f * dt));
        phase += dt * Mathf.Lerp(3f, 19f, moving);
        sinceHit += dt;

        // Neighbouring legs swing in opposite steps and lift on the way forward.
        for (int i = 0; i < 4; i++)
        {
            float p = phase + (i % 2) * Mathf.Pi;
            legs[i].Rotation = Mathf.Sin(p) * Mathf.Lerp(0.05f, 0.50f, moving);
            legs[i].Position = Hips[i] * Unit + new Vector2(0, -Mathf.Max(0, Mathf.Cos(p)) * 1.8f * moving);
        }

        float hop = Mathf.Abs(Mathf.Sin(phase)) * moving;
        float squash = 0.03f * Mathf.Sin(phase) * (1f - moving) - 0.05f * hop
            + 0.28f * Mathf.Max(0, 1f - sinceHit / 0.2f);
        if (Mathf.Abs(input.X) > 0.1f) facing = input.X < 0 ? -1 : 1;
        // Rotation, then scale: Godot stores a mirrored X as a rotation, so set the whole transform at once.
        var pose = new Transform2D(lean * 0.10f + 0.05f * Mathf.Sin(phase) * moving,
            new Vector2(0, -hop * 1.4f + squash * 10f)) // squash toward the feet
            * Transform2D.Identity.Scaled(new Vector2((1 + squash) * facing, 1 - squash));
        torso.Transform = behind.Transform = pose;

        // A red blink instead of see-through: his overlapping parts would show through each other.
        Modulate = flash ? new Color(4, 4, 4)
            : hurt && (int)(sinceHit * 16) % 2 == 0 ? new Color(1.3f, 0.65f, 0.65f)
            : Colors.White;
    }

    /// <summary>Where the hand holds a weapon right now, in world coordinates.</summary>
    static Vector2 HandPos(WeaponSystem.Slot s)
    {
        var g = Art.Grip(s.Def.Sprite) * (s.Spr.Scale.X / Art.Scale);
        if (s.Spr.FlipV) g.Y = -g.Y;
        return s.Spr.Position + g.Rotated(s.Spr.Rotation);
    }

    /// <summary>Drawn behind the body.</summary>
    partial class Arms : Node2D
    {
        readonly Vector2[] pts = new Vector2[9];

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            foreach (var pass in new[] { (Ink, 2.5f), (Green, 1.6f) })
            foreach (var s in Main.I.Weapons.Slots)
            {
                Vector2 hand = ToLocal(HandPos(s));
                float side = hand.X < 0 ? -1 : 1;
                var shoulder = new Vector2(4f * side, Mathf.Clamp(hand.Y * 0.6f, -7f, 7f));
                // A slight droop, so the arm reads as soft rather than a stick.
                Vector2 mid = (shoulder + hand) / 2 + new Vector2(0, 2.2f);
                for (int i = 0; i < pts.Length; i++)
                {
                    float t = i / (pts.Length - 1f);
                    pts[i] = shoulder.Lerp(mid, t).Lerp(mid.Lerp(hand, t), t);
                }
                DrawPolyline(pts, pass.Item1, pass.Item2, true);
            }
        }
    }

    /// <summary>Drawn in front of the weapons. Added by Main right after WeaponSystem.</summary>
    public partial class Hands : Node2D
    {
        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            foreach (var s in Main.I.Weapons.Slots)
            {
                Vector2 p = HandPos(s);
                DrawCircle(p, 1.65f, Ink, true, -1, true);
                DrawCircle(p, 1.15f, GreenDark, true, -1, true);
                DrawCircle(p + new Vector2(-0.18f, -0.18f), 0.95f, Green, true, -1, true);
            }
        }
    }
}
