using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using MoonSharp.Interpreter;
using Raylib_cs;

public class VFXManager
{
    private static readonly IVFXRenderer SpriteRenderer = new SpriteSheetVFXRenderer();
    private static readonly IVFXRenderer FallbackRenderer = new ShockwaveVFXRenderer();

    private static readonly Dictionary<VFXPreset, VFXPresetDef> Presets = new()
    {
        [VFXPreset.HitSpark]      = new(0.18f, 0.015f, 0.065f, new Color(255, 230, 80, 255),  new Color(255, 100, 0, 255),  new HitSparkVFXRenderer(10, 0.42f, false)),
        [VFXPreset.HeavyHitSpark] = new(0.28f, 0.025f, 0.115f, new Color(255, 255, 160, 255), new Color(255, 45, 0, 255),   new HitSparkVFXRenderer(16, 0.68f, true)),
        [VFXPreset.BlockSpark]    = new(0.20f, 0.020f, 0.075f, new Color(100, 210, 255, 255), new Color(30, 120, 255, 255), new BlockSparkVFXRenderer()),
        [VFXPreset.BlockBreak]    = new(0.36f, 0.030f, 0.140f, new Color(255, 40, 40, 255),   new Color(255, 215, 0, 255),  new HitSparkVFXRenderer(16, 0.68f, true)),
        [VFXPreset.CounterFlash]  = new(0.32f, 0.025f, 0.130f, new Color(255, 255, 255, 255), new Color(0, 240, 255, 255),  new CounterFlashVFXRenderer()),
        [VFXPreset.Shockwave]     = new(0.30f, 0.020f, 0.150f, new Color(220, 240, 255, 255), new Color(120, 180, 255, 255), FallbackRenderer),
        [VFXPreset.Explosion]     = new(0.35f, 0.020f, 0.130f, new Color(255, 180, 40, 255),  new Color(220, 40, 0, 255),   new ExplosionVFXRenderer()),
        [VFXPreset.Dust]          = new(0.25f, 0.012f, 0.045f, new Color(200, 190, 175, 220), new Color(140, 130, 120, 180), new DustVFXRenderer()),
        [VFXPreset.HealGlow]      = new(0.40f, 0.030f, 0.090f, new Color(80, 255, 120, 240),  new Color(30, 200, 80, 200),  new HealGlowVFXRenderer()),
        [VFXPreset.Afterimage]    = new(0.22f, 0.020f, 0.070f, Color.WHITE,                   Color.SKYBLUE,                  FallbackRenderer),
        [VFXPreset.SlashArc]      = new(0.22f, 0.080f, 0.195f, new Color(185, 65, 255, 255),  new Color(12, 6, 30, 255),    new ShaderQuadVFXRenderer(BuiltInShaders.CosmicSlashId)),
    };

    private readonly List<VFXInstance> _activeVfx = new(64);
    private readonly Dictionary<string, Texture2D?> _vfxTextureCache = new(StringComparer.OrdinalIgnoreCase);
    private uint _seedCounter = 1;
    private readonly ModManager _modManager;
    private readonly ShaderManager _shaders;

    public VFXManager(ModManager modManager, ShaderManager shaders)
    {
        _modManager = modManager;
        _shaders = shaders;
    }

    public void Clear() => _activeVfx.Clear();

