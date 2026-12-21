using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

public static class RaylibGuiWidgetTests
{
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

    public static (bool, string) Test9_ScissorStackPreventsTextLeak()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(1000f, 600f);

        ctx.PushScissor(new Rectangle(0f, 0f, 200f, 200f));
        FailIf(errors, ctx.ScissorDepth != 1, $"Expected depth 1, got {ctx.ScissorDepth}.");

        ctx.PushScissor(new Rectangle(50f, 150f, 180f, 100f));
        Rectangle nested = ctx.CurrentScissor;
        FailIf(errors, ctx.ScissorDepth != 2, $"Expected depth 2, got {ctx.ScissorDepth}.");
        FailIf(errors, !Approx(nested.x, 50f) || !Approx(nested.y, 150f) || !Approx(nested.width, 150f) || !Approx(nested.height, 50f),
            $"Expected intersection (50,150,150,50), got ({nested.x},{nested.y},{nested.width},{nested.height}).");

        // Pop inner scissor: outer scissor must be RESTORED rather than cleared.
        ctx.PopScissor();
        Rectangle restored = ctx.CurrentScissor;
        FailIf(errors, ctx.ScissorDepth != 1, $"Expected depth 1 after pop, got {ctx.ScissorDepth}.");
        FailIf(errors, !Approx(restored.x, 0f) || !Approx(restored.y, 0f) || !Approx(restored.width, 200f) || !Approx(restored.height, 200f),
            $"Expected restored outer (0,0,200,200), got ({restored.x},{restored.y},{restored.width},{restored.height}).");

        ctx.PopScissor();
        FailIf(errors, ctx.ScissorDepth != 0, $"Expected depth 0 after final pop, got {ctx.ScissorDepth}.");

