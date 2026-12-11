using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Xml.Linq;
using TwoDFighting.Tokens;

public static class TokenIrTests
{
    public static int RunAll()
    {
        PhysicsEngine.BindHeadlessInstance(null);

        var tests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("AllBlockTypes_BidirectionalRoundTrip_And_TeleportCleanSavePreviousState", Test1_AllBlockTypesRoundTripAndTeleportClean),
            ("AvaloniaXmlToLua_LoadsAndExecutesInHeadlessLuaEngine", Test2_AvaloniaXmlToLuaExecutesHeadless),
            ("All8RealFighters_LuaToTokensToAxmlToLua_RoundTripAndHeadlessParity", Test3_AllRealFightersRoundTripAndParity),
            ("Determinism_KeyOrderIndependence_AcrossLuaAndAvaloniaXml", Test4_DeterminismKeyOrderIndependence),
            ("RawLuaBlockEscapeHatch_PreservesVerbatimSourceAndLineRange", Test5_RawLuaBlockEscapeHatch),
            ("BlockMarkersIdPreservation_And_ConnectionRules", Test6_BlockMarkersAndConnectionRules),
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

    private static void CollectBlockTypes(IEnumerable<ActionBlock> blocks, HashSet<BlockType> seen)
    {
        foreach (ActionBlock b in blocks)
        {
            seen.Add(b.Type);
            switch (b)
            {
                case OnFrameEqualsBlock eq:
                    CollectBlockTypes(eq.Body, seen);
                    break;
                case OnFrameRangeBlock rng:
                    CollectBlockTypes(rng.Body, seen);
                    break;
                case IfConditionBlock ifb:
                    CollectBlockTypes(ifb.ThenBody, seen);
                    foreach (ElseIfBranch br in ifb.ElseIfBranches) CollectBlockTypes(br.Body, seen);
                    CollectBlockTypes(ifb.ElseBody, seen);
                    break;
                case ForLoopBlock fl:
                    CollectBlockTypes(fl.Body, seen);
                    break;
                case SpawnProjectileBlock sp:
                    CollectBlockTypes(sp.Trajectory, seen);
                    CollectBlockTypes(sp.OnHit, seen);
                    break;
            }
        }
    }

    private static (bool Passed, string Details) Test1_AllBlockTypesRoundTripAndTeleportClean()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        var ir = new CharacterIr
        {
            Name = "TokenTester",
            Description = "Line one\nLine two",
            Constants = new Dictionary<string, double>
            {
                ["DASH_SPEED"] = 2.5,
                ["MIN_X"] = 40
            },
            SfxBank = new Dictionary<string, SfxDef>
            {
                ["slash"] = new SfxDef { Sound = "blade_thrust", Pitch = 1.0, Volume = 0.85, PitchJitter = 0.04, VolumeJitter = 0.05 }
            },
            Physics = new PhysicsIr { WidthPct = 0.055, HeightPct = 0.21, WalkSpeedPct = 0.28, JumpForcePct = -0.7, GravityPct = 1.35, Friction = 0.86 },
            Rendering = new RenderingIr
            {
                FrameWidth = 128,
                FrameHeight = 128,
                BodyColor = new RgbColorIr(240, 240, 255),
                Shader = "chronos_armor",
                Parts = new Dictionary<string, PartIr>
                {
                    ["body"] = new PartIr { Name = "body", SpriteSheet = "Assets/Characters/chronos/Body.png", ZOrder = 2, WidthPct = 0.7, HeightPct = 0.5, Color = new RgbColorIr(245, 247, 250) }
                }
            },
            Animations = new Dictionary<string, AnimationClipIr>
            {
                ["idle"] = new AnimationClipIr { Name = "idle", StartFrame = 0, FrameCount = 1, Speed = 6 },
                ["strike"] = new AnimationClipIr
                {
                    Name = "strike",
                    Keyframes = new List<KeyframeIr>
                    {
                        new() { AtlasFrame = 0, HoldTicks = 6, SpawnAfterimage = true, WeaponOffsetX = 0.2, WeaponOffsetY = -0.1, WeaponAngleDeg = -30 }
                    }
                }
            },
            OnPassive = new List<ActionBlock>
            {
                new SetCustomDataBlock { Target = "character", Key = "ticked", ValueExpr = "1" }
            },
            Skills = new Dictionary<string, SkillIr>
            {
                ["omni_skill"] = new SkillIr
                {
                    Name = "omni_skill",
                    InputTrigger = "Keys.KeyRight",
                    Animation = "strike",
                    Damage = 12,
                    AttackHeight = "mid",
                    StartupFrames = 4,
                    ActiveFrames = 6,
                    RecoveryFrames = 8,
                    Hitbox = new HitboxIr { XOffsetPct = 0.08, YOffsetPct = -0.02, WidthPct = 0.14, HeightPct = 0.10 },
                    HitStun = 0.35,
                    CooldownTime = 1.2,
                    IsCustomLogic = true,
                    IsCounter = true,
                    IsBlockBreak = true,
                    OnCustomLogic = new List<ActionBlock>
                    {
                        new OnFrameEqualsBlock
                        {
                            Frame = 1,
                            Body = new List<ActionBlock>
                            {
                                new PlaySkillSfxBlock
                                {
                                    Owner = "player",
                                    SfxKey = "slash",
                                    Overrides = new Dictionary<string, string> { ["pitch"] = "0.95" }
                                },
                                new SetPartVisibleBlock { Target = "character", PartName = "body", VisibleExpr = "true" },
                                new SetShaderUniformBlock { Target = "character", Method = "SetShaderFloat", UniformName = "u_Overclock", Values = new List<string> { "1.0" } },
                                new SetVelocityBlock { Target = "player", Vx = "320", Vy = "0" },
                                new TranslateBlock { Target = "player", Dx = "10", Dy = "-2" },
                                new SetHitboxBlock { SkillExpr = "skill", XOffsetPct = "0.10", YOffsetPct = "0", WidthPct = "0.16", HeightPct = "0.12" },
                                new SetHitstopBlock { Frames = "4" },
                                new CameraOrPostFXBlock { FunctionName = "TriggerScreenShake", Args = new List<string> { "4", "8", "6" } }
                            }
                        },
                        new OnFrameRangeBlock
                        {
                            StartFrame = 2,
                            EndFrame = 6,
                            Body = new List<ActionBlock>
                            {
                                new LerpPartWindowBlock { Target = "character", PartName = "body", X0 = "0", Y0 = "0", R0 = "0", X1 = "0.1", Y1 = "-0.05", R1 = "15", TExpr = "(f - 2) / 4.0" }
                            }
                        },
                        new OnFrameEqualsBlock
                        {
                            Frame = 5,
                            Body = new List<ActionBlock>
                            {
                                new TeleportCleanBlock { Target = "player", X = "640", Y = "480", ZeroVelocity = true },
                                new SetPartOffsetBlock { Target = "character", PartName = "body", X = "0.02", Y = "0", Rotation = "5" },
                                new SpawnAfterimageBlock { Target = "character", Args = new List<string> { "0.25" } },
                                new SpawnVFXBlock
                                {
                                    Owner = "player",
                                    ConfigFields = new Dictionary<string, string> { ["preset"] = "\"Shockwave\"", ["scale"] = "1.2" }
                                },
                                new SpawnProjectileBlock
                                {
                                    Owner = "player",
                                    AssignToVar = "p",
                                    IsLocalAssign = true,
                                    ConfigFields = new Dictionary<string, string> { ["speed_x_pct"] = "0.8", ["damage"] = "6", ["lifetime"] = "0.5" },
                                    TrajectoryProjParam = "proj",
                                    TrajectoryDtParam = "dt",
                                    Trajectory = new List<ActionBlock>
                                    {
                                        new SetVelocityBlock { Target = "proj", Vx = "proj.VelX", Vy = "0" }
                                    },
                                    OnHit = new List<ActionBlock>
                                    {
                                        new ApplyHitForceBlock { Attacker = "player", Defender = "target", Damage = "6", HitStun = "0.25", KnockbackPct = "0.15" }
                                    }
                                }
                            }
                        },
                        new IfConditionBlock
                        {
                            Condition = "f > 8",
                            ThenBody = new List<ActionBlock>
                            {
                                new ForLoopBlock
                                {
                                    IteratorVar = "i",
                                    StartExpr = "1",
                                    EndExpr = "2",
                                    Body = new List<ActionBlock>
                                    {
                                        new SetCustomDataBlock { Target = "character", Key = "step", ValueExpr = "i" }
                                    }
                                }
                            },
                            ElseBody = new List<ActionBlock>
                            {
                                new RawLuaBlock { Source = "local noop = true" }
                            }
                        }
                    },
                    OnHit = new List<ActionBlock>
                    {
                        new ApplyHitForceBlock { Attacker = "player", Defender = "target", Damage = "12", HitStun = "0.35", KnockbackPct = "0.2" }
                    },
                    OnCounter = new List<ActionBlock>
                    {
                        new ApplyLaunchForceBlock { Attacker = "player", Defender = "target", Damage = "18", HitStun = "0.5", HorizontalPct = "0.12", VerticalPct = "-0.45" }
                    },
                    OnBlockBreak = new List<ActionBlock>
                    {
                        new SetHitstopBlock { Frames = "6" }
                    }
                }
            }
        };

        string axml1 = translator.IrToAvaloniaXml(ir);
        CharacterIr fromAxml = translator.AvaloniaXmlToIr(axml1);
        string axml2 = translator.IrToAvaloniaXml(fromAxml);
        FailIf(errors, axml1 != axml2, "AXML -> Tokens -> AXML was not byte-for-byte identical.");

        string lua1 = translator.IrToLua(fromAxml);
        FailIf(errors, !lua1.Contains("player.Position = NewVec2(640, 480)", StringComparison.Ordinal), "TeleportClean did not emit NewVec2 position set.");
        FailIf(errors, !lua1.Contains("player:SavePreviousState()", StringComparison.Ordinal), "TeleportClean did not emit SavePreviousState().");

        CharacterIr fromLua = translator.LuaToIr(lua1);
        string lua2 = translator.IrToLua(fromLua);
        string axml3 = translator.IrToAvaloniaXml(fromLua);
        string axml4 = translator.IrToAvaloniaXml(translator.LuaToIr(lua2));
        FailIf(errors, lua1 != lua2, "Lua -> Tokens -> Lua was not byte-for-byte identical.");
        FailIf(errors, axml3 != axml4, "Canonical Lua -> Tokens -> AXML fixed-point drifted.");

        var seenTypes = new HashSet<BlockType>();
        CollectBlockTypes(fromLua.OnPassive, seenTypes);
        foreach (SkillIr sk in fromLua.Skills.Values)
        {
            CollectBlockTypes(sk.OnCustomLogic, seenTypes);
            CollectBlockTypes(sk.OnHit, seenTypes);
            CollectBlockTypes(sk.OnCounter, seenTypes);
            CollectBlockTypes(sk.OnBlockBreak, seenTypes);
        }

        foreach (BlockType bt in Enum.GetValues<BlockType>())
        {
            FailIf(errors, !seenTypes.Contains(bt), $"BlockType.{bt} missing after Lua -> Tokens round-trip.");
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Verified all {seenTypes.Count} BlockType values across bidirectional Lua <-> Tokens <-> AXML round-trip + SavePreviousState()."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test2_AvaloniaXmlToLuaExecutesHeadless()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        string axml = """
        <CharacterIr xmlns="https://2dfighting.local/schemas/character-ir"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     Name="WarpTester">
          <CharacterIr.Description>AXML generated fighter</CharacterIr.Description>
          <CharacterIr.SfxBank>
            <SfxDef x:Key="warp" Sound="shadow_blink" Pitch="1" Volume="0.8" />
          </CharacterIr.SfxBank>
          <CharacterIr.Physics WidthPct="0.05" HeightPct="0.2" WalkSpeedPct="0.25" JumpForcePct="-0.65" GravityPct="1.4" Friction="0.85" />
          <CharacterIr.Rendering FrameWidth="128" FrameHeight="128" DrawOffsetXPct="0" DrawOffsetYPct="0">
            <CharacterIr.Rendering.Parts>
              <Part x:Key="body" ZOrder="1" Visible="true" OffsetXPct="0" OffsetYPct="0" WidthPct="0.6" HeightPct="0.5" RotationDeg="0" Color="255,100,200" />
            </CharacterIr.Rendering.Parts>
          </CharacterIr.Rendering>
          <CharacterIr.Animations>
            <AnimationClip x:Key="idle" StartFrame="0" FrameCount="1" Speed="6" />
          </CharacterIr.Animations>
          <CharacterIr.Skills>
            <Skill x:Key="warp_strike" InputTrigger="Keys.KeyRight" Animation="idle" Damage="10" AttackHeight="mid" StartupFrames="2" ActiveFrames="4" RecoveryFrames="4" HitStun="0.25" CooldownTime="0.5" IsCustomLogic="true">
              <Skill.OnCustomLogic>
                <OnFrameEquals BlockType="OnFrameEquals" Frame="1" FrameVar="f">
                  <SetCustomData BlockType="SetCustomData" Target="character" Key="did_warp" ValueExpr="1" />
                  <TeleportClean BlockType="TeleportClean" Target="player" X="640" Y="500" ZeroVelocity="true" />
                  <SpawnProjectile BlockType="SpawnProjectile" Owner="player">
                    <SpawnProjectile.Config>
                      <Field Key="damage" Value="5" />
                      <Field Key="speed_x_pct" Value="0.6" />
                      <Field Key="lifetime" Value="0.5" />
                    </SpawnProjectile.Config>
                  </SpawnProjectile>
                </OnFrameEquals>
              </Skill.OnCustomLogic>
            </Skill>
          </CharacterIr.Skills>
        </CharacterIr>
        """;

        string generatedLua = translator.AvaloniaXmlToLua(axml);

        string tempDir = Path.Combine(Path.GetTempPath(), $"2DFighting_TokenTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string luaPath = Path.Combine(tempDir, "warptester.lua");
        File.WriteAllText(luaPath, generatedLua);

        bool prevHeadless = PhysicsEngine.IsHeadlessThread;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;
        try
        {
            PhysicsEngine.IsHeadlessThread = true;
            PhysicsEngine.SuppressPresentation = true;

            var physics = new PhysicsEngine(services: null, setAsMainInstance: false);
            PhysicsEngine.BindHeadlessInstance(physics);

            var modMgr = new ModManager(null!);
            var lua = new LuaEngine(modMgr, isHeadless: true);
            lua.Initialize();

            Character ch = Character.CreateHeadless(luaPath, lua.ScriptRuntime, modMgr);

            var cfg = new AppConfig();
            Player p1 = Player.Create("P1", 0, new Vector2(200, 500), cfg, isAI: false);
            Player p2 = Player.Create("P2", 1, new Vector2(1000, 500), cfg, isAI: false);
            p1.SetOpponent(p2);
            p2.SetOpponent(p1);
            p1.ChangeCharacter(ch);
            p2.ChangeCharacter(lua.CreateHeadlessCharacter("brawler"));

            physics.Match.IsTrainingMode = true;
            physics.Match.ResetMatch(p1, p2, physics.Projectiles);

            ch.SkillController.ExecuteSkill(p1, "warp_strike");
            for (int tick = 0; tick < 2; tick++)
            {
                physics.StepHeadlessTick(p1, p2, new GameData(p1, p2, new Timer(), lua, cfg, soundHandler: null, services: null));
            }

            FailIf(errors, MathF.Abs(p1.Position.X - 640f) > 2f, $"Expected teleported X ~640, got {p1.Position.X}");
            FailIf(errors, MathF.Abs(p1.PreviousPosition.X - p1.Position.X) > 2f, $"TeleportClean failed to sync PreviousPosition ({p1.PreviousPosition.X}) to Position ({p1.Position.X})");
            FailIf(errors, MathF.Abs((ch.CustomData["did_warp"] ?? 0f) - 1f) > 1e-4f, "Expected CustomData['did_warp'] == 1.");
            FailIf(errors, physics.Projectiles.ActiveProjectiles.Count < 1, "Expected projectile spawned by AXML skill.");
        }
        finally
        {
            PhysicsEngine.BindHeadlessInstance(null);
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.SuppressPresentation = prevSuppress;
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Compiled AXML -> Lua, loaded in headless LuaEngine, executed TeleportClean (synced PreviousPosition) + SpawnProjectile."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test3_AllRealFightersRoundTripAndParity()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        string charDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts", "characters");
        string[] luaFiles = Directory.Exists(charDir) ? Directory.GetFiles(charDir, "*.lua") : Array.Empty<string>();
        Array.Sort(luaFiles, StringComparer.OrdinalIgnoreCase);
        FailIf(errors, luaFiles.Length < 8, $"Expected >= 8 character Lua files, found {luaFiles.Length}");

        var rosterBlockTypes = new HashSet<BlockType>();
        string tempDir = Path.Combine(Path.GetTempPath(), $"2DFighting_RosterIR_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        bool prevHeadless = PhysicsEngine.IsHeadlessThread;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;
        try
        {
            PhysicsEngine.IsHeadlessThread = true;
            PhysicsEngine.SuppressPresentation = true;

            var modMgr = new ModManager(null!);
            var lua = new LuaEngine(modMgr, isHeadless: true);
            lua.Initialize();

            foreach (string path in luaFiles)
            {
                string fileName = Path.GetFileName(path);
                string origLua = File.ReadAllText(path);

                CharacterIr ir1 = translator.LuaToIr(origLua);
                string axml1 = translator.IrToAvaloniaXml(ir1);
                CharacterIr ir2 = translator.AvaloniaXmlToIr(axml1);
                string axml1Loop = translator.IrToAvaloniaXml(ir2);
                string lua2 = translator.IrToLua(ir2);

                CharacterIr ir3 = translator.LuaToIr(lua2);
                string axml2 = translator.IrToAvaloniaXml(ir3);
                CharacterIr ir4 = translator.AvaloniaXmlToIr(axml2);
                string lua3 = translator.IrToLua(ir4);
                string axml3 = translator.IrToAvaloniaXml(translator.LuaToIr(lua3));

                FailIf(errors, axml1 != axml1Loop, $"{fileName}: Tokens -> AXML -> Tokens -> AXML drifted.");
                FailIf(errors, lua2 != lua3, $"{fileName}: Canonical Lua emission drifted between Lua2 and Lua3.");
                FailIf(errors, axml2 != axml3, $"{fileName}: Canonical AXML emission drifted between Axml2 and Axml3.");
                FailIf(errors, translator.ComputeCanonicalHash(ir3) != translator.ComputeCanonicalHash(ir4),
                    $"{fileName}: Canonical IR hash drifted across round-trips.");

                CollectBlockTypes(ir1.OnPassive, rosterBlockTypes);
                foreach (SkillIr sk in ir1.Skills.Values)
                {
                    CollectBlockTypes(sk.OnCustomLogic, rosterBlockTypes);
                    CollectBlockTypes(sk.OnHit, rosterBlockTypes);
                    CollectBlockTypes(sk.OnCounter, rosterBlockTypes);
                    CollectBlockTypes(sk.OnBlockBreak, rosterBlockTypes);
                }

                // Compare headless MoonSharp load of original script vs AXML->Lua2 script
                string roundTripPath = Path.Combine(tempDir, fileName);
                File.WriteAllText(roundTripPath, lua2);

                Character origChar = Character.CreateHeadless(path, lua.ScriptRuntime, modMgr);
                Character rtChar = Character.CreateHeadless(roundTripPath, lua.ScriptRuntime, modMgr);

                FailIf(errors, origChar.Name != rtChar.Name, $"{fileName}: Name mismatch '{origChar.Name}' vs '{rtChar.Name}'");
                FailIf(errors, MathF.Abs(origChar.WalkSpeedPct - rtChar.WalkSpeedPct) > 0.0001f, $"{fileName}: WalkSpeedPct mismatch");
                FailIf(errors, MathF.Abs(origChar.JumpForcePct - rtChar.JumpForcePct) > 0.0001f, $"{fileName}: JumpForcePct mismatch");
                FailIf(errors, origChar.Animations.Count != rtChar.Animations.Count, $"{fileName}: Animations count mismatch {origChar.Animations.Count} vs {rtChar.Animations.Count}");
                FailIf(errors, origChar.Skills.Count != rtChar.Skills.Count, $"{fileName}: Skills count mismatch {origChar.Skills.Count} vs {rtChar.Skills.Count}");
                FailIf(errors, origChar.Renderer.Parts.Count != rtChar.Renderer.Parts.Count, $"{fileName}: Parts count mismatch");

                foreach (var kv in origChar.Skills)
                {
                    if (!rtChar.Skills.TryGetValue(kv.Key, out SkillData? rtSkill))
                    {
                        errors.Add($"{fileName}: Missing round-tripped skill '{kv.Key}'.");
                        continue;
                    }
                    SkillData o = kv.Value;
                    FailIf(errors, o.Damage != rtSkill.Damage, $"{fileName}.{kv.Key}: Damage {o.Damage} vs {rtSkill.Damage}");
                    FailIf(errors, o.TriggerMask != rtSkill.TriggerMask, $"{fileName}.{kv.Key}: TriggerMask {o.TriggerMask} vs {rtSkill.TriggerMask}");
                    FailIf(errors, o.StartupFrames != rtSkill.StartupFrames || o.ActiveFrames != rtSkill.ActiveFrames || o.RecoveryFrames != rtSkill.RecoveryFrames,
                        $"{fileName}.{kv.Key}: Frame data mismatch");
                    FailIf(errors, MathF.Abs(o.CooldownTime - rtSkill.CooldownTime) > 0.0001f, $"{fileName}.{kv.Key}: Cooldown mismatch");
                }
            }
        }
        finally
        {
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.SuppressPresentation = prevSuppress;
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }

        BlockType[] expectedRosterBlocks =
        {
            BlockType.OnFrameEquals,
            BlockType.OnFrameRange,
            BlockType.IfCondition,
            BlockType.LerpPartWindow,
            BlockType.SetPartOffset,
            BlockType.SetShaderUniform,
            BlockType.TeleportClean,
            BlockType.SetCustomData,
            BlockType.SetVelocity,
            BlockType.ApplyHitForce,
            BlockType.SetHitstop,
            BlockType.SpawnProjectile,
            BlockType.SpawnVFX,
            BlockType.PlaySkillSfx,
            BlockType.CameraOrPostFX
        };
        foreach (BlockType bt in expectedRosterBlocks)
        {
            FailIf(errors, !rosterBlockTypes.Contains(bt), $"Expected BlockType.{bt} extracted across real roster scripts.");
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? $"All {luaFiles.Length} fighters round-tripped Lua -> Tokens -> AXML -> Lua with exact fixed-point + MoonSharp parity ({rosterBlockTypes.Count} distinct BlockTypes)."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_DeterminismKeyOrderIndependence()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        CharacterIr BuildWithOrder(bool reverse)
        {
            var ir = new CharacterIr { Name = "Deterministic", Description = "Deterministic test" };
            string[] cKeys = reverse ? new[] { "Z_CONST", "A_CONST" } : new[] { "A_CONST", "Z_CONST" };
            foreach (string k in cKeys) ir.Constants[k] = k == "A_CONST" ? 1.25 : 99.0;

            string[] sKeys = reverse ? new[] { "z_sfx", "a_sfx" } : new[] { "a_sfx", "z_sfx" };
            foreach (string k in sKeys) ir.SfxBank[k] = new SfxDef { Sound = "holy_bell", Pitch = 1.0, Volume = 0.8 };

            string[] pKeys = reverse ? new[] { "weapon", "body" } : new[] { "body", "weapon" };
            foreach (string k in pKeys) ir.Rendering.Parts[k] = new PartIr { Name = k, ZOrder = k == "body" ? 1 : 2 };

            string[] aKeys = reverse ? new[] { "slash", "idle" } : new[] { "idle", "slash" };
            foreach (string k in aKeys) ir.Animations[k] = new AnimationClipIr { Name = k, StartFrame = 0, FrameCount = 1, Speed = 6 };

            string[] skKeys = reverse ? new[] { "z_skill", "a_skill" } : new[] { "a_skill", "z_skill" };
            foreach (string k in skKeys)
            {
                ir.Skills[k] = new SkillIr
                {
                    Name = k,
                    InputTrigger = k == "a_skill" ? "Keys.KeyTop" : "Keys.KeyBottom",
                    Animation = "idle",
                    OnCustomLogic = new List<ActionBlock>
                    {
                        new SpawnVFXBlock
                        {
                            Owner = "player",
                            ConfigFields = reverse
                                ? new Dictionary<string, string> { ["scale"] = "1.5", ["preset"] = "\"Dust\"" }
                                : new Dictionary<string, string> { ["preset"] = "\"Dust\"", ["scale"] = "1.5" }
                        }
                    }
                };
            }
            return ir;
        }

        CharacterIr irA = BuildWithOrder(reverse: false);
        CharacterIr irB = BuildWithOrder(reverse: true);

        FailIf(errors, translator.IrToLua(irA) != translator.IrToLua(irB), "Lua output differed when dictionary keys were inserted in reverse order.");
        FailIf(errors, translator.IrToAvaloniaXml(irA) != translator.IrToAvaloniaXml(irB), "AXML output differed when dictionary keys were inserted in reverse order.");
        string hashA = translator.ComputeCanonicalHash(irA);
        string hashB = translator.ComputeCanonicalHash(irB);
        FailIf(errors, hashA != hashB, $"Canonical hashes differed: {hashA} vs {hashB}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Identical Lua, AXML, and canonical SHA-256 hash ({hashA[..12]}...) across reversed insertion orders."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test5_RawLuaBlockEscapeHatch()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        string src = """
        local Character = {
            name = "EscapeTest",
            description = "Fallback escape test",
            physics = { width_pct = 0.05, height_pct = 0.2, walk_speed_pct = 0.25, jump_force_pct = -0.65, gravity_pct = 1.4, friction = 0.85 },
            rendering = { frame_width = 128, frame_height = 128, parts = {} },
            animations = { idle = { start_frame = 0, frame_count = 1, speed = 6 } },
            skills = {
                weird_move = {
                    input_trigger = Keys.KeyTop,
                    animation = "idle",
                    damage = 5,
                    is_customlogic = true,
                    on_customlogic = function(player, character, dt)
                        local count = 0
                        repeat
                            count = count + 1
                        until count >= 2
                        local a, b = count, count * 2
                        character.CustomData["weird_sum"] = a + b
                    end,
                }
            }
        }
        return Character
        """;

        CharacterIr ir = translator.LuaToIr(src);
        SkillIr sk = ir.Skills["weird_move"];

        RawLuaBlock? repeatRaw = null;
        foreach (ActionBlock b in sk.OnCustomLogic)
        {
            if (b is RawLuaBlock r && r.Source.Contains("repeat", StringComparison.Ordinal))
            {
                repeatRaw = r;
                break;
            }
        }

        FailIf(errors, repeatRaw == null, "Expected repeat..until loop to fall back to RawLuaBlock.");
        if (repeatRaw != null)
        {
            FailIf(errors, repeatRaw.StartLine <= 1 || repeatRaw.EndLine < repeatRaw.StartLine,
                $"Expected valid source line range, got {repeatRaw.StartLine}..{repeatRaw.EndLine}");
        }

        string axml = translator.IrToAvaloniaXml(ir);
        string rtLua = translator.AvaloniaXmlToLua(axml);
        FailIf(errors, !rtLua.Contains("repeat", StringComparison.Ordinal) || !rtLua.Contains("until count >= 2", StringComparison.Ordinal),
            "Round-tripped Lua lost verbatim RawLuaBlock content.");

        // Ensure emitted Lua compiles cleanly in MoonSharp
        var modMgr = new ModManager(null!);
        var luaEngine = new LuaEngine(modMgr, isHeadless: true);
        var loaded = LuaEngine.DoStringSandboxed(luaEngine.ScriptRuntime, rtLua, null, "raw_escape_test");
        FailIf(errors, loaded.Table == null, "Emitted Lua with RawLuaBlock failed to evaluate in MoonSharp.");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"RawLuaBlock preserved repeat..until (lines {repeatRaw?.StartLine}..{repeatRaw?.EndLine}) through AXML round-trip and executed in MoonSharp."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test6_BlockMarkersAndConnectionRules()
    {
        var errors = new List<string>();
        var translator = new CharacterIrTranslator();

        var ir = new CharacterIr
        {
            Name = "MarkerHero",
            Description = "Checks START/END markers and ID preservation",
            Skills = new Dictionary<string, SkillIr>
            {
                ["slash"] = new SkillIr
                {
                    Name = "slash",
                    InputTrigger = "Keys.KeyRight",
                    Animation = "idle",
                    IsCustomLogic = true,
                    OnCustomLogic = new List<ActionBlock>
                    {
                        new OnFrameEqualsBlock
                        {
                            Id = "blk_frame_gate",
                            Frame = 3,
                            Body = new List<ActionBlock>
                            {
                                new SetHitstopBlock { Id = "blk_hitstop_3", Frames = "4" },
                                new TeleportCleanBlock { Id = "blk_tp_clean", Target = "player", X = "500", Y = "420", ZeroVelocity = true }
                            }
                        }
                    }
                }
            }
        };

        string lua1 = translator.IrToLua(ir);
        string axml1 = translator.IrToAvaloniaXml(ir);

        FailIf(errors, !lua1.Contains("-- START ID:blk_frame_gate VisualBlock:OnFrameEquals", StringComparison.Ordinal), "Lua missing START marker for blk_frame_gate.");
        FailIf(errors, !lua1.Contains("-- END ID:blk_frame_gate VisualBlock:OnFrameEquals", StringComparison.Ordinal), "Lua missing END marker for blk_frame_gate.");
        FailIf(errors, !lua1.Contains("-- START ID:blk_tp_clean VisualBlock:TeleportClean", StringComparison.Ordinal), "Lua missing START marker for blk_tp_clean.");
        FailIf(errors, !lua1.Contains("-- END ID:blk_tp_clean VisualBlock:TeleportClean", StringComparison.Ordinal), "Lua missing END marker for blk_tp_clean.");

        FailIf(errors, !axml1.Contains("<!-- START ID:blk_frame_gate VisualBlock:OnFrameEquals -->", StringComparison.Ordinal), "AXML missing START XML comment.");
        FailIf(errors, !axml1.Contains("<!-- END ID:blk_tp_clean VisualBlock:TeleportClean -->", StringComparison.Ordinal), "AXML missing END XML comment.");
        FailIf(errors, !axml1.Contains("Id=\"blk_tp_clean\"", StringComparison.Ordinal), "AXML missing Id attribute on TeleportClean.");

        CharacterIr fromLua = translator.LuaToIr(lua1);
        CharacterIr fromAxml = translator.AvaloniaXmlToIr(axml1);

        FailIf(errors, fromLua.Skills["slash"].OnCustomLogic[0].Id != "blk_frame_gate", "LuaToIr did not preserve outer block Id.");
        var eqLua = (OnFrameEqualsBlock)fromLua.Skills["slash"].OnCustomLogic[0];
        FailIf(errors, eqLua.Body[0].Id != "blk_hitstop_3", "LuaToIr did not preserve nested SetHitstop Id.");
        FailIf(errors, eqLua.Body[1].Id != "blk_tp_clean", "LuaToIr did not preserve nested TeleportClean Id.");

        var eqAxml = (OnFrameEqualsBlock)fromAxml.Skills["slash"].OnCustomLogic[0];
        FailIf(errors, eqAxml.Id != "blk_frame_gate" || eqAxml.Body[1].Id != "blk_tp_clean", "AvaloniaXmlToIr did not preserve block Ids.");

        // Connection rules check
        FailIf(errors, BlockConnectionRules.CanConnect(CallbackContext.OnHit, null, BlockType.OnFrameEquals).Allowed,
            "OnFrameEquals must be rejected inside OnHit.");
        FailIf(errors, BlockConnectionRules.CanConnect(CallbackContext.OnCustomLogic, BlockType.OnFrameEquals, BlockType.OnFrameEquals).Allowed,
            "Nested OnFrameEquals inside OnFrameEquals must be rejected.");
        FailIf(errors, BlockConnectionRules.CanConnect(CallbackContext.OnCustomLogic, BlockType.SpawnProjectile, BlockType.ApplyHitForce, "Trajectory").Allowed,
            "ApplyHitForce must be rejected inside ProjectileTrajectory.");
        FailIf(errors, !BlockConnectionRules.CanConnect(CallbackContext.OnCustomLogic, BlockType.SpawnProjectile, BlockType.ApplyHitForce, "OnHit").Allowed,
            "ApplyHitForce should be allowed inside ProjectileOnHit.");

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified Lua/AXML START/END markers, custom Id preservation, and BlockConnectionRules."
                : string.Join(" | ", errors));
    }
}
