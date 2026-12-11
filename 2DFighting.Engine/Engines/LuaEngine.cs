using System.Numerics;
using MoonSharp.Interpreter;
using MoonSharp.Interpreter.Interop;
using MoonSharp.Interpreter.Loaders;

[Flags]
public enum ActionButtonMask
{
    None = 0,
    KeyTop = 1 << 0,
    KeyBottom = 1 << 1,
    KeyLeft = 1 << 2,
    KeyRight = 1 << 3
}

public class LuaEngine
{
    public const CoreModules SandboxedCoreModules =
        CoreModules.Basic |
        CoreModules.Table |
        CoreModules.TableIterators |
        CoreModules.String |
        CoreModules.Math |
        CoreModules.Bit32 |
        CoreModules.Metatables |
        CoreModules.ErrorHandling;

    public const long MaxLoadInstructions = 500_000;
    public const long MaxTickInstructions = 50_000;

    private static readonly string RootPath = AppDomain.CurrentDomain.BaseDirectory;
    private static readonly object _userDataLock = new();
    private static bool _typesRegistered = false;

    public Script ScriptRuntime { get; }
    private readonly Dictionary<string, Character> _characterCache = new(StringComparer.OrdinalIgnoreCase);

    private static void EnsureTypesRegistered()
    {
        if (_typesRegistered) return;
        lock (_userDataLock)
        {
            if (_typesRegistered) return;
            if (UserData.RegistrationPolicy == null ||
                ReferenceEquals(UserData.RegistrationPolicy, InteropRegistrationPolicy.Automatic) ||
                UserData.RegistrationPolicy.GetType().Name.Contains("Automatic", StringComparison.OrdinalIgnoreCase))
            {
                UserData.RegistrationPolicy = InteropRegistrationPolicy.Default;
            }
            UserData.RegisterType<Character>();
            UserData.RegisterType<Player>();
            UserData.RegisterType<SkillData>();
            UserData.RegisterType<LuaFloatStore>();
            UserData.RegisterType<PhysicsEngine>();
            UserData.RegisterType<Projectile>();
            UserData.RegisterType<Vector2>();
            UserData.RegisterType<RenderMaterial>();
            UserData.RegisterType(typeof(PostFXManager));
            UserData.RegisterType<Scene>();
            UserData.RegisterType<SceneLayer>();
            _typesRegistered = true;
        }
    }

    private readonly EngineServices? _services;
    private readonly ModManager _modManager;
    private bool _preludeRegistered = false;

    public LuaEngine(EngineServices services)
        : this(services, services.ModManager, isHeadless: false)
    {
    }

    public LuaEngine(ModManager modManager, bool isHeadless = true)
        : this(null, modManager, isHeadless)
    {
    }

