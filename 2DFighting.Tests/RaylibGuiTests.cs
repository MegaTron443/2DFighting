using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

public static class RaylibGuiTests
{
    public static int RunAll()
    {
        var tests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("Layout_HtmlUnitsFlexGridStackAndAbsoluteAnchor", Test1_LayoutEngine),
            ("ScreenManager_ZOrderClickToFocusAndModalBlocking", Test2_ScreenManagerZOrderAndFocus),
            ("DraggableHeader_MovesWindowClampsAndFocuses", Test3_DraggableHeader),
            ("Widgets_ButtonBoolRadioSliderAndProgressBar", Test4_InteractiveWidgets),
            ("InputBox_FocusTypingFiltersNavigationAndSubmit", Test5_InputBox),
            ("ScrollWidgets_TextAndAreaScrolling", Test6_ScrollWidgets),
            ("HoverIsolation_CloseShaderAndScreenFocus", Test7_HoverIsolationCloseShaderAndScreenFocus),
            ("Architecture_StandaloneLineLimitsAndShaders", Test8_ArchitectureAndShaders),
            ("ScissorStack_PreventsTextLeak", RaylibGuiWidgetTests.Test9_ScissorStackPreventsTextLeak),
            ("Header_CollapseOptionalCloseAndResize", RaylibGuiWidgetTests.Test10_HeaderCollapseOptionalCloseAndResize),
            ("Dropdown_SelectionAndOverlay", RaylibGuiWidgetTests.Test11_DropdownSelectionAndOverlay),
        };

