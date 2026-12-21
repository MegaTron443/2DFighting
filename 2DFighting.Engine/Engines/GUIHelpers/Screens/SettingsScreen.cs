using System;
using System.Collections.Generic;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Full Settings screen built declaratively on RaylibGui with slider, radio groups, bool toggle, and keybind grids.
/// </summary>
public sealed class SettingsScreen : GuiScreen
{
    private static readonly (int W, int H)[] Resolutions =
    {
        (800, 600),
        (1024, 768),
        (1280, 720),
        (1600, 900),
        (1920, 1080)
    };

    private static readonly int[] FpsOptions = { 60, 120, 144, 240 };

    private readonly KeybindRebindModal _rebindModal;
    private readonly List<(GuiButton Button, Func<AppConfig, string> Label)> _keybindButtons = new();

    private readonly GuiSlider _volumeSlider;
    private readonly GuiLabel _volumeLabel;
    private readonly GuiRadioGroup _difficultyRadio;
    private readonly GuiRadioGroup _fpsRadio;
    private readonly GuiLabel _resolutionLabel;
    private readonly GuiBoolButton _debugHitboxToggle;
    private bool _syncingFromConfig;

    public SettingsScreen(GuiContext ctx, KeybindRebindModal rebindModal)
        : base(GUIEngine.SettingsScreenId, zIndex: 30)
    {
        _rebindModal = rebindModal;
        CanFocus = true;

        Root.Style.Display = GuiDisplay.Column;
        Root.Style.DrawBackground = true;
        Root.Style.UseShaderPanel = false;
        Root.Style.BackgroundColor = new Color(18, 22, 34, 255);
        Root.Style.Padding = GuiEdges.Symmetric(22f, 40f);
        Root.Style.Gap = 12f;

        var title = ctx.Factory.Label("SETTINGS")
            .TextColor(Color.GOLD)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(4.4f))
            .Height(GuiLength.Vh(6.0f));

        var card = ctx.Factory.Panel()
            .Padding(16f)
            .Gap(10f)
            .Height(GuiLength.Auto);

        // Sound Volume row
        _volumeLabel = ctx.Factory.Label("100%")
            .TextAlign(GuiTextAlign.Center)
            .Width(GuiLength.Px(64f))
            .FontSize(GuiLength.Vh(2.2f));
        _volumeSlider = ctx.Factory.Slider(0f, 100f, 100f, (c, val) =>
        {
            if (_syncingFromConfig || !c.TryGetService(out GameGuiSession s)) return;
            ApplyVolume(s, (int)MathF.Round(val));
        })
        .Width(GuiLength.Fill())
        .Height(GuiLength.Px(30f));
        _volumeSlider.Step = 5f;
        _volumeSlider.ShowValueLabel = false;

        var volRow = BuildSettingRow(ctx, "Sound Volume",
            ctx.Factory.Button("-", c => { if (c.TryGetService(out GameGuiSession s)) ApplyVolume(s, s.Data.AppConfig.Sound.Volume - 10); }).Size(GuiLength.Px(42f), GuiLength.Px(32f)),
            _volumeSlider,
            _volumeLabel,
            ctx.Factory.Button("+", c => { if (c.TryGetService(out GameGuiSession s)) ApplyVolume(s, s.Data.AppConfig.Sound.Volume + 10); }).Size(GuiLength.Px(42f), GuiLength.Px(32f)));

        // AI Difficulty Radio
        _difficultyRadio = ctx.Factory.RadioGroup(
            new[] { "Easy", "Medium", "Hard" },
            selectedIndex: 1,
            style: GuiRadioStyle.TabButton,
            layout: GuiDisplay.Row,
            onChanged: (c, idx, _) =>
            {
                if (_syncingFromConfig || !c.TryGetService(out GameGuiSession s)) return;
                s.Data.AppConfig.AIDifficulty = idx switch
                {
                    0 => AIDifficulty.Easy,
                    2 => AIDifficulty.Hard,
                    _ => AIDifficulty.Medium
                };
                AppConfig.Save("config.json", s.Data.AppConfig);
            })
            .Size(GuiLength.Fill(), GuiLength.Px(34f));
        var diffRow = BuildSettingRow(ctx, "AI Difficulty", _difficultyRadio);

        // Target FPS Radio
        _fpsRadio = ctx.Factory.RadioGroup(
            new[] { "60", "120", "144", "240" },
            selectedIndex: 0,
            style: GuiRadioStyle.TabButton,
            layout: GuiDisplay.Row,
            onChanged: (c, idx, _) =>
            {
                if (_syncingFromConfig || !c.TryGetService(out GameGuiSession s)) return;
                s.Data.AppConfig.Display.TargetFps = FpsOptions[Math.Clamp(idx, 0, FpsOptions.Length - 1)];
                Raylib.SetTargetFPS(s.Data.AppConfig.Display.TargetFps);
                AppConfig.Save("config.json", s.Data.AppConfig);
            })
            .Size(GuiLength.Fill(), GuiLength.Px(34f));
        var fpsRow = BuildSettingRow(ctx, "Target FPS", _fpsRadio);