    private LuaEngine(EngineServices? services, ModManager modManager, bool isHeadless)
    {
        _services = services;
        _modManager = modManager;
        EnsureTypesRegistered();

        ScriptRuntime = new Script(SandboxedCoreModules);
        ScriptRuntime.Options.ScriptLoader = new DisabledScriptLoader();
        ScriptRuntime.Options.DebugPrint = _ => { };
        ScriptRuntime.DebuggerEnabled = false;

        ScriptRuntime.Globals["PhysicsEngine"] = UserData.CreateStatic<PhysicsEngine>();
        ScriptRuntime.Globals["NewVec2"] = (Func<float, float, Vector2>)((x, y) => new Vector2(x, y));
        ScriptRuntime.Globals["ApplyHitForce"] = (Action<Player, Player, int, float, float>)PhysicsEngine.ApplyHitForce;
        ScriptRuntime.Globals["ApplyLaunchForce"] = (Action<Player, Player, int, float, float, float>)PhysicsEngine.ApplyLaunchForce;
        ScriptRuntime.Globals["create_projectile"] = (Func<Player, Vector2, Vector2, DynValue?, DynValue?, Projectile>)ProjectileFactory.CreateShorthand;
        ScriptRuntime.Globals["CreateProjectile"] = (Func<Player, Table, Projectile>)((owner, cfg) => ProjectileFactory.CreateFromTable(owner, cfg, _modManager));

        if (isHeadless || _services == null)
        {
            ScriptRuntime.Globals["PlaySound"] = (Action<Player?, DynValue>)((_, _) => { });
            ScriptRuntime.Globals["TriggerAudioDuck"] = (Action<float, int, float>)((_, _, _) => { });
            ScriptRuntime.Globals["SetAudioBusVolume"] = (Action<string, float>)((_, _) => { });
            ScriptRuntime.Globals["SetAudioBusLowPass"] = (Action<string, float>)((_, _) => { });
            ScriptRuntime.Globals["Log"] = (Action<DynValue>)(_ => { });
            ScriptRuntime.Globals["EnablePostFX"] = (Action<string, int>)((_, _) => { });
            ScriptRuntime.Globals["DisablePostFX"] = (Action<string>)(_ => { });
            ScriptRuntime.Globals["SetPostFXFloat"] = (Action<string, string, float>)((_, _, _) => { });
            ScriptRuntime.Globals["SetPostFXVec2"] = (Action<string, string, float, float>)((_, _, _, _) => { });
            ScriptRuntime.Globals["SetPostFXColor"] = (Action<string, string, float, float, float>)((_, _, _, _, _) => { });
            ScriptRuntime.Globals["TriggerScreenShake"] = (Action<float, float, int>)((_, _, _) => { });
            ScriptRuntime.Globals["TriggerImpactFrame"] = (Action<int, int>)((_, _) => { });
            ScriptRuntime.Globals["TriggerPaletteShift"] = (Action<float, float, float, float, int, float>)((_, _, _, _, _, _) => { });
            ScriptRuntime.Globals["TriggerGravityPinch"] = (Action<float, int, float, float, float>)((_, _, _, _, _) => { });
            ScriptRuntime.Globals["SetHitstop"] = (Action<float>)(_ => { });
            ScriptRuntime.Globals["SpawnVFX"] = (Action<Player, Table>)((_, _) => { });
            ScriptRuntime.Globals["AddSceneLayer"] = (Func<string, string?, string?, bool, SceneLayer?>)((_, _, _, _) => null);
            ScriptRuntime.Globals["GetSceneLayer"] = (Func<string, SceneLayer?>)(_ => null);
            ScriptRuntime.Globals["SetSceneLayerTexture"] = (Action<string, string>)((_, _) => { });
            ScriptRuntime.Globals["SetSceneLayerShader"] = (Action<string, string>)((_, _) => { });
            ScriptRuntime.Globals["SetSceneLayerFloat"] = (Action<string, string, float>)((_, _, _) => { });
            ScriptRuntime.Globals["SetSceneLayerVec2"] = (Action<string, string, float, float>)((_, _, _, _) => { });
            ScriptRuntime.Globals["SetSceneLayerColor"] = (Action<string, string, float, float, float>)((_, _, _, _, _) => { });
            ScriptRuntime.Globals["SetSceneLayerTint"] = (Action<string, int, int, int, int>)((_, _, _, _, _) => { });
            ScriptRuntime.Globals["TriggerCameraFocus"] = (Action<float, float, float, float>)((_, _, _, _) => { });
            ScriptRuntime.Globals["ClearCameraFocus"] = (Action)(() => { });
            ScriptRuntime.Globals["SetCameraZoomLimits"] = (Action<float, float>)((_, _) => { });
            ScriptRuntime.Globals["GetCameraZoom"] = (Func<float>)(() => 1f);
        }
        else
        {
            ScriptRuntime.Globals["PlaySound"] = (Action<Player?, DynValue>)((p, cfg) => _services!.Sound?.PlayFromLua(p, cfg));
            ScriptRuntime.Globals["TriggerAudioDuck"] = (Action<float, int, float>)((gain, frames, recovery) => _services!.Sound?.TriggerDuckFromLua(gain, frames, recovery));
            ScriptRuntime.Globals["SetAudioBusVolume"] = (Action<string, float>)((bus, vol) => _services!.Sound?.SetBusVolumeFromLua(bus, vol));
            ScriptRuntime.Globals["SetAudioBusLowPass"] = (Action<string, float>)((bus, hz) => _services!.Sound?.SetBusLowPassFromLua(bus, hz));

            ScriptRuntime.Globals["Log"] = (Action<DynValue>)(msg =>
            {
                if (PhysicsEngine.IsPresentationSuppressed) return;
                DiagnosticsLogger.LogSilentIssueOnce(
                    $"lua_log_{Guid.NewGuid()}",
                    msg.ToPrintString(),
                    LogSeverity.Info
                );
            });

            ScriptRuntime.Globals["EnablePostFX"] = (Action<string, int>)_services!.PostFXManager.EnablePassFromLua;
            ScriptRuntime.Globals["DisablePostFX"] = (Action<string>)_services!.PostFXManager.DisablePassFromLua;
            ScriptRuntime.Globals["SetPostFXFloat"] = (Action<string, string, float>)_services!.PostFXManager.SetUniformFloatFromLua;
            ScriptRuntime.Globals["SetPostFXVec2"] = (Action<string, string, float, float>)_services!.PostFXManager.SetUniformVec2FromLua;
            ScriptRuntime.Globals["SetPostFXColor"] = (Action<string, string, float, float, float>)_services!.PostFXManager.SetUniformColorFromLua;
            ScriptRuntime.Globals["TriggerScreenShake"] = (Action<float, float, int>)_services!.PostFXManager.TriggerScreenShakeFromLua;
            ScriptRuntime.Globals["TriggerImpactFrame"] = (Action<int, int>)_services!.PostFXManager.TriggerImpactFrameFromLua;
            ScriptRuntime.Globals["TriggerPaletteShift"] = (Action<float, float, float, float, int, float>)_services!.PostFXManager.TriggerPaletteShiftFromLua;
            ScriptRuntime.Globals["TriggerGravityPinch"] = (Action<float, int, float, float, float>)_services!.PostFXManager.TriggerGravityPinchFromLua;
            ScriptRuntime.Globals["SetHitstop"] = (Action<float>)(frames =>
            {
                if (!PhysicsEngine.IsPresentationSuppressed)
                    PhysicsEngine.HitstopTimer = MathF.Max(PhysicsEngine.HitstopTimer, frames * Timer.FixedDeltaTime);
            });

            ScriptRuntime.Globals["SpawnVFX"] = (Action<Player, Table>)_services!.VFXManager.SpawnFromLua;

            ScriptRuntime.Globals["AddSceneLayer"] = (Func<string, string?, string?, bool, SceneLayer?>)_services!.SceneManager.AddLayerFromLua;
            ScriptRuntime.Globals["GetSceneLayer"] = (Func<string, SceneLayer?>)_services!.SceneManager.GetLayerFromLua;
            ScriptRuntime.Globals["SetSceneLayerTexture"] = (Action<string, string>)_services!.SceneManager.SetLayerTextureFromLua;
            ScriptRuntime.Globals["SetSceneLayerShader"] = (Action<string, string>)_services!.SceneManager.SetLayerShaderFromLua;
            ScriptRuntime.Globals["SetSceneLayerFloat"] = (Action<string, string, float>)_services!.SceneManager.SetLayerFloatFromLua;
            ScriptRuntime.Globals["SetSceneLayerVec2"] = (Action<string, string, float, float>)_services!.SceneManager.SetLayerVec2FromLua;
            ScriptRuntime.Globals["SetSceneLayerColor"] = (Action<string, string, float, float, float>)_services!.SceneManager.SetLayerColorFromLua;
            ScriptRuntime.Globals["SetSceneLayerTint"] = (Action<string, int, int, int, int>)_services!.SceneManager.SetLayerTintFromLua;

            ScriptRuntime.Globals["TriggerCameraFocus"] = (Action<float, float, float, float>)_services!.CameraManager.TriggerFocusFromLua;
            ScriptRuntime.Globals["ClearCameraFocus"] = (Action)_services!.CameraManager.ClearFocusFromLua;
            ScriptRuntime.Globals["SetCameraZoomLimits"] = (Action<float, float>)_services!.CameraManager.SetZoomLimitsFromLua;
            ScriptRuntime.Globals["GetCameraZoom"] = (Func<float>)_services!.CameraManager.GetZoomFromLua;
        }

        ScriptRuntime.Globals["SetHitbox"] = (Action<SkillData, float, float, float, float>)((skill, xOffsetPct, yOffsetPct, widthPct, heightPct) =>
        {
            skill.SetHitbox(xOffsetPct, yOffsetPct, widthPct, heightPct);
        });

        ScriptRuntime.Globals["__det_random"] = (Func<DynValue, DynValue, double>)((arg1, arg2) =>
        {
            if (arg1.IsNil())
                return (double)PhysicsEngine.NextRandomFloat();

            int first = (int)Math.Floor(arg1.CastToNumber() ?? 1.0);
            if (arg2.IsNil())
            {
                if (first < 1) return 1.0;
                return PhysicsEngine.NextRandomRange(1, first);
            }

            int second = (int)Math.Floor(arg2.CastToNumber() ?? first);
            if (second < first) return first;
            return PhysicsEngine.NextRandomRange(first, second);
        });

        ScriptRuntime.Globals["__det_randomseed"] = (Action<double>)(seedVal =>
        {
            PhysicsEngine.SeedRng(unchecked((uint)Math.Floor(seedVal)));
        });

        RegisterKeysAndTrajectoriesEnvironment();
    }

