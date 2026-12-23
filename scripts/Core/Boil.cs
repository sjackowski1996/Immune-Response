using Godot;
using System.Collections.Generic;

namespace ImmuneResponse;

/// <summary>
/// The living ink outline on characters (assets/cartoon/boil.gdshader). Materials are shared, so hundreds of
/// enemies stay cheap; a few seeds keep neighbours from wobbling in step.
/// </summary>
public static class Boil
{
    const int Seeds = 5;
    const float Rate = 7f; // redraws per second
    static readonly Dictionary<(int, float, float, float), ShaderMaterial> cache = new();
    static int next;

    /// <summary>amount and size are in game units; texels = the sprite's texture pixels per unit.</summary>
    public static void Apply(CanvasItem item, int seed = 0, float amount = 0.5f, float size = 4.5f, float texels = Art.TexelsPerUnit)
    {
        if (!Art.Cartoon) return;
        var key = (seed, amount, size, texels);
        if (!cache.TryGetValue(key, out var mat))
        {
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/cartoon/boil.gdshader") };
            mat.SetShaderParameter("seed", seed * 1.37f);
            mat.SetShaderParameter("amount", amount);
            mat.SetShaderParameter("size", size);
            mat.SetShaderParameter("texels", texels);
            mat.SetShaderParameter("rate", Rate);
            cache[key] = mat;
        }
        item.Material = mat;
    }

    /// <summary>A different seed for each enemy.</summary>
    public static int NextSeed() => 1 + next++ % Seeds;

    /// <summary>The same kind of nudge for shapes drawn in code: changes with every redraw, -1 to 1 on each axis.</summary>
    public static Vector2 Nudge(int id)
    {
        int frame = (int)(Time.GetTicksMsec() / 1000.0 * Rate);
        return new Vector2(Hash(frame * 31 + id * 7), Hash(frame * 17 + id * 13 + 5));
    }

    static float Hash(int n)
    {
        float s = Mathf.Sin(n * 12.9898f) * 43758.547f;
        return (s - Mathf.Floor(s)) * 2f - 1f;
    }
}