    public void Update(float dt)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || _activeVfx.Count == 0)
        {
            if (PhysicsEngine.IsTrainingMode && _activeVfx.Count > 0)
                _activeVfx.Clear();
            return;
        }

        for (int i = _activeVfx.Count - 1; i >= 0; i--)
        {
            var vfx = _activeVfx[i];
            vfx.Elapsed += dt;
            vfx.Position += vfx.Velocity * dt;

            if (!vfx.IsActive)
            {
                _activeVfx.RemoveAt(i);
            }
        }
    }

    public VFXInstance? SpawnPreset(
        VFXPreset preset,
        Vector2 position,
        bool facingRight = true,
        Color? customColor = null,
        float scaleMultiplier = 1.0f)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation)
            return null;

        float sh = PhysicsEngine.LogicalHeight;
        VFXPresetDef def = Presets.TryGetValue(preset, out var found) ? found : Presets[VFXPreset.Shockwave];
        Texture2D? sheet = TryGetVFXTexture(preset.ToString());
        bool hasSprite = sheet is { id: > 0 };

        var instance = new VFXInstance
        {
            Preset = preset,
            Position = position,
            FacingRight = facingRight,
            Lifetime = def.Lifetime,
            StartRadiusPx = def.StartRadiusPct * sh * scaleMultiplier,
            EndRadiusPx = def.EndRadiusPct * sh * scaleMultiplier,
            PrimaryColor = customColor ?? def.PrimaryColor,
            SecondaryColor = def.SecondaryColor,
            SpriteSheet = sheet,
            FrameWidth = 128,
            FrameHeight = 128,
            FrameCount = hasSprite ? Math.Max(1, sheet!.Value.width / 128) : 0,
            Seed = unchecked(_seedCounter++),
            Renderer = hasSprite ? SpriteRenderer : def.Renderer
        };

        _activeVfx.Add(instance);
        return instance;
    }

    /// <summary>
    /// Lua-accessible factory: SpawnVFX(player, { preset = "Explosion", x_offset_pct = 0.08, y_offset_pct = 0.0, scale = 1.2, color = {255, 0, 128}, shader = "cosmic_slash" })
    /// </summary>
    public void SpawnFromLua(Player owner, Table config)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || owner == null)
            return;

        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float dir = owner.FacingRight ? 1f : -1f;

        bool spawnAtTarget = config.Get("spawn_at_target").CastToBool();
        Player anchor = (spawnAtTarget && owner.TargetOpponent != null) ? owner.TargetOpponent : owner;

        float offXPct = (float)(config.Get("x_offset_pct").CastToNumber() ?? 0.0);
        float offYPct = (float)(config.Get("y_offset_pct").CastToNumber() ?? 0.0);
        Vector2 pos = new Vector2(anchor.Position.X + (dir * offXPct * sw), anchor.Position.Y + (offYPct * sh));

        string presetStr = config.Get("preset").String ?? config.Get("type").String ?? "Shockwave";
        if (!Enum.TryParse<VFXPreset>(presetStr, ignoreCase: true, out var preset))
            preset = VFXPreset.Shockwave;

        float scale = (float)(config.Get("scale").CastToNumber() ?? 1.0);
        float lifetime = (float)(config.Get("lifetime").CastToNumber() ?? 0.0);

        Color? customCol = null;
        var colTbl = config.Get("color").Table;
        if (colTbl != null)
        {
            customCol = new Color(
                (int)(colTbl.Get(1).CastToNumber() ?? 255),
                (int)(colTbl.Get(2).CastToNumber() ?? 255),
                (int)(colTbl.Get(3).CastToNumber() ?? 255),
                255);
        }

        VFXInstance? instance = SpawnPreset(preset, pos, owner.FacingRight, customCol, scale);
        if (instance == null) return;

        if (lifetime > 0f) instance.Lifetime = lifetime;
        instance.RotationDeg = (float)(config.Get("rotation").CastToNumber() ?? 0.0);
        instance.FlipY = config.Get("flip_y").CastToBool();

        string? customSprite = config.Get("sprite").String;
        if (!string.IsNullOrEmpty(customSprite) && TryGetVFXTexture(customSprite) is { id: > 0 } tex)
        {
            instance.SpriteSheet = tex;
            instance.FrameWidth = Math.Max(1, (int)(config.Get("frame_width").CastToNumber() ?? 128));
            instance.FrameHeight = Math.Max(1, (int)(config.Get("frame_height").CastToNumber() ?? 128));
            instance.FrameCount = Math.Max(1, tex.width / instance.FrameWidth);
            instance.Renderer = SpriteRenderer;
        }

        string? shaderId = config.Get("shader").String;
        if (!string.IsNullOrEmpty(shaderId))
            instance.Renderer = new ShaderQuadVFXRenderer(shaderId);
    }

    public void Draw()
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || _activeVfx.Count == 0)
            return;

        _shaders.EndShader();
        float sh = PhysicsEngine.LogicalHeight;
        BlendMode activeBlend = BlendMode.BLEND_ALPHA;

        try
        {
            for (int i = 0; i < _activeVfx.Count; i++)
            {
                VFXInstance vfx = _activeVfx[i];
                IVFXRenderer renderer = vfx.Renderer ?? FallbackRenderer;
                BlendMode desiredBlend = renderer.PreferredBlendMode;

                if (desiredBlend != activeBlend)
                {
                    if (activeBlend != BlendMode.BLEND_ALPHA)
                        Raylib.EndBlendMode();
                    if (desiredBlend != BlendMode.BLEND_ALPHA)
                        Raylib.BeginBlendMode(desiredBlend);
                    activeBlend = desiredBlend;
                }

                var ctx = new VFXRenderContext(vfx, sh, PhysicsEngine.GetEffectiveGroundY(vfx.Position), _shaders);
                renderer.Draw(in ctx);
            }
        }
        finally
        {
            if (activeBlend != BlendMode.BLEND_ALPHA)
                Raylib.EndBlendMode();
            _shaders.EndShader();
        }
    }

    private Texture2D? TryGetVFXTexture(string name)
    {
        if (_vfxTextureCache.TryGetValue(name, out Texture2D? cached))
            return cached;

        string? resolved = _modManager.ResolveFile("Assets", "VFX", $"{name}.png")
                        ?? _modManager.ResolveFile("Assets", "VFX", $"{name.ToLowerInvariant()}.png");

        if (resolved != null && File.Exists(resolved))
        {
            Texture2D tex = Raylib.LoadTexture(resolved);
            if (tex.id > 0)
            {
                Raylib.SetTextureFilter(tex, TextureFilter.TEXTURE_FILTER_BILINEAR);
                Raylib.SetTextureWrap(tex, TextureWrap.TEXTURE_WRAP_CLAMP);
            }
            _vfxTextureCache[name] = tex;
            return tex;
        }

        _vfxTextureCache[name] = null;
        return null;
    }

    public void Dispose()
    {
        foreach (var tex in _vfxTextureCache.Values)
        {
            if (tex.HasValue && tex.Value.id > 0)
                Raylib.UnloadTexture(tex.Value);
        }
        _vfxTextureCache.Clear();
        _activeVfx.Clear();
    }
}
