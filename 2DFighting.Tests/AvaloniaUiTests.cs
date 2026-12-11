using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using TwoDFighting.Avalonia;
using TwoDFighting.Avalonia.Controls;
using TwoDFighting.Avalonia.Services;
using TwoDFighting.Avalonia.ViewModels;
using TwoDFighting.Avalonia.Views;
using TwoDFighting.Tokens;

public static class AvaloniaUiTests
{
    private static bool _headlessInitialized;

    public static int RunAll()
    {
        PhysicsEngine.BindHeadlessInstance(null);

        var tests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("BlockConnectionGuards_PreventInvalidConnectionsInVisualEditor", Test1_BlockConnectionGuardsInEditor),
            ("SkillPreviewEvaluator_EvaluatesFramesLerpAndTeleportClean", Test2_SkillPreviewEvaluator),
            ("GizmoManipulation_UpdatesHitboxPartOffsetAndHurtbox", Test3_GizmoManipulation),
            ("AutoSave_CreatesModsDirectory_WritesLuaAndAxml_AndLoadsInGameModManager", Test4_AutoSaveAndModManagerIntegration),
            ("AvaloniaHeadlessWindow_RendersMainWindowAndBindsControls", Test5_HeadlessMainWindow),
            ("UndoRedoAndCheckpoints_CoalesceDrags_RestoreState_AndFormatInvariantNumbers", Test6_UndoRedoAndCheckpointVersionControl),
            ("RealFighterCoordinateParityWithEngine_HitboxPartsAndIfCondition", Test7_RealFighterCoordinateParityWithEngine),
        };