    public void Initialize()
    {
        string charPath = Path.Combine(RootPath, "Scripts", "characters");
        if (!Directory.Exists(charPath))
        {
            Directory.CreateDirectory(charPath);
        }
        RegisterKeysAndTrajectoriesEnvironment();
    }

    private void RegisterKeysAndTrajectoriesEnvironment()
    {
        if (_preludeRegistered) return;
        _preludeRegistered = true;

        string helperScript = @"
            if math ~= nil then
                math.random = function(m, n)
                    return __det_random(m, n)
                end
                math.randomseed = function(seed)
                    __det_randomseed(seed or 1)
                end
            end

            function Clamp(v, lo, hi)
                if v < lo then return lo end
                if v > hi then return hi end
                return v
            end

            function Lerp(a, b, t)
                return a + (b - a) * Clamp(t, 0.0, 1.0)
            end

            function SmoothStep(t)
                t = Clamp(t, 0.0, 1.0)
                return t * t * (3.0 - 2.0 * t)
            end

            function LerpPart(character, name, x0, y0, r0, x1, y1, r1, t)
                local s = SmoothStep(t)
                character:SetPartOffset(name, Lerp(x0, x1, s), Lerp(y0, y1, s), Lerp(r0, r1, s))
            end

            function FacingDir(player)
                return player.FacingRight and 1 or -1
            end

            function PlaySkillSfx(player, entry, overrides)
                if entry == nil then return end
                local payload = {}
                for k, v in pairs(entry) do
                    payload[k] = v
                end
                payload.sound         = payload.sound or payload.name or payload.synth
                payload.pitch         = payload.pitch         or 1.0
                payload.volume        = payload.volume        or 0.85
                payload.pitch_jitter  = payload.pitch_jitter  or 0.04
                payload.volume_jitter = payload.volume_jitter or 0.05
                if overrides ~= nil then
                    for k, v in pairs(overrides) do
                        payload[k] = v
                    end
                end
                PlaySound(player, payload)
            end

            local meta = {}
            meta.__add = function(a, b)
                local v1 = type(a) == 'table' and a.value or a
                local v2 = type(b) == 'table' and b.value or b
                local result = { value = (v1 + v2) }
                setmetatable(result, meta)
                return result
            end

            local function makeKey(val)
                local t = { value = val }
                setmetatable(t, meta)
                return t
            end

            Keys = {
                KeyTop    = makeKey(1),   -- 1 << 0
                KeyBottom = makeKey(2),   -- 1 << 1
                KeyLeft   = makeKey(4),   -- 1 << 2
                KeyRight  = makeKey(8),   -- 1 << 3
            }

            Trajectories = {
                Linear = function()
                    return function(proj, dt) end
                end,

                SineWave = function(amplitudePx, frequency)
                    return function(proj, dt)
                        local vy = math.cos(proj.ElapsedTime * frequency) * amplitudePx
                        proj:SetVelocity(proj.VelX, vy)
                    end
                end,

                Gravity = function(gravityPxPerSec, bounceFactor)
                    return function(proj, dt)
                        local vy = proj.VelY + (gravityPxPerSec * dt)
                        local groundY = proj.GroundY - (proj.Height * 0.5)
                        if proj.PosY >= groundY and vy > 0 then
                            if bounceFactor and bounceFactor > 0 then
                                vy = -vy * bounceFactor
                            else
                                proj:Destroy()
                                return
                            end
                        end
                        proj:SetVelocity(proj.VelX, vy)
                    end
                end,

                Boomerang = function(turnAroundTime, accelPx)
                    local flipped = false
                    return function(proj, dt)
                        local dir = proj.FacingRight and 1 or -1
                        local vx = proj.VelX - (dir * accelPx * dt)
                        proj:SetVelocity(vx, proj.VelY)
                        if not flipped and proj.ElapsedTime >= turnAroundTime then
                            flipped = true
                            proj:ResetHit()
                        end
                    end
                end,

                Homing = function(turnRate)
                    return function(proj, dt)
                        local target = proj.Target
                        if target == nil then return end
                        local dy = target.PosY - proj.PosY
                        local vy = proj.VelY + (dy * turnRate * dt)
                        proj:SetVelocity(proj.VelX, vy)
                    end
                end
            }
        ";
        DoStringSandboxed(ScriptRuntime, helperScript, null, "engine_helpers", MaxLoadInstructions);
    }