        // Disjoint intersection produces 0x0 (never leaks a 1px sliver).
        ctx.PushScissor(new Rectangle(0f, 0f, 100f, 100f));
        ctx.PushScissor(new Rectangle(200f, 200f, 50f, 50f));
        FailIf(errors, ctx.CurrentScissor.width != 0f || ctx.CurrentScissor.height != 0f,
            $"Disjoint scissor should be 0x0, got {ctx.CurrentScissor.width}x{ctx.CurrentScissor.height}.");
        ctx.ClearScissors();
        FailIf(errors, ctx.ScissorDepth != 0, "ClearScissors did not empty scissor stack.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified nested scissor intersection, restoration, and disjoint 0x0 clip" : string.Join(" | ", errors));
    }

    public static (bool, string) Test10_HeaderCollapseOptionalCloseAndResize()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(1000f, 600f);

        var bareHeader = ctx.Factory.DraggableHeader("NoClose");
        FailIf(errors, bareHeader.ShowCloseButton, "DraggableHeader without onClose should hide close button by default.");
        FailIf(errors, !bareHeader.Style.UseShaderPanel || bareHeader.Style.CornerRadius <= 0f, "Header must default to shader panel with corner radius.");

        int bodyClicks = 0;
        var (win, header, body) = ctx.Factory.Window(
            "panel", "Panel", GuiLength.Px(300f), GuiLength.Px(240f), zIndex: 10,
            onClose: null, anchor: GuiAnchor.TopLeft, showCloseButton: false, showCollapseButton: true, resizable: true);
        win.WindowRect = new Rectangle(100f, 100f, 300f, 240f);
        var bodyBtn = ctx.Factory.Button("Inside", _ => bodyClicks++).Size(GuiLength.Fill(), GuiLength.Px(40f));
        body.Add(bodyBtn);
        ctx.Screens.Register(win);

        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();

        FailIf(errors, header.ShowCloseButton, "Window with showCloseButton=false must not show close button.");
        FailIf(errors, !header.ShowCollapseButton, "Window with showCollapseButton=true must show collapse button.");

        // Click collapse button -> collapses height & ignores body clicks.
        Rectangle cb = header.GetCollapseButtonRect();
        ctx.Input.BeginFrame(new Vector2(cb.x + cb.width * 0.5f, cb.y + cb.height * 0.5f), true, true, false);
        ctx.Update();
        FailIf(errors, !win.IsCollapsed || !header.IsCollapsed, "Collapse button click did not collapse window.");

        ctx.Input.BeginFrame(Vector2.Zero, false, false, true);
        ctx.Update();
        FailIf(errors, win.WindowRect.height >= 60f, $"Collapsed window height too tall: {win.WindowRect.height}.");

        ctx.Input.BeginFrame(new Vector2(bodyBtn.ResolvedRect.x + 20f, bodyBtn.ResolvedRect.y + 15f), true, true, false);
        ctx.Update();
        FailIf(errors, bodyClicks != 0, "Collapsed window body button should not receive clicks.");

        // Expand back -> restores original 240px height.
        cb = header.GetCollapseButtonRect();
        ctx.Input.BeginFrame(new Vector2(cb.x + cb.width * 0.5f, cb.y + cb.height * 0.5f), true, true, false);
        ctx.Update();
        ctx.Input.BeginFrame(Vector2.Zero, false, false, true);
        ctx.Update();
        FailIf(errors, win.IsCollapsed || !Approx(win.WindowRect.height, 240f), $"Expanded height expected 240, got {win.WindowRect.height}.");

        // Drag bottom-right resize handle by (+80, +60) -> (380, 300).
        Vector2 br = new(win.WindowRect.x + win.WindowRect.width - 4f, win.WindowRect.y + win.WindowRect.height - 4f);
        ctx.Input.BeginFrame(br, true, true, false);
        ctx.Update();
        FailIf(errors, !win.IsResizing, "Bottom-right corner did not initiate resize.");
        ctx.Input.BeginFrame(br + new Vector2(80f, 60f), false, true, false);
        ctx.Update();
        FailIf(errors, !Approx(win.WindowRect.width, 380f) || !Approx(win.WindowRect.height, 300f),
            $"Resized rect expected 380x300, got {win.WindowRect.width}x{win.WindowRect.height}.");

        // Drag far smaller -> clamps to MinWindowSize (180x120).
        ctx.Input.BeginFrame(br + new Vector2(-280f, -240f), false, true, false);
        ctx.Update();
        FailIf(errors, !Approx(win.WindowRect.width, win.MinWindowSize.X) || !Approx(win.WindowRect.height, win.MinWindowSize.Y),
            $"Min clamp expected {win.MinWindowSize.X}x{win.MinWindowSize.Y}, got {win.WindowRect.width}x{win.WindowRect.height}.");
        ctx.Input.BeginFrame(br, false, false, true);
        ctx.Update();

        return (errors.Count == 0, errors.Count == 0 ? "Verified optional close, shader header radius, collapse/restore, and corner resize clamping" : string.Join(" | ", errors));
    }

    public static (bool, string) Test11_DropdownSelectionAndOverlay()
    {
        var errors = new List<string>();
        using var ctx = CreateHeadless(800f, 600f);

        int changedIdx = -1;
        string changedVal = "";
        int behindClicks = 0;

        var screen = ctx.Factory.Screen("dd_screen", zIndex: 10);
        var dropdown = ctx.Factory.Dropdown(new[] { "Alpha", "Beta", "Gamma", "Delta" }, 0, (_, i, v) =>
        {
            changedIdx = i;
            changedVal = v;
        }).Absolute(left: GuiLength.Px(40f), top: GuiLength.Px(40f)).Size(GuiLength.Px(180f), GuiLength.Px(34f));

        // Underlying button directly where popup items render.
        var behind = ctx.Factory.Button("Behind", _ => behindClicks++)
            .Absolute(left: GuiLength.Px(40f), top: GuiLength.Px(82f))
            .Size(GuiLength.Px(180f), GuiLength.Px(100f));

        screen.AddRange(behind, dropdown);
        ctx.Screens.Register(screen);

        ctx.Input.BeginFrame(Vector2.Zero, false, false, false);
        ctx.Update();

        // Click dropdown to open popup.
        ctx.Input.BeginFrame(new Vector2(100f, 55f), true, true, false);
        ctx.Update();
        FailIf(errors, !dropdown.IsOpen || !ctx.HasActivePopup, "Dropdown did not open on click.");

        // Click item index 2 ("Gamma") inside popup -> selects, closes, does NOT leak to behind button.
        Rectangle popup = dropdown.GetPopupRect(ctx);
        float item2Y = popup.y + 4f + dropdown.ItemHeight * 2.5f;
        ctx.Input.BeginFrame(new Vector2(popup.x + 40f, item2Y), true, true, false);
        ctx.Update();
        FailIf(errors, dropdown.IsOpen || ctx.HasActivePopup, "Dropdown did not close after selection.");
        FailIf(errors, changedIdx != 2 || changedVal != "Gamma" || dropdown.SelectedItem != "Gamma",
            $"Expected Gamma/2, got {dropdown.SelectedItem}/{changedIdx}.");
        FailIf(errors, behindClicks != 0, $"Dropdown popup leaked click to underlying button (behindClicks={behindClicks}).");

        // Open again and click header -> toggles closed without immediately re-opening.
        ctx.Input.BeginFrame(new Vector2(100f, 55f), true, true, false);
        ctx.Update();
        FailIf(errors, !dropdown.IsOpen, "Dropdown did not re-open.");
        ctx.Input.BeginFrame(new Vector2(100f, 55f), true, true, false);
        ctx.Update();
        FailIf(errors, dropdown.IsOpen, "Clicking open dropdown header should toggle it closed.");

        return (errors.Count == 0, errors.Count == 0 ? "Verified dropdown open/toggle, item selection, popup blocking, and overlay cleanup" : string.Join(" | ", errors));
    }
}