        // Resolution row
        _resolutionLabel = ctx.Factory.Label("1280x720")
            .TextAlign(GuiTextAlign.Center)
            .Width(GuiLength.Fill())
            .FontSize(GuiLength.Vh(2.2f));
        var resRow = BuildSettingRow(ctx, "Resolution",
            ctx.Factory.Button("<", c => { if (c.TryGetService(out GameGuiSession s)) CycleResolution(s.Data.AppConfig, -1); }).Size(GuiLength.Px(46f), GuiLength.Px(32f)),
            _resolutionLabel,
            ctx.Factory.Button(">", c => { if (c.TryGetService(out GameGuiSession s)) CycleResolution(s.Data.AppConfig, 1); }).Size(GuiLength.Px(46f), GuiLength.Px(32f)));

        // Global Pause + Debug Hitbox row
        var pauseBtn = ctx.Factory.Button("Pause: EQUAL", c =>
        {
            if (!c.TryGetService(out GameGuiSession s)) return;
            _rebindModal.BeginRebind("Pause Key", key =>
            {
                s.Data.AppConfig.Controls.Pause = key;
                AppConfig.Save("config.json", s.Data.AppConfig);
            });
        }).Size(GuiLength.Fill(), GuiLength.Px(34f));
        _keybindButtons.Add((pauseBtn, cfg => $"Pause: {FormatKey(cfg.Controls.Pause)}"));

        _debugHitboxToggle = ctx.Factory.ToggleSwitch("Debug Hitboxes", Character.ShowDebugBoxes, (_, val) =>
        {
            Character.ShowDebugBoxes = val;
        }).Width(GuiLength.Px(210f)).Height(GuiLength.Px(34f));

        var pauseRow = BuildSettingRow(ctx, "Global Pause", pauseBtn, _debugHitboxToggle);
        card.AddRange(volRow, diffRow, fpsRow, resRow, pauseRow);

        // Player Controls Grids
        var controlsRow = ctx.Factory.Row()
            .Gap(20f)
            .Height(GuiLength.Fill());

        controlsRow.AddChild(BuildPlayerControlsColumn(ctx, isP1: true));
        controlsRow.AddChild(BuildPlayerControlsColumn(ctx, isP1: false));

        var footer = ctx.Factory.Row()
            .Justify(GuiJustify.Center)
            .Height(GuiLength.Vh(7f));
        footer.AddChild(ctx.Factory.Button("BACK", _ =>
        {
            _rebindModal.Cancel();
            GameState.SetState(GameState.PreviousState);
        }).Size(GuiLength.Vw(24f), GuiLength.Fill()).Accent(0.45f, 0.78f, 1.0f));