        int failed = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                var (passed, details) = run();
                if (passed) Console.WriteLine($"[PASS] {name}: {details}");
                else { failed++; Console.WriteLine($"[FAIL] {name}: {details}"); }
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"[FAIL] {name}: Exception: {ex}");
            }
        }

        Console.WriteLine($"\nSummary: {tests.Length - failed}/{tests.Length} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private static void FailIf(List<string> errors, bool condition, string msg)
    {
        if (condition) errors.Add(msg);
    }

    private static bool Approx(float a, float b, float eps = 1.5f) => MathF.Abs(a - b) <= eps;

    private static GuiContext CreateHeadless(float vw = 1000f, float vh = 600f)
    {
        var ctx = new GuiContext(isHeadless: true);
        ctx.BeginFrame(1f / 60f, vw, vh);
        return ctx;
    }

    private static (bool, string) Test1_LayoutEngine()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(1000f, 600f);

        // Column + FlexGrow
        var col = ctx.Factory.Column().Padding(10f).Gap(10f);
        var top = ctx.Factory.Panel().Height(GuiLength.Px(80f));
        var mid = ctx.Factory.Panel().Height(GuiLength.Fill(1f));
        var bot = ctx.Factory.Panel().Height(GuiLength.Fill(2f));
        col.AddRange(top, mid, bot);
        GuiLayoutEngine.ComputeLayout(col, new Rectangle(0f, 0f, 1000f, 600f), ctx);

        // Available height = 600 - 20(pad) - 20(gaps) = 560; remaining after 80 = 480 -> mid=160, bot=320
        FailIf(errors, !Approx(top.ResolvedRect.height, 80f), $"top height={top.ResolvedRect.height}");
        FailIf(errors, !Approx(mid.ResolvedRect.height, 160f), $"mid height={mid.ResolvedRect.height}");
        FailIf(errors, !Approx(bot.ResolvedRect.height, 320f), $"bot height={bot.ResolvedRect.height}");

        // Grid 2x2
        var grid = ctx.Factory.Grid(2, 2, gap: 10f);
        var cells = new[] { ctx.Factory.Panel(), ctx.Factory.Panel(), ctx.Factory.Panel(), ctx.Factory.Panel() };
        grid.AddRange(cells);
        GuiLayoutEngine.ComputeLayout(grid, new Rectangle(0f, 0f, 210f, 110f), ctx);
        FailIf(errors, !Approx(cells[0].ResolvedRect.width, 100f), $"grid cell0 w={cells[0].ResolvedRect.width}");
        FailIf(errors, !Approx(cells[1].ResolvedRect.x, 110f), $"grid cell1 x={cells[1].ResolvedRect.x}");
        FailIf(errors, !Approx(cells[2].ResolvedRect.y, 60f), $"grid cell2 y={cells[2].ResolvedRect.y}");

        // Absolute + Center anchor
        var absRoot = ctx.Factory.Stack();
        var centered = ctx.Factory.Panel()
            .Absolute(left: GuiLength.Pct(50f), top: GuiLength.Pct(50f))
            .Anchor(GuiAnchor.Center)
            .Size(GuiLength.Vw(20f), GuiLength.Vh(10f));
        absRoot.AddChild(centered);
        GuiLayoutEngine.ComputeLayout(absRoot, new Rectangle(0f, 0f, 1000f, 600f), ctx);
        FailIf(errors, !Approx(centered.ResolvedRect.x, 400f), $"centered x={centered.ResolvedRect.x}");
        FailIf(errors, !Approx(centered.ResolvedRect.y, 270f), $"centered y={centered.ResolvedRect.y}");
        FailIf(errors, !Approx(centered.ResolvedRect.width, 200f), $"centered w={centered.ResolvedRect.width}");
        FailIf(errors, !Approx(centered.ResolvedRect.height, 60f), $"centered h={centered.ResolvedRect.height}");

        return (errors.Count == 0, errors.Count == 0 ? "Verified flex Fill, Grid 2x2, Vw/Vh, and Absolute+Center anchor" : string.Join(" | ", errors));
    }

    private static (bool, string) Test2_ScreenManagerZOrderAndFocus()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(1000f, 600f);

        int events = 0;
        bool backBlurred = false;
        bool frontFocused = false;

        var winA = ctx.Factory.Screen("winA", zIndex: 1).AsWindow(new Rectangle(100f, 100f, 240f, 200f));
        var winB = ctx.Factory.Screen("winB", zIndex: 2).AsWindow(new Rectangle(160f, 120f, 240f, 200f));
        winB.FocusCallback = _ => frontFocused = true;
        winB.BlurCallback = _ => backBlurred = true;
        var btnA = ctx.Factory.Button("A", _ => events += 1).Size(GuiLength.Fill(), GuiLength.Fill());
        var btnB = ctx.Factory.Button("B", _ => events += 10).Size(GuiLength.Fill(), GuiLength.Fill());
        winA.Add(btnA);
        winB.Add(btnB);

        ctx.Screens.Register(winA);
        ctx.Screens.Register(winB);

        // Click overlapping area -> hits winB (higher Z), focuses winB, fires btnB only.
        ctx.Input.BeginFrame(new Vector2(200f, 160f), leftPressed: true, leftDown: true, leftReleased: false);
        ctx.Update();
        FailIf(errors, ctx.Screens.FocusedScreen != winB, $"Expected winB focused, got {ctx.Screens.FocusedScreen?.Id}");
        FailIf(errors, !frontFocused, "winB FocusCallback did not fire.");
        FailIf(errors, events != 10, $"Expected events=10 (btnB only), got {events}");

        // Click exposed area of winA -> focuses winA, brings winA above winB, blurs winB.
        ctx.Input.BeginFrame(new Vector2(120f, 160f), leftPressed: true, leftDown: true, leftReleased: false);
        ctx.Update();
        FailIf(errors, ctx.Screens.FocusedScreen != winA, $"Expected winA focused, got {ctx.Screens.FocusedScreen?.Id}");
        FailIf(errors, !backBlurred, "winB BlurCallback did not fire.");
        FailIf(errors, ctx.Screens.GetSortedScreens(descending: true)[0] != winA, "winA was not raised to top.");
        FailIf(errors, events != 11, $"Expected events=11, got {events}");

        // Modal blocks clicks to lower windows
        var modal = ctx.Factory.Screen("modal", zIndex: 50).Modal(true);
        ctx.Screens.Register(modal);
        ctx.Input.BeginFrame(new Vector2(120f, 160f), leftPressed: true, leftDown: true, leftReleased: false);
        ctx.Update();
        FailIf(errors, events != 11, $"Modal failed to block click beneath it (events={events}).");

        return (errors.Count == 0, errors.Count == 0 ? "Verified Z-order, click-to-focus raise, blur/focus hooks, and modal blocking" : string.Join(" | ", errors));
    }

    private static (bool, string) Test3_DraggableHeader()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(800f, 600f);

        bool closed = false;
        var (win, header, _) = ctx.Factory.Window("drag", "TITLE", GuiLength.Px(300f), GuiLength.Px(200f), zIndex: 10, onClose: _ => closed = true);
        win.WindowRect = new Rectangle(100f, 100f, 300f, 200f);
        ctx.Screens.Register(win);

        // Press header at (150, 120), drag to (350, 260) -> delta (+200, +140)
        ctx.Input.BeginFrame(new Vector2(150f, 120f), true, true, false);
        ctx.Update();
        FailIf(errors, !header.IsDragging, "Header did not start dragging.");

        ctx.Input.BeginFrame(new Vector2(350f, 260f), false, true, false);
        ctx.Update();
        FailIf(errors, !Approx(win.WindowRect.x, 300f) || !Approx(win.WindowRect.y, 240f), $"Unexpected WindowRect ({win.WindowRect.x}, {win.WindowRect.y}).");

        // Drag far out of bounds -> clamped to viewport (max x=500, max y=400)
        ctx.Input.BeginFrame(new Vector2(1500f, 1200f), false, true, false);
        ctx.Update();
        FailIf(errors, !Approx(win.WindowRect.x, 500f) || !Approx(win.WindowRect.y, 400f), $"Clamp failed ({win.WindowRect.x}, {win.WindowRect.y}).");

        // Release and click close button
        ctx.Input.BeginFrame(new Vector2(500f, 400f), false, false, true);
        ctx.Update();
        FailIf(errors, header.IsDragging, "Header remained dragging after release.");

        ctx.Input.BeginFrame(new Vector2(win.WindowRect.x + win.WindowRect.width - 20f, win.WindowRect.y + 20f), true, true, false);
        ctx.Update();
        FailIf(errors, !closed, "Close button callback did not fire.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified dragging, viewport clamping, release, and close button" : string.Join(" | ", errors));
    }

    private static (bool, string) Test4_InteractiveWidgets()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(800f, 600f);

        bool boolVal = false;
        int radioIdx = -1;
        float sliderVal = 0f;

        var screen = ctx.Factory.Screen("widgets");
        var toggle = ctx.Factory.BoolButton("FX", false, GuiBoolStyle.Checkbox, (_, v) => boolVal = v).Size(GuiLength.Px(160f), GuiLength.Px(32f));
        var radio = ctx.Factory.RadioGroup(new[] { "A", "B", "C" }, 0, GuiRadioStyle.TabButton, GuiDisplay.Row, (_, idx, _) => radioIdx = idx).Size(GuiLength.Px(300f), GuiLength.Px(36f));
        var slider = ctx.Factory.Slider(0f, 100f, 20f, (_, v) => sliderVal = v).Size(GuiLength.Px(260f), GuiLength.Px(30f));
        slider.Step = 10f;
        var bar = ctx.Factory.ProgressBar(0.65f).Size(GuiLength.Px(200f), GuiLength.Px(20f));
        screen.AddRange(toggle, radio, slider, bar);
        ctx.Screens.Register(screen);

        ctx.Input.BeginFrame(new Vector2(10f, 10f), false, false, false);
        ctx.Update();

        // Click checkbox
        ctx.Input.BeginFrame(new Vector2(toggle.ResolvedRect.x + 20f, toggle.ResolvedRect.y + 16f), true, true, false);
        ctx.Update();
        FailIf(errors, !boolVal || !toggle.Value, "BoolButton did not toggle true.");

        // Click radio button "C" (index 2)
        var radioC = radio.Buttons[2].ResolvedRect;
        ctx.Input.BeginFrame(new Vector2(radioC.x + radioC.width * 0.5f, radioC.y + radioC.height * 0.5f), true, true, false);
        ctx.Update();
        FailIf(errors, radioIdx != 2 || radio.SelectedValue != "C", $"RadioGroup expected C/2, got {radio.SelectedValue}/{radioIdx}.");

        // Drag slider to far right -> snaps to 100
        var sr = slider.ResolvedRect;
        ctx.Input.BeginFrame(new Vector2(sr.x + 100f, sr.y + sr.height * 0.5f), true, true, false);
        ctx.Update();
        ctx.Input.BeginFrame(new Vector2(sr.x + sr.width, sr.y + sr.height * 0.5f), false, true, false);
        ctx.Update();
        FailIf(errors, !Approx(sliderVal, 100f, 0.1f), $"Slider expected 100, got {sliderVal}.");
        FailIf(errors, !Approx(bar.Value, 0.65f, 0.01f), $"ProgressBar expected 0.65, got {bar.Value}.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified BoolButton, RadioGroup, Slider stepping, and ProgressBar" : string.Join(" | ", errors));
    }

    private static (bool, string) Test5_InputBox()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(800f, 600f);

        string submitted = "";
        var screen = ctx.Factory.Screen("input_test");
        var box = ctx.Factory.InputBox("Name", "", null).Size(GuiLength.Px(220f), GuiLength.Px(34f));
        box.OnSubmit = (_, txt) => submitted = txt;
        var numBox = ctx.Factory.InputBox("Num", "", null).Size(GuiLength.Px(120f), GuiLength.Px(34f));
        numBox.Filter = GuiInputFilter.Numeric;
        screen.AddRange(box, numBox);
        ctx.Screens.Register(screen);

        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();

        // Click to focus box and type "ab1"
        ctx.Input.BeginFrame(new Vector2(40f, 16f), true, true, false, typedChars: "ab1");
        ctx.Update();
        FailIf(errors, !box.IsFocused, "InputBox failed to gain focus on click.");
        FailIf(errors, box.Text != "ab1", $"Expected 'ab1', got '{box.Text}'.");

        // Backspace removes '1' -> "ab", then Left -> caret=1, type 'X' -> "aXb"
        ctx.Input.BeginFrame(new Vector2(40f, 16f), false, false, false, pressedKeys: new[] { KeyboardKey.KEY_BACKSPACE, KeyboardKey.KEY_LEFT });
        ctx.Update();
        ctx.Input.BeginFrame(new Vector2(40f, 16f), false, false, false, typedChars: "X", pressedKeys: new[] { KeyboardKey.KEY_ENTER });
        ctx.Update();
        FailIf(errors, box.Text != "aXb" || submitted != "aXb", $"Expected 'aXb', got text='{box.Text}' submitted='{submitted}'.");

        // Numeric filter rejects letters
        ctx.Input.BeginFrame(new Vector2(numBox.ResolvedRect.x + 20f, numBox.ResolvedRect.y + 16f), true, true, false, typedChars: "a4b2");
        ctx.Update();
        FailIf(errors, numBox.Text != "42", $"Numeric filter expected '42', got '{numBox.Text}'.");
        FailIf(errors, !numBox.IsFocused, "numBox should be focused before hiding screen.");

        // Hiding the screen owning a focused InputBox clears element focus
        ctx.Screens.SetVisible(screen, false, ctx, focus: false);
        FailIf(errors, numBox.IsFocused || ctx.Input.FocusedElement != null, "Hiding screen did not clear focused InputBox.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified focus, typing, backspace, caret left, submit, numeric filter, and hide-clears-focus" : string.Join(" | ", errors));
    }

    private static (bool, string) Test6_ScrollWidgets()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(800f, 600f);

        var screen = ctx.Factory.Screen("scroll");
        var scrollText = ctx.Factory.ScrollText("INFO", string.Join("\n", new string[40])).Size(GuiLength.Px(260f), GuiLength.Px(120f));
        scrollText.Text = string.Join(" ", System.Linq.Enumerable.Repeat("Word", 120));
        var area = ctx.Factory.ScrollArea().Size(GuiLength.Px(260f), GuiLength.Px(100f));
        for (int i = 0; i < 10; i++)
            area.AddChild(ctx.Factory.Button($"Item {i}").Height(GuiLength.Px(30f)));
        screen.AddRange(scrollText, area);
        ctx.Screens.Register(screen);

        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();

        FailIf(errors, area.MaxScroll <= 0f, $"Expected positive MaxScroll on GuiScrollArea, got {area.MaxScroll}.");
        ctx.Input.BeginFrame(new Vector2(area.ResolvedRect.x + 40f, area.ResolvedRect.y + 40f), false, false, false, wheel: -1f);
        ctx.Update();
        FailIf(errors, area.ScrollOffset <= 0f, "GuiScrollArea did not scroll on mouse wheel.");

        ctx.Input.BeginFrame(new Vector2(scrollText.ResolvedRect.x + 40f, scrollText.ResolvedRect.y + 40f), false, false, false, wheel: -1f);
        ctx.Update();
        FailIf(errors, scrollText.ScrollOffset <= 0f, "GuiScrollText did not scroll on mouse wheel.");

        // A GuiScrollArea under a modal must not unblock pointer clicks for widgets beneath it
        bool leakedClick = false;
        var underBtn = ctx.Factory.Button("Behind", _ => leakedClick = true).Size(GuiLength.Px(260f), GuiLength.Px(40f));
        screen.Add(underBtn);
        var modal = ctx.Factory.Screen("scroll_modal", zIndex: 50).Modal(true);
        ctx.Screens.Register(modal);
        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();
        ctx.Input.BeginFrame(new Vector2(underBtn.ResolvedRect.x + 20f, underBtn.ResolvedRect.y + 20f), true, true, false);
        ctx.Update();
        FailIf(errors, leakedClick, "GuiScrollArea beneath modal leaked pointer click to button behind it.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified GuiScrollArea/GuiScrollText wheel scrolling and modal pointer-block safety" : string.Join(" | ", errors));
    }

    private static (bool, string) Test7_HoverIsolationCloseShaderAndScreenFocus()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(1000f, 600f);

        // 1. Child button inside opaque panel claims hover exclusively (panel & root stay unhovered).
        var screen = ctx.Factory.Screen("hover_test", zIndex: 5);
        var panel = ctx.Factory.Panel().Absolute(left: GuiLength.Px(40f), top: GuiLength.Px(40f)).Size(GuiLength.Px(300f), GuiLength.Px(160f));
        var childBtn = ctx.Factory.Button("CLICK").Size(GuiLength.Px(160f), GuiLength.Px(44f));
        panel.AddChild(childBtn);
        screen.Add(panel);

        // Lower screen directly under opaque panel must NOT receive hover.
        var lowerScreen = ctx.Factory.Screen("lower_test", zIndex: 1);
        var lowerBtn = ctx.Factory.Button("UNDER").Absolute(left: GuiLength.Px(260f), top: GuiLength.Px(120f)).Size(GuiLength.Px(120f), GuiLength.Px(50f));
        lowerScreen.Add(lowerBtn);
        ctx.Screens.Register(lowerScreen);
        ctx.Screens.Register(screen);

        ctx.Input.BeginFrame(new Vector2(60f, 60f), false, false, false);
        ctx.Update();
        FailIf(errors, !childBtn.IsHovered || ctx.Input.HoveredElement != childBtn, "Child button should exclusively claim hover.");
        FailIf(errors, panel.IsHovered || screen.Root.IsHovered, "Hover leaked from child button to parent panel/root.");

        ctx.Input.BeginFrame(new Vector2(280f, 140f), false, false, false);
        ctx.Update();
        FailIf(errors, panel.IsHovered || lowerBtn.IsHovered, "Opaque panel should block hover without glowing itself.");

        // 2. Overlapping equal-Z siblings in Stack: topmost (later child) wins hover.
        var stack = ctx.Factory.Stack().Absolute(left: GuiLength.Px(500f), top: GuiLength.Px(40f)).Size(GuiLength.Px(180f), GuiLength.Px(60f));
        var botBtn = ctx.Factory.Button("BOT").Size(GuiLength.Fill(), GuiLength.Fill());
        var topBtn = ctx.Factory.Button("TOP").Size(GuiLength.Fill(), GuiLength.Fill());
        stack.AddRange(botBtn, topBtn);
        screen.Add(stack);
        ctx.Input.BeginFrame(new Vector2(540f, 65f), false, false, false);
        ctx.Update();
        FailIf(errors, !topBtn.IsHovered || botBtn.IsHovered, "Topmost equal-Z sibling must exclusively claim hover.");

        // 3. ScrollArea still scrolls on mouse wheel while pointer hovers a child button inside it.
        var scroll = ctx.Factory.ScrollArea().Absolute(left: GuiLength.Px(500f), top: GuiLength.Px(140f)).Size(GuiLength.Px(220f), GuiLength.Px(90f));
        for (int i = 0; i < 6; i++) scroll.AddChild(ctx.Factory.Button($"Row {i}").Height(GuiLength.Px(30f)));
        screen.Add(scroll);
        ctx.Input.BeginFrame(new Vector2(540f, 155f), false, false, false, wheel: -1f);
        ctx.Update();
        FailIf(errors, scroll.ScrollOffset <= 0f, "ScrollArea did not scroll while hovering child button.");

        // 4. Screen focus lerp & focus restoration when closing focused modal.
        var (win1, _, _) = ctx.Factory.Window("w1", "ONE", GuiLength.Px(240f), GuiLength.Px(140f), zIndex: 20);
        var (win2, _, _) = ctx.Factory.Window("w2", "TWO", GuiLength.Px(240f), GuiLength.Px(140f), zIndex: 30);
        ctx.Screens.Register(win1);
        ctx.Screens.Register(win2);
        ctx.Screens.Focus(win2, ctx);
        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();
        FailIf(errors, win2.FocusLerp <= 0f || win1.FocusLerp > 0f, $"Unexpected FocusLerp w1={win1.FocusLerp}, w2={win2.FocusLerp}.");
        ctx.Screens.Hide("w2", ctx);
        FailIf(errors, ctx.Screens.FocusedScreen != win1, "Hiding focused window did not restore focus to underlying window.");

        // 5. Built-in close button factory uses gui_close_button shader and fires OnClick.
        bool closeClicked = false;
        var closeBtn = ctx.Factory.CloseButton(_ => closeClicked = true).Absolute(left: GuiLength.Px(760f), top: GuiLength.Px(40f));
        screen.Add(closeBtn);
        ctx.Input.BeginFrame(new Vector2(773f, 53f), false, false, false);
        ctx.Update();
        ctx.Input.BeginFrame(new Vector2(773f, 53f), true, true, false);
        ctx.Update();
        FailIf(errors, closeBtn.Material?.ShaderId != GuiBuiltInShaders.CloseButtonShaderId, "CloseButton shader mismatch.");
        FailIf(errors, !closeClicked, "CloseButton OnClick did not fire.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified single-winner hover, scroll-over-child, window focus lerp/restore, and close shader" : string.Join(" | ", errors));
    }

    private static (bool, string) Test8_ArchitectureAndShaders()
    {
        var errors = new List<string>();
        FailIf(errors, !GuiBuiltInShaders.FragmentSources.ContainsKey(GuiBuiltInShaders.PanelShaderId), "Missing built-in panel shader.");
        FailIf(errors, !GuiBuiltInShaders.FragmentSources.ContainsKey(GuiBuiltInShaders.ProgressBarShaderId), "Missing built-in progress bar shader.");
        FailIf(errors, !GuiBuiltInShaders.FragmentSources.ContainsKey(GuiBuiltInShaders.CloseButtonShaderId), "Missing built-in close-button shader.");
        FailIf(errors, !GuiBuiltInShaders.FragmentSources.ContainsKey(GuiBuiltInShaders.HeaderShaderId), "Missing built-in header shader.");
        FailIf(errors, !GuiBuiltInShaders.FragmentSources.ContainsKey(GuiBuiltInShaders.CollapseButtonShaderId), "Missing built-in collapse-button shader.");

        var mat = new GuiMaterial { ShaderId = GuiBuiltInShaders.PanelShaderId }.SetColor("u_AccentColor", 255f, 128f, 0f).SetFloat("u_Hover", 0.5f);
        var clone = mat.Clone();
        FailIf(errors, !Approx(clone.Vec3Uniforms["u_AccentColor"].X, 1f, 0.01f), "Material color normalization failed.");
        FailIf(errors, !Approx(clone.FloatUniforms["u_Hover"], 0.5f, 0.01f), "Material clone float failed.");

        // Verify solution root layout checks (< 500 lines and pure general-purpose RaylibGui).
        string? dir = AppDomain.CurrentDomain.BaseDirectory;
        string? slnRoot = null;
        for (int i = 0; i < 6 && dir != null; i++)
        {
            if (File.Exists(Path.Combine(dir, "2DFighting.slnx"))) { slnRoot = dir; break; }
            dir = Directory.GetParent(dir)?.FullName;
        }

        if (slnRoot != null)
        {
            string guiDir = Path.Combine(slnRoot, "RaylibGui");
            string csproj = File.ReadAllText(Path.Combine(guiDir, "RaylibGui.csproj"));
            FailIf(errors, csproj.Contains("2DFighting", StringComparison.OrdinalIgnoreCase), "RaylibGui.csproj must not reference 2DFighting projects.");
            FailIf(errors, File.Exists(Path.Combine(guiDir, "Elements", "GuiWorldButton.cs")), "GuiWorldButton.cs must not exist in RaylibGui.");

            var scanDirs = new[] { guiDir, Path.Combine(slnRoot, "2DFighting.Engine", "Engines", "GUIHelpers") };
            int checkedFiles = 0;
            foreach (string sd in scanDirs)
            {
                foreach (string file in Directory.GetFiles(sd, "*.cs", SearchOption.AllDirectories))
                {
                    if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
                        file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
                    checkedFiles++;
                    string content = File.ReadAllText(file);
                    int lines = File.ReadAllLines(file).Length;
                    FailIf(errors, lines >= 500, $"{Path.GetFileName(file)} has {lines} lines (limit < 500).");
                    if (sd == guiDir)
                    {
                        FailIf(errors, content.Contains("Camera2D", StringComparison.Ordinal), $"{Path.GetFileName(file)} references Camera2D.");
                        FailIf(errors, content.Contains("DrawWorld", StringComparison.Ordinal), $"{Path.GetFileName(file)} references DrawWorld.");
                    }
                }
            }
            string guiEngine = Path.Combine(slnRoot, "2DFighting.Engine", "Engines", "GUIEngine.cs");
            string testFile = Path.Combine(slnRoot, "2DFighting.Tests", "RaylibGuiTests.cs");
            string widgetTestFile = Path.Combine(slnRoot, "2DFighting.Tests", "RaylibGuiWidgetTests.cs");
            FailIf(errors, File.ReadAllLines(guiEngine).Length >= 500, "GUIEngine.cs exceeds 500 lines.");
            FailIf(errors, File.ReadAllLines(testFile).Length >= 500, "RaylibGuiTests.cs exceeds 500 lines.");
            FailIf(errors, File.ReadAllLines(widgetTestFile).Length >= 500, "RaylibGuiWidgetTests.cs exceeds 500 lines.");
            return (errors.Count == 0, errors.Count == 0 ? $"Verified shaders, zero game coupling, and {checkedFiles + 3} files all < 500 lines" : string.Join(" | ", errors));
        }

        return (errors.Count == 0, errors.Count == 0 ? "Verified shaders and material clone" : string.Join(" | ", errors));
    }
}