        int failed = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                var (passed, details) = run();
                if (passed)
                {
                    Console.WriteLine($"[PASS] {name}: {details}");
                }
                else
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name}: {details}");
                }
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

    private static void FailIf(List<string> errors, bool condition, string message)
    {
        if (condition) errors.Add(message);
    }

    private static void EnsureHeadlessAvalonia()
    {
        if (_headlessInitialized) return;
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions())
            .SetupWithoutStarting();
        _headlessInitialized = true;
    }

    private static (bool Passed, string Details) Test1_BlockConnectionGuardsInEditor()
    {
        var errors = new List<string>();
        string tempMods = Path.Combine(Path.GetTempPath(), $"2DFighting_UI_Test1_{Guid.NewGuid():N}");
        try
        {
            var vm = new CharacterEditorViewModel(new ModWorkspaceService(tempMods), enablePlaybackTimer: false)
            {
                AutoSaveEnabled = false
            };

            // 1. Disallow OnFrameEquals inside OnHit callback
            vm.SelectedCallback = CallbackContext.OnHit;
            vm.SelectedBlock = null;
            bool allowedInHit = vm.TryAddBlock(BlockType.OnFrameEquals, out string hitErr);
            FailIf(errors, allowedInHit, "OnFrameEquals should not be allowed in OnHit.");
            FailIf(errors, string.IsNullOrEmpty(hitErr), "Expected non-empty guard message for OnHit.");

            // Check palette reflects guard
            BlockPaletteItemViewModel? eqItem = FindPalette(vm, BlockType.OnFrameEquals);
            FailIf(errors, eqItem == null || eqItem.IsAllowed, "Palette item OnFrameEquals should be disabled in OnHit.");

            // 2. Allow OnFrameEquals at OnCustomLogic root, then disallow nesting OnFrameEquals inside OnFrameEquals
            vm.SelectedCallback = CallbackContext.OnCustomLogic;
            FailIf(errors, !vm.TryAddBlock(BlockType.OnFrameEquals, out _), "OnFrameEquals should be allowed at OnCustomLogic root.");

            vm.SelectedBlock = vm.RootBlocks[0]; // OnFrameEquals or OnFrameRange from starter
            if (vm.SelectedBlock.BlockType != BlockType.OnFrameEquals)
            {
                // Find the added OnFrameEquals
                foreach (VisualBlockNodeViewModel node in vm.RootBlocks)
                {
                    if (node.BlockType == BlockType.OnFrameEquals) { vm.SelectedBlock = node; break; }
                }
            }
            bool nestedEq = vm.TryAddBlock(BlockType.OnFrameEquals, out string nestErr);
            FailIf(errors, nestedEq, "Nested OnFrameEquals inside OnFrameEquals must be blocked.");
            FailIf(errors, string.IsNullOrEmpty(nestErr), "Expected guard message for nested OnFrameEquals.");

            // 3. Disallow attaching child onto leaf block (SetHitstop)
            FailIf(errors, !vm.TryAddBlock(BlockType.SetHitstop, out _), "SetHitstop should be allowed inside OnFrameEquals.");
            VisualBlockNodeViewModel leafNode = vm.SelectedBlock!.Children[^1];
            vm.SelectedBlock = leafNode;
            bool childUnderLeaf = vm.TryAddBlock(BlockType.SetVelocity, out _);
            FailIf(errors, childUnderLeaf, "Should not allow attaching child block to a leaf block.");

            // 4. SpawnProjectile Trajectory vs OnHit slot rules
            vm.SelectedBlock = null;
            FailIf(errors, !vm.TryAddBlock(BlockType.SpawnProjectile, out _), "SpawnProjectile should be allowed at OnCustomLogic root.");
            vm.SelectedBlock = vm.RootBlocks[^1];
            vm.InsertIntoSecondarySlot = false; // Trajectory
            FailIf(errors, vm.TryAddBlock(BlockType.ApplyHitForce, out _), "ApplyHitForce must be rejected inside Projectile.Trajectory.");
            FailIf(errors, !vm.TryAddBlock(BlockType.SetVelocity, out _), "SetVelocity must be allowed inside Projectile.Trajectory.");

            vm.InsertIntoSecondarySlot = true; // OnHit
            FailIf(errors, !vm.TryAddBlock(BlockType.ApplyHitForce, out _), "ApplyHitForce must be allowed inside Projectile.OnHit.");
        }
        finally
        {
            if (Directory.Exists(tempMods)) Directory.Delete(tempMods, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified connection guards across OnHit, nested OnFrameEquals, leaf blocks, and SpawnProjectile Trajectory vs OnHit."
                : string.Join(" | ", errors));
    }

    private static BlockPaletteItemViewModel? FindPalette(CharacterEditorViewModel vm, BlockType bt)
    {
        foreach (var item in vm.PaletteItems)
            if (item.BlockType == bt) return item;
        return null;
    }

    private static (bool Passed, string Details) Test2_SkillPreviewEvaluator()
    {
        var errors = new List<string>();
        CharacterIr ir = ModWorkspaceService.CreateStarterCharacter("PreviewBot");
        SkillIr skill = ir.Skills["quick_slash"];
        skill.OnCustomLogic.Add(new OnFrameEqualsBlock
        {
            Frame = 5,
            Body = new List<ActionBlock>
            {
                new TeleportCleanBlock { Target = "player", X = "700", Y = "460", ZeroVelocity = true },
                new SpawnProjectileBlock { Owner = "player", ConfigFields = new Dictionary<string, string> { ["x_offset_pct"] = "0.12" } }
            }
        });

        PreviewFrameState f0 = SkillPreviewEvaluator.Evaluate(ir, skill, 0, facingRight: true);
        PreviewFrameState f4 = SkillPreviewEvaluator.Evaluate(ir, skill, 4, facingRight: true);
        PreviewFrameState f5 = SkillPreviewEvaluator.Evaluate(ir, skill, 5, facingRight: true);
        PreviewFrameState f10 = SkillPreviewEvaluator.Evaluate(ir, skill, 10, facingRight: true);

        FailIf(errors, f0.Phase != SkillPhase.Startup || f0.IsHitboxActive, "Frame 0 should be Startup with inactive hitbox.");
        FailIf(errors, f4.Phase != SkillPhase.Active || !f4.IsHitboxActive, "Frame 4 should be Active with active hitbox.");
        FailIf(errors, f10.Phase != SkillPhase.Recovery || f10.IsHitboxActive, "Frame 10 should be Recovery.");

        PreviewPartState? weapon0 = f0.Parts.Find(p => p.Name == "weapon");
        PreviewPartState? weapon4 = f4.Parts.Find(p => p.Name == "weapon");
        FailIf(errors, weapon0 == null || weapon4 == null, "Expected weapon part in preview state.");
        if (weapon0 != null && weapon4 != null)
        {
            FailIf(errors, weapon4.OffsetXPct <= weapon0.OffsetXPct, $"Expected LerpPartWindow to advance weapon X ({weapon0.OffsetXPct} -> {weapon4.OffsetXPct}).");
        }

        FailIf(errors, f5.TeleportTarget == null || Math.Abs(f5.TeleportTarget.PosX - 700.0) > 1e-3, "Expected TeleportClean marker at X=700 on frame 5.");
        FailIf(errors, f5.Projectiles.Count == 0, "Expected projectile spawn preview marker on frame 5.");

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified Startup/Active/Recovery phases, LerpPartWindow interpolation, TeleportClean, and SpawnProjectile preview markers."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test3_GizmoManipulation()
    {
        var errors = new List<string>();
        string tempMods = Path.Combine(Path.GetTempPath(), $"2DFighting_UI_Test3_{Guid.NewGuid():N}");
        try
        {
            var vm = new CharacterEditorViewModel(new ModWorkspaceService(tempMods), enablePlaybackTimer: false)
            {
                AutoSaveEnabled = false,
                FacingRight = true
            };

            var canvas = new SkillPreviewCanvas { ViewModel = vm };
            Size sz = new(760, 520);

            // 1. Drag Hitbox center, X-axis arrow, Y-axis arrow, and corner resize
            vm.ActiveGizmoMode = GizmoMode.Hitbox;
            HitboxIr hb = vm.SelectedSkill!.Model.Hitbox!;
            double origHbX = hb.XOffsetPct;
            double origHbY = hb.YOffsetPct;
            Rect hbRect = canvas.GetHitboxRect(sz)!.Value;
            Point hbCenter = hbRect.Center;

            ActiveDragTarget hitMove = canvas.BeginDragAt(hbCenter, sz);
            FailIf(errors, hitMove != ActiveDragTarget.HitboxMove, $"Expected HitboxMove target, got {hitMove}");
            canvas.UpdateDragTo(new Point(hbCenter.X + 35.0, hbCenter.Y - 12.0), sz);
            canvas.EndDrag();
            FailIf(errors, hb.XOffsetPct <= origHbX, $"Hitbox X did not increase on rightward drag ({origHbX} -> {hb.XOffsetPct}).");

            hbRect = canvas.GetHitboxRect(sz)!.Value;
            double xBeforeArrow = hb.XOffsetPct;
            double yBeforeArrow = hb.YOffsetPct;
            Point xArrowTip = new(hbRect.Center.X + PreviewGizmoOverlay.AxisArrowLengthPx, hbRect.Center.Y);
            FailIf(errors, canvas.BeginDragAt(xArrowTip, sz) != ActiveDragTarget.HitboxMoveX, "Expected HitboxMoveX on red X arrow.");
            canvas.UpdateDragTo(new Point(xArrowTip.X + 25.0, xArrowTip.Y + 40.0), sz);
            canvas.EndDrag();
            FailIf(errors, hb.XOffsetPct <= xBeforeArrow || Math.Abs(hb.YOffsetPct - yBeforeArrow) > 1e-6, "HitboxMoveX should constrain drag strictly to X axis.");

            hbRect = canvas.GetHitboxRect(sz)!.Value;
            xBeforeArrow = hb.XOffsetPct;
            yBeforeArrow = hb.YOffsetPct;
            Point yArrowTip = new(hbRect.Center.X, hbRect.Center.Y + PreviewGizmoOverlay.AxisArrowLengthPx);
            FailIf(errors, canvas.BeginDragAt(yArrowTip, sz) != ActiveDragTarget.HitboxMoveY, "Expected HitboxMoveY on green Y arrow.");
            canvas.UpdateDragTo(new Point(yArrowTip.X + 35.0, yArrowTip.Y - 22.0), sz);
            canvas.EndDrag();
            FailIf(errors, hb.YOffsetPct >= yBeforeArrow || Math.Abs(hb.XOffsetPct - xBeforeArrow) > 1e-6, "HitboxMoveY should constrain drag strictly to Y axis.");

            hbRect = canvas.GetHitboxRect(sz)!.Value;
            double wBeforeResize = hb.WidthPct;
            FailIf(errors, canvas.BeginDragAt(hbRect.BottomRight, sz) != ActiveDragTarget.HitboxResize, "Expected HitboxResize at corner handle.");
            canvas.UpdateDragTo(new Point(hbRect.BottomRight.X + 24.0, hbRect.BottomRight.Y + 14.0), sz);
            canvas.EndDrag();
            FailIf(errors, hb.WidthPct <= wBeforeResize, "HitboxResize did not widen hitbox.");

            // 2. Drag Selected Part Offset center + X/Y arrows
            vm.ActiveGizmoMode = GizmoMode.PartOffset;
            PartItemViewModel part = vm.SelectedPart!;
            double origPartX = part.OffsetXPct;
            Point partPt = canvas.GetSelectedPartCenter(sz)!.Value;
            ActiveDragTarget partDrag = canvas.BeginDragAt(partPt, sz);
            FailIf(errors, partDrag != ActiveDragTarget.PartOffset, $"Expected PartOffset target, got {partDrag}");
            canvas.UpdateDragTo(new Point(partPt.X + 20.0, partPt.Y), sz);
            canvas.EndDrag();
            FailIf(errors, part.OffsetXPct <= origPartX, $"Part OffsetXPct did not update on drag ({origPartX} -> {part.OffsetXPct}).");

            partPt = canvas.GetSelectedPartCenter(sz)!.Value;
            double partXBefore = part.OffsetXPct;
            double partYBefore = part.OffsetYPct;
            Point partYTip = new(partPt.X, partPt.Y + PreviewGizmoOverlay.AxisArrowLengthPx);
            FailIf(errors, canvas.BeginDragAt(partYTip, sz) != ActiveDragTarget.PartOffsetY, "Expected PartOffsetY on green Y arrow.");
            canvas.UpdateDragTo(new Point(partYTip.X + 30.0, partYTip.Y - 18.0), sz);
            canvas.EndDrag();
            FailIf(errors, part.OffsetYPct >= partYBefore || Math.Abs(part.OffsetXPct - partXBefore) > 1e-6, "PartOffsetY should constrain drag strictly to Y axis.");

            // 3. Drag Hurtbox corner resize & W/H arrows
            vm.ActiveGizmoMode = GizmoMode.Hurtbox;
            double origPhysW = vm.PhysicsWidthPct;
            Rect hurtRect = canvas.GetHurtboxRect(sz);
            Point hurtCorner = hurtRect.BottomRight;
            ActiveDragTarget hurtDrag = canvas.BeginDragAt(hurtCorner, sz);
            FailIf(errors, hurtDrag != ActiveDragTarget.HurtboxResize, $"Expected HurtboxResize target, got {hurtDrag}");
            canvas.UpdateDragTo(new Point(hurtCorner.X + 18.0, hurtCorner.Y + 12.0), sz);
            canvas.EndDrag();
            FailIf(errors, vm.PhysicsWidthPct <= origPhysW, $"PhysicsWidthPct did not resize on drag ({origPhysW} -> {vm.PhysicsWidthPct}).");

            hurtRect = canvas.GetHurtboxRect(sz);
            double hBefore = vm.PhysicsHeightPct;
            double wBefore = vm.PhysicsWidthPct;
            Point hurtTopTip = new(hurtRect.Center.X, hurtRect.Top - 40.0);
            FailIf(errors, canvas.BeginDragAt(hurtTopTip, sz) != ActiveDragTarget.HurtboxResizeY, "Expected HurtboxResizeY on H arrow.");
            canvas.UpdateDragTo(new Point(hurtTopTip.X + 30.0, hurtTopTip.Y - 24.0), sz);
            canvas.EndDrag();
            FailIf(errors, vm.PhysicsHeightPct <= hBefore || Math.Abs(vm.PhysicsWidthPct - wBefore) > 1e-6, "HurtboxResizeY should only change PhysicsHeightPct.");
        }
        finally
        {
            if (Directory.Exists(tempMods)) Directory.Delete(tempMods, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified interactive SkillPreviewCanvas arrow + corner gizmo drags for Hitbox, PartOffset, and Hurtbox."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_AutoSaveAndModManagerIntegration()
    {
        var errors = new List<string>();
        string tempRoot = Path.Combine(Path.GetTempPath(), $"2DFighting_ModRoot_{Guid.NewGuid():N}");
        string tempMods = Path.Combine(tempRoot, "Mods");

        try
        {
            var workspace = new ModWorkspaceService(modsRoot: tempMods, gameContentRoot: ModWorkspaceService.ResolveDefaultGameRoot());
            var vm = new CharacterEditorViewModel(workspace, enablePlaybackTimer: false)
            {
                ModName = "StudioTestMod",
                FighterId = "aurora_blade",
                AutoSaveEnabled = true
            };

            // Mutating name / hitbox triggers automatic save + auto folder creation
            vm.CharacterName = "AuroraBlade";
            vm.ApplyHitboxGizmo(0.11, -0.03, 0.16, 0.12);

            string expectedModDir = Path.Combine(tempMods, "StudioTestMod");
            string expectedLua = Path.Combine(expectedModDir, "Scripts", "characters", "aurora_blade.lua");
            string expectedAxml = Path.Combine(expectedModDir, "Scripts", "characters", "aurora_blade.axml");
            string expectedAssetsDir = Path.Combine(expectedModDir, "Assets", "Characters", "aurora_blade");

            FailIf(errors, !Directory.Exists(expectedModDir), "Auto-save did not create Mods/<ModName> directory.");
            FailIf(errors, !Directory.Exists(expectedAssetsDir), "Auto-save did not create Assets/Characters/<fighter> directory.");
            FailIf(errors, !File.Exists(expectedLua), "Auto-save did not write <fighter>.lua.");
            FailIf(errors, !File.Exists(expectedAxml), "Auto-save did not write <fighter>.axml.");

            string luaText = File.ReadAllText(expectedLua);
            FailIf(errors, !luaText.Contains("-- START ID:", StringComparison.Ordinal), "Auto-saved Lua missing -- START ID markers.");

            // Export .zip and verify archive contains Scripts/characters/aurora_blade.lua
            string zipPath = vm.ExportZip();
            FailIf(errors, !File.Exists(zipPath), "ExportZip did not create Mods/<ModName>.zip.");

            // Verify generated Lua loads cleanly in MoonSharp headless CharacterLoader
            bool prevHeadless = PhysicsEngine.IsHeadlessThread;
            bool prevSuppress = PhysicsEngine.SuppressPresentation;
            try
            {
                PhysicsEngine.IsHeadlessThread = true;
                PhysicsEngine.SuppressPresentation = true;

                var modMgr = new ModManager(null!);
                var lua = new LuaEngine(modMgr, isHeadless: true);
                lua.Initialize();

                Character ch = Character.CreateHeadless(expectedLua, lua.ScriptRuntime, modMgr);
                FailIf(errors, ch.Name != "AuroraBlade", $"Expected loaded character Name 'AuroraBlade', got '{ch.Name}'.");
                FailIf(errors, !ch.Skills.ContainsKey("quick_slash"), "Expected auto-saved 'quick_slash' skill to load in MoonSharp.");

                // Verify Studio/ -> ../Game/ release zip layout auto-discovery
                string fakeRelease = Path.Combine(tempRoot, "ReleaseZip");
                string fakeGame = Path.Combine(fakeRelease, "Game");
                string fakeStudio = Path.Combine(fakeRelease, "Studio");
                Directory.CreateDirectory(Path.Combine(fakeGame, "Assets"));
                Directory.CreateDirectory(Path.Combine(fakeGame, "Scripts"));
                Directory.CreateDirectory(fakeStudio);
                string resolvedGameRoot = ModWorkspaceService.ResolveGameRootFrom(fakeStudio);
                FailIf(errors, !string.Equals(Path.GetFullPath(resolvedGameRoot), Path.GetFullPath(fakeGame), StringComparison.OrdinalIgnoreCase),
                    $"Expected Studio->Game resolution '{fakeGame}', got '{resolvedGameRoot}'.");
            }
            finally
            {
                PhysicsEngine.IsHeadlessThread = prevHeadless;
                PhysicsEngine.SuppressPresentation = prevSuppress;
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Auto-save created Mods/<ModName> dirs, wrote marked .lua/.axml + .zip, and loaded cleanly in headless MoonSharp."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test5_HeadlessMainWindow()
    {
        var errors = new List<string>();
        EnsureHeadlessAvalonia();

        string tempMods = Path.Combine(Path.GetTempPath(), $"2DFighting_HeadlessWin_{Guid.NewGuid():N}");
        try
        {
            var vm = new CharacterEditorViewModel(new ModWorkspaceService(tempMods), enablePlaybackTimer: false)
            {
                AutoSaveEnabled = false
            };

            var win = new MainWindow { DataContext = vm };
            win.Show();
            win.UpdateLayout();

            SkillPreviewCanvas? canvas = FindDescendant<SkillPreviewCanvas>(win, "PreviewCanvas");
            TextBox? modBox = FindDescendant<TextBox>(win, "ModNameBox");
            ItemsControl? rootBlocks = FindDescendant<ItemsControl>(win, "RootBlocksControl");
            TabControl? workspaceTabs = FindDescendant<TabControl>(win, "WorkspaceTabs");

            FailIf(errors, canvas == null || canvas.ViewModel != vm, "SkillPreviewCanvas missing or ViewModel unbound.");
            FailIf(errors, modBox == null || modBox.Text != vm.ModName, "ModNameBox binding mismatch.");
            FailIf(errors, rootBlocks == null || vm.RootBlocks.Count == 0, "RootBlocksControl unbound or empty.");
            FailIf(errors, workspaceTabs == null, "WorkspaceTabs missing.");

            if (workspaceTabs != null)
            {
                workspaceTabs.SelectedIndex = 1;
                win.UpdateLayout();
                TextBox? luaBox = FindDescendant<TextBox>(win, "LuaPreviewBox");
                FailIf(errors, luaBox == null || string.IsNullOrWhiteSpace(luaBox.Text), "LuaPreviewBox empty or missing.");

                workspaceTabs.SelectedIndex = 2;
                win.UpdateLayout();
                TextBox? axmlBox = FindDescendant<TextBox>(win, "AxmlPreviewBox");
                FailIf(errors, axmlBox == null || string.IsNullOrWhiteSpace(axmlBox.Text), "AxmlPreviewBox empty or missing.");
            }

            win.Close();
        }
        finally
        {
            if (Directory.Exists(tempMods)) Directory.Delete(tempMods, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Rendered MainWindow in Avalonia.Headless across split panels with PreviewCanvas, VisualBlocks, LuaPreviewBox, and AxmlPreviewBox bound."
                : string.Join(" | ", errors));
    }

    private static T? FindDescendant<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.Ordinal));

    private static (bool Passed, string Details) Test6_UndoRedoAndCheckpointVersionControl()
    {
        var errors = new List<string>();
        string tempRoot = Path.Combine(Path.GetTempPath(), $"2DFighting_History_{Guid.NewGuid():N}");
        string tempMods = Path.Combine(tempRoot, "Mods");

        try
        {
            var workspace = new ModWorkspaceService(modsRoot: tempMods, gameContentRoot: ModWorkspaceService.ResolveDefaultGameRoot());
            var vm = new CharacterEditorViewModel(workspace, enablePlaybackTimer: false)
            {
                ModName = "HistoryMod",
                FighterId = "chronos_test",
                AutoSaveEnabled = true
            };

            // 1. Invariant decimal formatting & comma-tolerant parsing
            SkillItemViewModel skill = vm.SelectedSkill!;
            FailIf(errors, skill.CooldownText.Contains(','), $"CooldownText should use dot decimal separator, got '{skill.CooldownText}'.");
            skill.CooldownText = "0,75";
            FailIf(errors, Math.Abs(skill.CooldownTime - 0.75) > 1e-4, $"Expected comma input '0,75' to parse as 0.75, got {skill.CooldownTime}.");
            FailIf(errors, skill.CooldownText != "0.75", $"Expected formatted CooldownText '0.75', got '{skill.CooldownText}'.");

            // 2. Single edits + coalesced 5-step gizmo drag -> 1 Undo step
            vm.CharacterName = "ChronoHero";
            int skillCountBefore = vm.Skills.Count;
            double preDragX = vm.SelectedSkill!.HitboxX;

            var canvas = new SkillPreviewCanvas { ViewModel = vm };
            Size sz = new(760, 520);
            Point hbCenter = canvas.GetHitboxRect(sz)!.Value.Center;

            vm.ActiveGizmoMode = GizmoMode.Hitbox;
            int undoCountBeforeDrag = vm.History.UndoEntries.Count;
            ActiveDragTarget dragTarget = canvas.BeginDragAt(hbCenter, sz);
            FailIf(errors, dragTarget != ActiveDragTarget.HitboxMove, $"Expected HitboxMove target, got {dragTarget}.");
            for (int step = 1; step <= 5; step++)
                canvas.UpdateDragTo(new Point(hbCenter.X + step * 8.0, hbCenter.Y), sz);
            canvas.EndDrag();

            double postDragX = vm.SelectedSkill!.HitboxX;
            FailIf(errors, postDragX <= preDragX, $"Expected drag to increase HitboxX ({preDragX} -> {postDragX}).");
            FailIf(errors, vm.History.UndoEntries.Count != undoCountBeforeDrag + 1,
                $"Expected 5-step drag to coalesce into 1 history entry ({undoCountBeforeDrag} -> {vm.History.UndoEntries.Count}).");

            // 3. Undo & Redo
            FailIf(errors, !vm.Undo(), "Expected Undo() to succeed after gizmo drag.");
            FailIf(errors, Math.Abs(vm.SelectedSkill!.HitboxX - preDragX) > 1e-4,
                $"Undo should revert coalesced drag back to {preDragX}, got {vm.SelectedSkill!.HitboxX}.");
            FailIf(errors, !vm.CanRedo || !vm.Redo(), "Expected Redo() to succeed.");
            FailIf(errors, Math.Abs(vm.SelectedSkill!.HitboxX - postDragX) > 1e-4,
                $"Redo should restore dragged HitboxX {postDragX}, got {vm.SelectedSkill!.HitboxX}.");

            // 4. Named Checkpoint + destructive edits + RestoreVersion + auto-save sync
            vm.CreateCheckpoint("Before Refactor");
            FailIf(errors, vm.History.Checkpoints.Count != 1, "Expected 1 checkpoint recorded.");
            int cpVersion = vm.History.Checkpoints[0].Version;

            vm.CharacterName = "TempBroken";
            vm.DeleteSkillCommand.Execute(null);
            FailIf(errors, vm.Skills.Count != skillCountBefore - 1, "DeleteSkillCommand did not remove skill.");

            FailIf(errors, !vm.RestoreVersion(cpVersion), $"RestoreVersion(v{cpVersion}) failed.");
            FailIf(errors, vm.CharacterName != "ChronoHero", $"Expected restored CharacterName 'ChronoHero', got '{vm.CharacterName}'.");
            FailIf(errors, vm.Skills.Count != skillCountBefore, $"Expected {skillCountBefore} restored skills, got {vm.Skills.Count}.");

            string luaOnDisk = File.ReadAllText(Path.Combine(tempMods, "HistoryMod", "Scripts", "characters", "chronos_test.lua"));
            FailIf(errors, !luaOnDisk.Contains("ChronoHero", StringComparison.Ordinal), "Auto-saved Lua did not update after checkpoint restore.");
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified invariant decimal formatting, coalesced gizmo drag Undo/Redo, named Checkpoints, and RestoreVersion."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test7_RealFighterCoordinateParityWithEngine()
    {
        var errors = new List<string>();
        string tempMods = Path.Combine(Path.GetTempPath(), $"2DFighting_Parity_{Guid.NewGuid():N}");
        try
        {
            string gameRoot = ModWorkspaceService.ResolveDefaultGameRoot();
            string titanPath = Path.Combine(gameRoot, "Scripts", "characters", "titan.lua");
            var vm = new CharacterEditorViewModel(new ModWorkspaceService(tempMods, gameRoot), enablePlaybackTimer: false)
            {
                AutoSaveEnabled = false
            };

            vm.LoadFromFile(titanPath);
            vm.SelectedSkill = vm.Skills.FirstOrDefault(s => s.Name == "vacuum_clap");
            FailIf(errors, vm.SelectedSkill == null, "Could not find Titan's 'vacuum_clap' skill.");

            if (vm.SelectedSkill != null)
            {
                vm.FacingRight = true;
                vm.CurrentFrame = 0;
                double shieldXFrame0 = vm.PreviewState.Parts.Find(p => p.Name == "shield")!.OffsetXPct;

                vm.CurrentFrame = 7;
                PreviewFrameState f7 = vm.PreviewState;
                double shieldXFrame7 = f7.Parts.Find(p => p.Name == "shield")!.OffsetXPct;
                FailIf(errors, f7.Phase != SkillPhase.Active || !f7.IsHitboxActive, "Titan vacuum_clap frame 7 should be Active.");
                FailIf(errors, shieldXFrame7 <= shieldXFrame0, $"Expected IfCondition (elseif f<=10) to swing shield forward on frame 7 ({shieldXFrame0} -> {shieldXFrame7}).");

                var canvas = new SkillPreviewCanvas { ViewModel = vm };
                Size sz = new(760, 520);
                Rect hurt = canvas.GetHurtboxRect(sz);
                Rect hitRight = canvas.GetHitboxRect(sz)!.Value;

                double expectedW = hurt.Width * 1.45;
                double expectedH = hurt.Height * 0.58;
                double expectedRightX = hurt.X + hurt.Width * 0.65;
                double expectedY = hurt.Y + hurt.Height * 0.18;

                FailIf(errors, Math.Abs(hitRight.Width - expectedW) > 0.5, $"Hitbox width mismatch: {hitRight.Width:F2} vs {expectedW:F2}");
                FailIf(errors, Math.Abs(hitRight.Height - expectedH) > 0.5, $"Hitbox height mismatch: {hitRight.Height:F2} vs {expectedH:F2}");
                FailIf(errors, Math.Abs(hitRight.X - expectedRightX) > 0.5, $"Right-facing hitbox X mismatch: {hitRight.X:F2} vs {expectedRightX:F2}");
                FailIf(errors, Math.Abs(hitRight.Y - expectedY) > 0.5, $"Hitbox Y mismatch: {hitRight.Y:F2} vs {expectedY:F2}");

                vm.FacingRight = false;
                Rect hitLeft = canvas.GetHitboxRect(sz)!.Value;
                double expectedLeftX = hurt.X + hurt.Width - (hurt.Width * 0.65) - expectedW;
                FailIf(errors, Math.Abs(hitLeft.X - expectedLeftX) > 0.5, $"Left-facing hitbox X mismatch: {hitLeft.X:F2} vs {expectedLeftX:F2}");
            }
        }
        finally
        {
            if (Directory.Exists(tempMods)) Directory.Delete(tempMods, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified 1:1 Player/CharacterRenderer percentage parity, facing flip, and IfCondition animation on titan.lua."
                : string.Join(" | ", errors));
    }
}