        AddRange(title, card, controlsRow, footer);
    }

    private GuiContainer BuildSettingRow(GuiContext ctx, string label, params GuiElement[] controls)
    {
        var row = ctx.Factory.Row()
            .Gap(10f)
            .Align(GuiAlign.Center)
            .Height(GuiLength.Px(36f));

        var lbl = ctx.Factory.Label(label)
            .Width(GuiLength.Pct(28f))
            .TextColor(ctx.Theme.MutedText)
            .FontSize(GuiLength.Vh(2.2f));
        row.AddChild(lbl);

        var right = ctx.Factory.Row().Gap(8f).Align(GuiAlign.Center).Width(GuiLength.Fill());
        right.AddRange(controls);
        row.AddChild(right);
        return row;
    }

    private GuiContainer BuildPlayerControlsColumn(GuiContext ctx, bool isP1)
    {
        string prefix = isP1 ? "P1" : "P2";
        var panel = ctx.Factory.Panel()
            .Width(GuiLength.Fill())
            .Padding(12f)
            .Gap(8f)
            .Accent(isP1 ? new Color(75, 175, 255, 255) : new Color(255, 95, 105, 255));

        panel.AddChild(ctx.Factory.Label($"PLAYER {(isP1 ? 1 : 2)} CONTROLS (Click to Rebind)")
            .TextColor(isP1 ? Color.SKYBLUE : new Color(255, 130, 130, 255))
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.1f))
            .Height(GuiLength.Px(26f)));

        var grid = ctx.Factory.Grid(columns: 2, rows: 4, gap: 6f)
            .Height(GuiLength.Fill());

        (string name, string shortLabel, Func<PlayerControls, KeyboardKey> getter, Action<PlayerControls, KeyboardKey> setter)[] bindings =
        {
            ("Left",      "Left",   c => c.Left,      (c, k) => c.Left = k),
            ("Right",     "Right",  c => c.Right,     (c, k) => c.Right = k),
            ("Jump",      "Jump",   c => c.Jump,      (c, k) => c.Jump = k),
            ("Crouch",    "Crouch", c => c.Crouch,    (c, k) => c.Crouch = k),
            ("KeyTop",    "Top",    c => c.KeyTop,    (c, k) => c.KeyTop = k),
            ("KeyBottom", "Bot",    c => c.KeyBottom, (c, k) => c.KeyBottom = k),
            ("KeyLeft",   "L-Atk",  c => c.KeyLeft,   (c, k) => c.KeyLeft = k),
            ("KeyRight",  "R-Atk",  c => c.KeyRight,  (c, k) => c.KeyRight = k),
        };

        for (int i = 0; i < bindings.Length; i++)
        {
            var (name, shortLabel, getter, setter) = bindings[i];
            GuiButton bindBtn = ctx.Factory.Button($"{prefix} {name}", c =>
            {
                if (!c.TryGetService(out GameGuiSession s)) return;
                _rebindModal.BeginRebind($"{prefix} {name}", key =>
                {
                    PlayerControls ctrl = isP1 ? s.Data.AppConfig.Controls.P1 : s.Data.AppConfig.Controls.P2;
                    setter(ctrl, key);
                    AppConfig.Save("config.json", s.Data.AppConfig);
                });
            }).FontSize(GuiLength.Vh(1.9f));

            grid.AddChild(bindBtn);
            _keybindButtons.Add((bindBtn, cfg =>
            {
                PlayerControls ctrl = isP1 ? cfg.Controls.P1 : cfg.Controls.P2;
                return $"{shortLabel}: {FormatKey(getter(ctrl))}";
            }));
        }

        panel.AddChild(grid);
        return panel;
    }

    private static void ApplyVolume(GameGuiSession session, int volume)
    {
        var cfg = session.Data.AppConfig;
        cfg.Sound.Volume = Math.Clamp(volume, 0, 100);
        SoundHandler? activeSound = session.Data.SoundHandler ?? session.Services.Sound;
        if (activeSound != null) activeSound.Volume = cfg.Sound.Volume / 100f;
        activeSound?.PlayEx(null, "ui_click", "sfx_world", pitch: 0.90f + (cfg.Sound.Volume / 200f), volumeMult: 0.65f);
        AppConfig.Save("config.json", cfg);
    }

    private static void CycleResolution(AppConfig cfg, int dir)
    {
        int idx = 0;
        for (int i = 0; i < Resolutions.Length; i++)
        {
            if (Resolutions[i].W == cfg.Display.ScreenWidth && Resolutions[i].H == cfg.Display.ScreenHeight)
            {
                idx = i;
                break;
            }
        }
        idx = (idx + dir + Resolutions.Length) % Resolutions.Length;
        cfg.Display.ScreenWidth = Resolutions[idx].W;
        cfg.Display.ScreenHeight = Resolutions[idx].H;
        Raylib.SetWindowSize(cfg.Display.ScreenWidth, cfg.Display.ScreenHeight);
        AppConfig.Save("config.json", cfg);
    }

    private static string FormatKey(KeyboardKey key)
    {
        string s = key.ToString();
        return s.StartsWith("KEY_", StringComparison.OrdinalIgnoreCase) ? s[4..] : s;
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (ctx.TryGetService(out GameGuiSession session))
        {
            AppConfig cfg = session.Data.AppConfig;
            _syncingFromConfig = true;
            _volumeSlider.Value = cfg.Sound.Volume;
            _volumeLabel.Text = $"{cfg.Sound.Volume}%";
            _difficultyRadio.Select(cfg.AIDifficulty switch
            {
                AIDifficulty.Easy => 0,
                AIDifficulty.Hard => 2,
                _                 => 1
            }, ctx: null, fireEvent: false);

            int fpsIdx = Array.IndexOf(FpsOptions, cfg.Display.TargetFps);
            _fpsRadio.Select(fpsIdx >= 0 ? fpsIdx : 0, ctx: null, fireEvent: false);
            _resolutionLabel.Text = $"{cfg.Display.ScreenWidth}x{cfg.Display.ScreenHeight}";
            _debugHitboxToggle.Value = Character.ShowDebugBoxes;
            _syncingFromConfig = false;

            for (int i = 0; i < _keybindButtons.Count; i++)
                _keybindButtons[i].Button.Text = _keybindButtons[i].Label(cfg);
        }

        base.OnUpdate(ctx);
    }
}
