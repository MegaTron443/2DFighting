using System;
using System.Collections.Generic;
using Raylib_cs;

public static class SettingsMenu
{
    private static readonly List<Button> _buttons = new();
    private static readonly List<(Button Button, Func<AppConfig, string> LabelProvider)> _keybindButtons = new();
    private static Action<KeyboardKey>? _pendingRebindSetter = null;
    private static string _pendingRebindLabel = "";

    private static readonly (int w, int h)[] Resolutions =
    {
        (800, 600),
        (1024, 768),
        (1280, 720),
        (1600, 900),
        (1920, 1080)
    };

    private static readonly int[] FpsOptions = { 60, 120, 144, 240 };

    public static bool IsWaitingForKey => _pendingRebindSetter != null;

    public static void Initialize()
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Dispose();
        }
        _buttons.Clear();
        _keybindButtons.Clear();
        _pendingRebindSetter = null;

        _buttons.Add(Button.Create("-").WithSize(0.05f, 0.055f).At(0.56f, 0.17f).Action(ctx =>
        {
            var cfg = ctx.Data.AppConfig;
            cfg.Sound.Volume = Math.Clamp(cfg.Sound.Volume - 10, 0, 100);
            SoundHandler? activeSound = ctx.Data.SoundHandler ?? ctx.Data.Services?.Sound;
            if (activeSound != null)
                activeSound.Volume = cfg.Sound.Volume / 100f;
            activeSound?.PlayEx(null, "ui_click", "sfx_world", pitch: 0.90f + (cfg.Sound.Volume / 200f), volumeMult: 0.65f);
            AppConfig.Save("config.json", cfg);
        }));

        _buttons.Add(Button.Create("+").WithSize(0.05f, 0.055f).At(0.76f, 0.17f).Action(ctx =>
        {
            var cfg = ctx.Data.AppConfig;
            cfg.Sound.Volume = Math.Clamp(cfg.Sound.Volume + 10, 0, 100);
            SoundHandler? activeSound = ctx.Data.SoundHandler ?? ctx.Data.Services?.Sound;
            if (activeSound != null)
                activeSound.Volume = cfg.Sound.Volume / 100f;
            activeSound?.PlayEx(null, "ui_click", "sfx_world", pitch: 0.90f + (cfg.Sound.Volume / 200f), volumeMult: 0.65f);
            AppConfig.Save("config.json", cfg);
        }));

        _buttons.Add(Button.Create("<").WithSize(0.05f, 0.055f).At(0.56f, 0.24f).Action(ctx =>
        {
            var cfg = ctx.Data.AppConfig;
            cfg.AIDifficulty = cfg.AIDifficulty switch
            {
                AIDifficulty.Hard   => AIDifficulty.Medium,
                AIDifficulty.Medium => AIDifficulty.Easy,
                _                   => AIDifficulty.Hard
            };
            AppConfig.Save("config.json", cfg);
        }));

        _buttons.Add(Button.Create(">").WithSize(0.05f, 0.055f).At(0.76f, 0.24f).Action(ctx =>
        {
            var cfg = ctx.Data.AppConfig;
            cfg.AIDifficulty = cfg.AIDifficulty switch
            {
                AIDifficulty.Easy   => AIDifficulty.Medium,
                AIDifficulty.Medium => AIDifficulty.Hard,
                _                   => AIDifficulty.Easy
            };
            AppConfig.Save("config.json", cfg);
        }));

        _buttons.Add(Button.Create("<").WithSize(0.05f, 0.055f).At(0.56f, 0.31f).Action(ctx =>
        {
            CycleFps(ctx.Data.AppConfig, -1);
        }));

        _buttons.Add(Button.Create(">").WithSize(0.05f, 0.055f).At(0.76f, 0.31f).Action(ctx =>
        {
            CycleFps(ctx.Data.AppConfig, 1);
        }));

        _buttons.Add(Button.Create("<").WithSize(0.05f, 0.055f).At(0.56f, 0.38f).Action(ctx =>
        {
            CycleResolution(ctx.Data.AppConfig, -1);
        }));

        _buttons.Add(Button.Create(">").WithSize(0.05f, 0.055f).At(0.76f, 0.38f).Action(ctx =>
        {
            CycleResolution(ctx.Data.AppConfig, 1);
        }));

        Button pauseButton = Button.Create("Rebind Pause")
            .WithSize(0.25f, 0.05f)
            .At(0.66f, 0.45f)
            .Action(ctx =>
            {
                StartRebind("Pause Key", key =>
                {
                    ctx.Data.AppConfig.Controls.Pause = key;
                    AppConfig.Save("config.json", ctx.Data.AppConfig);
                });
            });
        _buttons.Add(pauseButton);
        _keybindButtons.Add((pauseButton, cfg => $"Pause: {FormatKey(cfg.Controls.Pause)}"));

        BuildPlayerControlButtons(isP1: true, xCenterPct: 0.28f, startYPct: 0.56f);

        BuildPlayerControlButtons(isP1: false, xCenterPct: 0.72f, startYPct: 0.56f);

        _buttons.Add(
            Button.Create("BACK")
                .WithSize(0.24f, 0.065f)
                .At(0.50f, 0.92f)
                .Action(_ =>
                {
                    _pendingRebindSetter = null;
                    GameState.SetState(GameState.PreviousState);
                })
        );
    }

    private static void BuildPlayerControlButtons(bool isP1, float xCenterPct, float startYPct)
    {
        string prefix = isP1 ? "P1" : "P2";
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
            int col = i % 2;
            int row = i / 2;
            float btnX = (xCenterPct - 0.105f) + (col * 0.21f);
            float btnY = startYPct + (row * 0.068f);

            var (name, shortLabel, getter, setter) = bindings[i];
            Button bindButton = Button.Create($"{prefix} {name}")
                .WithSize(0.195f, 0.055f)
                .At(btnX, btnY)
                .Action(ctx =>
                {
                    StartRebind($"{prefix} {name}", key =>
                    {
                        PlayerControls controls = isP1 ? ctx.Data.AppConfig.Controls.P1 : ctx.Data.AppConfig.Controls.P2;
                        setter(controls, key);
                        AppConfig.Save("config.json", ctx.Data.AppConfig);
                    });
                });

            _buttons.Add(bindButton);
            _keybindButtons.Add((bindButton, cfg =>
            {
                PlayerControls controls = isP1 ? cfg.Controls.P1 : cfg.Controls.P2;
                return $"{shortLabel}: {FormatKey(getter(controls))}";
            }));
        }
    }

    private static void StartRebind(string label, Action<KeyboardKey> setter)
    {
        _pendingRebindLabel = label;
        _pendingRebindSetter = setter;
    }

    private static void CycleFps(AppConfig cfg, int dir)
    {
        int idx = Array.IndexOf(FpsOptions, cfg.Display.TargetFps);
        if (idx < 0) idx = 0;
        idx = (idx + dir + FpsOptions.Length) % FpsOptions.Length;

        cfg.Display.TargetFps = FpsOptions[idx];
        Raylib.SetTargetFPS(cfg.Display.TargetFps);
        AppConfig.Save("config.json", cfg);
    }

    private static void CycleResolution(AppConfig cfg, int dir)
    {
        int idx = 0;
        for (int i = 0; i < Resolutions.Length; i++)
        {
            if (Resolutions[i].w == cfg.Display.ScreenWidth && Resolutions[i].h == cfg.Display.ScreenHeight)
            {
                idx = i;
                break;
            }
        }

        idx = (idx + dir + Resolutions.Length) % Resolutions.Length;
        cfg.Display.ScreenWidth = Resolutions[idx].w;
        cfg.Display.ScreenHeight = Resolutions[idx].h;

        Raylib.SetWindowSize(cfg.Display.ScreenWidth, cfg.Display.ScreenHeight);
        AppConfig.Save("config.json", cfg);
    }

    public static void Update(ButtonContext context)
    {
        if (_pendingRebindSetter != null)
        {
            UIInput.ConsumeClick();

            if (Raylib.IsKeyPressed(KeyboardKey.KEY_ESCAPE))
            {
                _pendingRebindSetter = null;
                _pendingRebindLabel = "";
                return;
            }

            int keyInt = Raylib.GetKeyPressed();
            if (keyInt > 0)
            {
                _pendingRebindSetter((KeyboardKey)keyInt);
                _pendingRebindSetter = null;
                _pendingRebindLabel = "";
                SyncKeybindButtonLabels(context.Data.AppConfig);
            }
            return;
        }

        SyncKeybindButtonLabels(context.Data.AppConfig);

        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Update(context);
        }
    }

    private static void SyncKeybindButtonLabels(AppConfig cfg)
    {
        for (int i = 0; i < _keybindButtons.Count; i++)
        {
            var (button, labelProvider) = _keybindButtons[i];
            button.Text = labelProvider(cfg);
        }
    }

    private static string FormatKey(KeyboardKey key)
    {
        string s = key.ToString();
        return s.StartsWith("KEY_", StringComparison.OrdinalIgnoreCase) ? s[4..] : s;
    }

    public static void Draw(GameData data)
    {
        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();
        var cfg = data.AppConfig;

        int titleSize = Math.Max(18, (int)(sh * 0.045f));
        int labelSize = Math.Max(14, (int)(sh * 0.026f));
        int sectionSize = Math.Max(14, (int)(sh * 0.028f));

        string title = "SETTINGS";
        int titleW = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (sw - titleW) / 2, (int)(sh * 0.05f), titleSize, Color.BLACK);

        DrawRow(sw, sh, 0.17f, labelSize, "Sound Volume:", $"{cfg.Sound.Volume}%");
        DrawRow(sw, sh, 0.24f, labelSize, "AI Difficulty:", cfg.AIDifficulty.ToString());
        DrawRow(sw, sh, 0.31f, labelSize, "Target FPS:", $"{cfg.Display.TargetFps} FPS");
        DrawRow(sw, sh, 0.38f, labelSize, "Resolution:", $"{cfg.Display.ScreenWidth}x{cfg.Display.ScreenHeight}");
        DrawRow(sw, sh, 0.45f, labelSize, "Global Pause:", "");

        Raylib.DrawText("PLAYER 1 CONTROLS (Click to Rebind)", (int)(sw * 0.08f), (int)(sh * 0.50f), sectionSize, Color.DARKBLUE);
        Raylib.DrawText("PLAYER 2 CONTROLS (Click to Rebind)", (int)(sw * 0.52f), (int)(sh * 0.50f), sectionSize, Color.MAROON);

        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Draw();
        }

        if (_pendingRebindSetter != null)
        {
            Raylib.DrawRectangle(0, 0, sw, sh, new Color(0, 0, 0, 185));
            Rectangle modal = UIRenderer.GetPctRect(0.20f, 0.38f, 0.60f, 0.22f);
            Raylib.DrawRectangleRec(modal, new Color(35, 35, 35, 250));
            Raylib.DrawRectangleLinesEx(modal, 3f, Color.GOLD);

            string prompt = $"PRESS ANY KEY FOR [{_pendingRebindLabel.ToUpper()}]";
            string cancelHint = "(Press ESC to cancel)";

            int pw = Raylib.MeasureText(prompt, sectionSize);
            int cw = Raylib.MeasureText(cancelHint, labelSize);

            Raylib.DrawText(prompt, (sw - pw) / 2, (int)(sh * 0.45f), sectionSize, Color.GOLD);
            Raylib.DrawText(cancelHint, (sw - cw) / 2, (int)(sh * 0.52f), labelSize, Color.LIGHTGRAY);
        }
    }

    private static void DrawRow(int sw, int sh, float yPct, int fontSize, string label, string valueText)
    {
        int y = (int)(sh * yPct) - (fontSize / 2);
        Raylib.DrawText(label, (int)(sw * 0.22f), y, fontSize, Color.DARKGRAY);

        if (!string.IsNullOrEmpty(valueText))
        {
            int valW = Raylib.MeasureText(valueText, fontSize);
            int centerValX = (int)(sw * 0.66f) - (valW / 2);
            Raylib.DrawText(valueText, centerValX, y, fontSize, Color.BLACK);
        }
    }
}