    /// <summary>
    /// Compiles and executes a Lua chunk under an instruction cap so runaway loops throw ScriptRuntimeException.
    /// </summary>
    public static DynValue DoStringSandboxed(
        Script script,
        string code,
        Table? globalContext = null,
        string? codeFriendlyName = null,
        long maxInstructions = MaxLoadInstructions)
    {
        DynValue chunk = script.LoadString(code, globalContext, codeFriendlyName);
        return ExecuteWithInstructionLimit(script, chunk, maxInstructions);
    }

    /// <summary>
    /// Invokes a Lua function DynValue under a per-call instruction cap.
    /// </summary>
    public static DynValue CallSandboxed(
        DynValue? function,
        long maxInstructions,
        params object[] args)
    {
        if (function == null || function.Type != DataType.Function || function.Function == null)
            return DynValue.Nil;

        Script? ownerScript = function.Function.OwnerScript;
        if (ownerScript == null)
            return DynValue.Nil;

        return ExecuteWithInstructionLimit(ownerScript, function, maxInstructions, args);
    }

    public static DynValue ExecuteWithInstructionLimit(
        Script script,
        DynValue function,
        long maxInstructions,
        params object[] args)
    {
        if (function == null || function.Type != DataType.Function)
            return DynValue.Nil;

        DynValue coVal = script.CreateCoroutine(function);
        Coroutine co = coVal.Coroutine;
        co.AutoYieldCounter = maxInstructions;

        DynValue result = args.Length > 0 ? co.Resume(args) : co.Resume();
        if (co.State == CoroutineState.ForceSuspended || result.Type == DataType.YieldRequest)
        {
            throw new ScriptRuntimeException($"Lua instruction limit ({maxInstructions}) exceeded.");
        }
        return result;
    }

