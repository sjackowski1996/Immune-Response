using Godot;

namespace ImmuneResponse;

/// <summary>Title screen and the first scene of the game: the germ faces down the Giant Leukocyte over a live bloodstream.</summary>
public partial class Title : Node2D
{
    public const string ScenePath = "res://scenes/Title.tscn";
    const string GameScene = "res://scenes/Main.tscn";
    const float Texels = 5f; // TEXELS in tools/concept_art/export_title.py

    readonly Sprite2D[] mob = new Sprite2D[5];
    static readonly Vector2[] MobSpots = { new(330, 232), new(375, 312), new(596, 292), new(620, 250), new(318, 285) };
    Sprite2D logo, germ, boss;
    Control menu, settingsHolder;
    SettingsPanel settings;
    Button play, settingsBtn;
    float t;

    public override void _Ready()
    {
        var auto = AutoTest.FromArgs();
        Settings.Start(auto == null);
        if (auto != null)
        {
            auto.Free();
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, GameScene); // test runs skip the title
            return;
        }
        GameInput.Setup();
        AddChild(new WindowKeys());

        var arena = new Arena();
        AddChild(arena);
        arena.Build(new Rect2(-60, -60, 760, 480)); // walls sit just off screen

        boss = Art("title_boss", new Vector2(482, 122));
        for (int i = 0; i < mob.Length; i++)
        {
            mob[i] = new Sprite2D { Position = MobSpots[i] };
            ImmuneResponse.Art.Dress(mob[i], i % 3 == 2 ? "neutrophil" : "antibody");
            Boil.Apply(mob[i], i + 1);
            AddChild(mob[i]);
        }
        germ = Art("title_germ", new Vector2(478, 246));
        Boil.Apply(boss, 1, 1.1f, 13f, Texels);
        Boil.Apply(germ, 2, 0.9f, 10f, Texels);
        logo = Art("title_logo", new Vector2(158, 82));

        BuildMenu();
    }

    Sprite2D Art(string name, Vector2 pos)
    {
        var s = new Sprite2D
        {
            Texture = GameData.Tex(name, "cartoon"),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            Position = pos,
        };
        AddChild(s);
        return s;
    }

    void BuildMenu()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        var root = new Control { Theme = UiKit.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        var box = new VBoxContainer { Position = new Vector2(78, 176), CustomMinimumSize = new Vector2(160, 0) };
        box.AddThemeConstantOverride("separation", 7);
        play = UiKit.Primary(UiKit.MenuButton("Play", () => GetTree().ChangeSceneToFile(GameScene), 16));
        settingsBtn = UiKit.MenuButton("Settings", OpenSettings);
        box.AddChild(play);
        box.AddChild(settingsBtn);
        box.AddChild(UiKit.MenuButton("Quit", () => GetTree().Quit()));
        root.AddChild(box);
        menu = box;

        var hint = UiKit.Label("Move with WASD, arrow keys or a gamepad. Weapons fire on their own.", 8, UiKit.Ink);
        hint.AddThemeConstantOverride("outline_size", 4);
        hint.Position = new Vector2(12, 340);
        root.AddChild(hint);

        settingsHolder = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(53, 170) };
        root.AddChild(settingsHolder);

        play.CallDeferred(Control.MethodName.GrabFocus);
    }

    void OpenSettings()
    {
        menu.Visible = false;
        settings = new SettingsPanel(CloseSettings);
        settingsHolder.AddChild(settings);
    }

    void CloseSettings()
    {
        settings.QueueFree();
        settings = null;
        menu.Visible = true;
        settingsBtn.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if (settings == null || !ev.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        CloseSettings();
    }

    public override void _Process(double delta)
    {
        if (germ == null) return;
        t += (float)delta;
        const float s = 1f / Texels;
        float breathe = Mathf.Sin(t * 2.4f);
        germ.Scale = new Vector2(1 + 0.012f * breathe, 1 - 0.018f * breathe) * s;
        germ.Position = new Vector2(478, 246 + 1.6f * breathe); // feet stay put
        boss.Scale = Vector2.One * s * (1 + 0.015f * Mathf.Sin(t * 1.3f));
        boss.Position = new Vector2(482, 122 + 3f * Mathf.Sin(t * 1.3f));
        logo.Scale = Vector2.One * s * (1 + 0.01f * Mathf.Sin(t * 1.8f));
        logo.Rotation = 0.012f * Mathf.Sin(t * 1.1f);
        for (int i = 0; i < mob.Length; i++)
        {
            mob[i].Scale = Vector2.One * ImmuneResponse.Art.Scale * 1.7f;
            mob[i].Rotation = 0.13f * Mathf.Sin(t * 4f + i * 1.7f);
            mob[i].Position = MobSpots[i] + new Vector2(0, -Mathf.Abs(Mathf.Sin(t * 4f + i * 1.7f)) * 3f);
        }
    }
}
