using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>Floating damage numbers and pop rings, all drawn in one node.</summary>
public partial class Fx : Node2D
{
    class Txt { public Vector2 Pos; public string S; public Color C; public float T, Life; public int Size; }
    class RingFx { public Vector2 Pos; public float T, Life, R; public Color C; }

    readonly List<Txt> texts = new();
    readonly List<RingFx> rings = new();
    Font font;

    public override void _Ready()
    {
        ZIndex = 50;
        font = ThemeDB.FallbackFont;
    }

    public void Text(Vector2 pos, string s, Color c, int size = 8)
    {
        if (texts.Count > 160) texts.RemoveAt(0);
        float jitter = (float)Main.Rng.NextDouble() * 8f - 4f;
        texts.Add(new Txt { Pos = pos + new Vector2(jitter, -6), S = s, C = c, Life = 0.7f, Size = size });
    }

    public void Ring(Vector2 pos, float radius, Color c)
    {
        if (rings.Count > 120) rings.RemoveAt(0);
        rings.Add(new RingFx { Pos = pos, R = radius, C = c, Life = 0.25f });
    }

    public void Tick(float dt)
    {
        foreach (var t in texts) t.T += dt;
        foreach (var r in rings) r.T += dt;
        texts.RemoveAll(t => t.T >= t.Life);
        rings.RemoveAll(r => r.T >= r.Life);
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var r in rings)
        {
            float k = r.T / r.Life;
            DrawArc(r.Pos, r.R * (0.4f + 0.8f * k), 0, Mathf.Tau, 16, new Color(r.C, 1 - k), 1.5f);
        }
        var outline = new Color("#241133");
        foreach (var t in texts)
        {
            float k = t.T / t.Life;
            float alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            float w = font.GetStringSize(t.S, HorizontalAlignment.Left, -1, t.Size).X;
            var p = t.Pos + new Vector2(-w / 2, -14f * Mathf.Sqrt(k));
            DrawStringOutline(font, p, t.S, HorizontalAlignment.Left, -1, t.Size, 3, new Color(outline, alpha));
            DrawString(font, p, t.S, HorizontalAlignment.Left, -1, t.Size, new Color(t.C, alpha));
        }
    }
}