    private sealed class DisabledScriptLoader : IScriptLoader
    {
        public object LoadFile(string file, Table globalContext) =>
            throw new ScriptRuntimeException("File loading is disabled in the Lua sandbox.");

        public string ResolveFileName(string filename, Table globalContext) =>
            throw new ScriptRuntimeException("File path resolution is disabled in the Lua sandbox.");

        public string ResolveModuleName(string modname, Table globalContext) =>
            throw new ScriptRuntimeException("Module loading is disabled in the Lua sandbox.");
    }

    public Character CreateCharacter(string characterId, int slot = 0, bool skipGpuAssets = false)
    {
        bool skipGpu = skipGpuAssets || PhysicsEngine.IsPresentationSuppressed;
        string cacheKey = $"{characterId}_{slot}";
        if (_characterCache.TryGetValue(cacheKey, out Character? cached))
        {
            if (!skipGpu)
                cached.EnsureTexturesLoaded();
            cached.ResetCombatState();
            return cached;
        }

        string? resolvedPath = _modManager.ResolveCharacterScript(characterId)
            ?? Path.Combine(RootPath, "Scripts", "characters", $"{characterId}.lua");

        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Character script '{characterId}.lua' not found.");

        var character = new Character(resolvedPath, ScriptRuntime, _modManager, skipGpuAssets: skipGpu);
        _characterCache[cacheKey] = character;
        return character;
    }

    public Character CreateHeadlessCharacter(string characterId)
    {
        string? resolvedPath = _modManager.ResolveCharacterScript(characterId)
            ?? Path.Combine(RootPath, "Scripts", "characters", $"{characterId}.lua");

        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Character script '{characterId}.lua' not found.");

        return Character.CreateHeadless(resolvedPath, ScriptRuntime, _modManager);
    }

    public Character CreateCharacterFromPath(string resolvedPath, int slot = 1, bool applyStoredBalance = false)
    {
        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Character script '{resolvedPath}' not found.");

        string charId = Path.GetFileNameWithoutExtension(resolvedPath).ToLowerInvariant();
        string cacheKey = $"net_{charId}_{slot}_{resolvedPath}";
        if (_characterCache.TryGetValue(cacheKey, out Character? cached))
        {
            cached.EnsureTexturesLoaded();
            cached.ResetCombatState();
            return cached;
        }

        var character = Character.CreateFromPath(resolvedPath, ScriptRuntime, _modManager, applyStoredBalance);
        _characterCache[cacheKey] = character;
        return character;
    }

    public void ClearCharacterCache() => _characterCache.Clear();
}