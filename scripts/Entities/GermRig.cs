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
            Boil.Apply(legs[i], i + 1);
            AddChild(legs[i]);
        }
        body = new Sprite2D();
        Art.Dress(body, "germ_body");
        Boil.Apply(body);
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
        Boil.Apply(s); // same seed as the body, so items stay glued to him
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
        const int Joints = 9;
        const float Half = 2f; // half the height of germ_arm.png, in game units
        readonly Vector2[] pts = new Vector2[Joints];
        readonly Vector2[] up = new Vector2[Joints]; // from the middle of the arm to its upper edge, at each joint
        readonly Vector2[] quad = new Vector2[4], uvs = new Vector2[4];
        static readonly Color[] white = { Colors.White, Colors.White, Colors.White, Colors.White };
        Texture2D tex;

        public override void _Ready()
        {
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            tex = GameData.Tex("germ_arm", "cartoon");
        }

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            int n = 0;
            foreach (var s in Main.I.Weapons.Slots) DrawArm(s, n++);
        }

        void DrawArm(WeaponSystem.Slot s, int n)
        {
            Vector2 hand = ToLocal(HandPos(s));
            float side = hand.X < 0 ? -1 : 1;
            var shoulder = new Vector2(2.5f * side, Mathf.Clamp(hand.Y * 0.6f, -7f, 7f));
            // A slight droop, so the arm reads as soft rather than a stick. The nudge matches his wobbling outline.
            Vector2 mid = (shoulder + hand) / 2 + new Vector2(0, 2.2f) + Boil.Nudge(n) * 0.45f;
            for (int i = 0; i < Joints; i++)
            {
                float t = i / (Joints - 1f);
                pts[i] = shoulder.Lerp(mid, t).Lerp(mid.Lerp(hand, t), t);
            }
            for (int i = 0; i < Joints; i++)
            {
                Vector2 along = pts[Mathf.Min(i + 1, Joints - 1)] - pts[Mathf.Max(i - 1, 0)];
                up[i] = new Vector2(along.Y, -along.X).Normalized() * Half * side; // light side always on top
            }
            // One quad per joint. A single polygon would fail to draw when a short arm folds over itself.
            for (int i = 0; i < Joints - 1; i++)
            {
                (quad[0], quad[1]) = (pts[i] + up[i], pts[i + 1] + up[i + 1]);
                (quad[2], quad[3]) = (pts[i + 1] - up[i + 1], pts[i] - up[i]);
                (uvs[0], uvs[1], uvs[2], uvs[3]) = (new(0.4f, 0), new(0.6f, 0), new(0.6f, 1), new(0.4f, 1));
                DrawPrimitive(quad, white, uvs, tex);
            }
        }
    }

    /// <summary>Drawn in front of the weapons. Added by Main right after WeaponSystem.</summary>
    public partial class Hands : Node2D
    {
        const float Size = 4.4f; // germ_hand.png, in game units
        Texture2D tex;

        public override void _Ready()
        {
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            tex = GameData.Tex("germ_hand", "cartoon");
        }

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            foreach (var s in Main.I.Weapons.Slots)
                DrawTextureRect(tex, new Rect2(HandPos(s) - Vector2.One * Size / 2, Vector2.One * Size), false);
        }
    }
}
