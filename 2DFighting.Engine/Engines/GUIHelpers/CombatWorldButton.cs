using System;
using System.IO;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Engine-only hittable world-space button rendered inside a Camera2D lobby room.
/// Supports mouse clicks, melee/projectile hit triggers, recoil, hit sparks, micro-hitstop, and combat UI audio.
/// </summary>
public sealed class CombatWorldButton : IDisposable
{
    private const float HitCooldownDuration = 0.35f;
    private const float HitFlashDuration = 0.16f;
    private const float MicroHitstopSeconds = 0.03f;
    private const float RecoilDecaySpeed = 18f;

    private float _hoverLerp;
    private float _hitFlashTimer;
    private Vector2 _recoilOffsetPx;

    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string SubLabel { get; set; } = "";
    public LobbyRoom Room { get; set; } = LobbyRoom.Center;
    public Vector2 WorldPositionPct { get; set; }
    public Vector2 SizePct { get; set; }
    public Texture2D? Texture { get; set; }
    public bool OwnsTexture { get; private set; }
    public RenderMaterial Material { get; set; } = new() { ShaderId = BuiltInShaders.UiButtonId };
    public Vector3 AccentColor { get; set; } = new(0.45f, 0.78f, 1.0f);

    public bool IsEnabled { get; set; } = true;
    public bool IsToggle { get; set; }
    public bool IsSelected { get; set; }
    public bool AllowCombatTrigger { get; set; } = true;
    public float HitCooldownTimer { get; set; }
    public bool IsHovered { get; private set; }
    public Action<GameGuiSession>? OnTriggered { get; set; }

    public bool LoadTexture(string relativeOrFullPath, ModManager modManager)
    {
        if (OwnsTexture && Texture is { id: > 0 } oldTex)
            Raylib.UnloadTexture(oldTex);
        Texture = null;
        OwnsTexture = false;

        string? resolved = modManager.ResolveFile(relativeOrFullPath)
                        ?? modManager.ResolveFile("Assets", "UI", relativeOrFullPath)
                        ?? (File.Exists(relativeOrFullPath) ? relativeOrFullPath : null);
        if (resolved == null || !File.Exists(resolved))
            return false;

        Texture2D loaded = Raylib.LoadTexture(resolved);
        if (loaded.id == 0)
            return false;

        Raylib.SetTextureFilter(loaded, TextureFilter.TEXTURE_FILTER_BILINEAR);
        Raylib.SetTextureWrap(loaded, TextureWrap.TEXTURE_WRAP_CLAMP);
        Texture = loaded;
        OwnsTexture = true;
        return true;
    }

    public Rectangle GetWorldBounds()
    {
        float sw = PhysicsEngine.LogicalWidth;
        float sh = PhysicsEngine.LogicalHeight;
        float w = SizePct.X * sw;
        float h = SizePct.Y * sh;
        return new Rectangle((WorldPositionPct.X * sw) - (w * 0.5f), (WorldPositionPct.Y * sh) - (h * 0.5f), w, h);
    }

    public void Update(GuiContext ctx, GameGuiSession session, bool blockMouseInput)
    {
        float dt = ctx.DeltaTime;
        if (HitCooldownTimer > 0f) HitCooldownTimer = MathF.Max(0f, HitCooldownTimer - dt);
        if (_hitFlashTimer > 0f) _hitFlashTimer = MathF.Max(0f, _hitFlashTimer - dt);
        _recoilOffsetPx *= MathF.Exp(-RecoilDecaySpeed * dt);

        bool inRoom = session.Services.CameraManager.CurrentLobbyRoom == Room;
        if (!IsEnabled || !inRoom)
        {
            IsHovered = false;
            _hoverLerp = Math.Clamp(_hoverLerp + (0f - _hoverLerp) * MathF.Min(1f, dt * 14f), 0f, 1f);
            return;
        }

        Rectangle bounds = GetWorldBounds();
        Vector2 worldMouse = ctx.IsHeadless
            ? ctx.Input.MousePosition
            : Raylib.GetScreenToWorld2D(ctx.Input.MousePosition, session.Services.CameraManager.RawCamera);
        IsHovered = !blockMouseInput && !ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(worldMouse, bounds);

        float targetHover = IsHovered ? 1f : 0f;
        _hoverLerp = Math.Clamp(_hoverLerp + (targetHover - _hoverLerp) * MathF.Min(1f, dt * 14f), 0f, 1f);

        if (IsHovered && HitCooldownTimer <= 0f && ctx.Input.TryConsumeClick())
        {
            Trigger(session, isCombatHit: false, hitDir: 0f, impactPos: new Vector2(bounds.x + bounds.width * 0.5f, bounds.y + bounds.height * 0.5f));
            return;
        }

        if (!AllowCombatTrigger || HitCooldownTimer > 0f)
            return;

        Player? p1 = session.Data.Player1;
        if (p1 == null) return;

        if (p1.TryGetHitbox(out Rectangle meleeHb) && Raylib.CheckCollisionRecs(meleeHb, bounds))
        {
            Vector2 impactPos = new(
                (MathF.Max(meleeHb.x, bounds.x) + MathF.Min(meleeHb.x + meleeHb.width, bounds.x + bounds.width)) * 0.5f,
                (MathF.Max(meleeHb.y, bounds.y) + MathF.Min(meleeHb.y + meleeHb.height, bounds.y + bounds.height)) * 0.5f);
            Trigger(session, isCombatHit: true, hitDir: p1.FacingRight ? 1f : -1f, impactPos);
            return;
        }

        var projectiles = session.Services.Projectiles.ActiveProjectiles;
        for (int i = 0; i < projectiles.Count; i++)
        {
            Projectile proj = projectiles[i];
            if (!proj.IsActive || proj.Owner != p1) continue;

            if (Raylib.CheckCollisionRecs(proj.GetHitbox(), bounds))
            {
                float dir = MathF.Abs(proj.Velocity.X) > 1f ? MathF.Sign(proj.Velocity.X) : (proj.FacingRight ? 1f : -1f);
                Vector2 impactPos = proj.Position;
                if (proj.DestroyOnHit) proj.Destroy();
                Trigger(session, isCombatHit: true, hitDir: dir, impactPos);
                return;
            }
        }
    }

    private void Trigger(GameGuiSession session, bool isCombatHit, float hitDir, Vector2 impactPos)
    {
        HitCooldownTimer = HitCooldownDuration;
        _hitFlashTimer = HitFlashDuration;

        if (isCombatHit)
        {
            float sign = hitDir != 0f ? hitDir : 1f;
            _recoilOffsetPx = new Vector2(sign * 10f, -8f);
            session.Services.VFXManager.SpawnPreset(VFXPreset.HitSpark, impactPos, sign >= 0f);
            session.Services.Match.AddHitstop(MicroHitstopSeconds);
            session.Data.SoundHandler?.PlayEx(null, "ui_hit", "sfx_world", pitch: 1.02f, volumeMult: 0.78f);
        }
        else
        {
            _recoilOffsetPx = new Vector2(0f, 4f);
            session.Data.SoundHandler?.PlayEx(null, "ui_click", "sfx_world", pitch: 1.00f, volumeMult: 0.60f);
        }

        OnTriggered?.Invoke(session);
    }

    public void DrawPanel(ShaderManager shaders, bool keepShaderBound)
    {
        if (!Raylib.IsWindowReady()) return;

        Rectangle b = GetWorldBounds();
        Rectangle r = new(b.x + _recoilOffsetPx.X, b.y + _recoilOffsetPx.Y, b.width, b.height);
        float effHover = MathF.Max(_hoverLerp, _hitFlashTimer > 0f ? 1f : 0f);
        Color accentCol = GuiElement.AccentToColor(AccentColor);

        Material.SetVec2("u_Size", r.width, r.height);
        Material.SetFloat("u_Hover", effHover);
        Material.SetFloat("u_Selected", IsSelected ? 1f : 0f);
        Material.SetColor("u_AccentColor", AccentColor.X, AccentColor.Y, AccentColor.Z);

        bool isBuiltIn = string.Equals(Material.ShaderId, BuiltInShaders.UiButtonId, StringComparison.OrdinalIgnoreCase);
        bool started = Material.Begin(shaders);
        if (started)
        {
            Texture2D quadTex = (!isBuiltIn && Texture is { id: > 0 } customTex) ? customTex : SharedTextures.WhitePixel;
            Raylib.DrawTexturePro(quadTex, new Rectangle(0, 0, quadTex.width, quadTex.height), r, Vector2.Zero, 0f, Color.WHITE);

            bool hasInset = isBuiltIn && Texture is { id: > 0 };
            Material.End(shaders, true, keepShaderBound && !hasInset);

            if (hasInset && Texture is { id: > 0 } insetTex)
            {
                Rectangle inset = new(r.x + 3f, r.y + 3f, MathF.Max(2f, r.width - 6f), MathF.Max(2f, r.height - 6f));
                Raylib.DrawTexturePro(insetTex, new Rectangle(0, 0, insetTex.width, insetTex.height), inset, Vector2.Zero, 0f, new Color(255, 255, 255, 215));
            }
            return;
        }

        shaders.EndShader();
        if (Texture is { id: > 0 } fbTex)
            Raylib.DrawTexturePro(fbTex, new Rectangle(0, 0, fbTex.width, fbTex.height), r, Vector2.Zero, 0f, Color.WHITE);
        else
            Raylib.DrawRectangleRec(r, IsHovered ? new Color(50, 52, 68, 235) : new Color(26, 28, 38, 220));

        Material.End(shaders, false, keepShaderBound: false);
        Raylib.DrawRectangleLinesEx(r, IsSelected ? 3f : (effHover > 0.25f ? 2f : 1f), IsSelected ? Color.GOLD : (IsHovered ? accentCol : Color.GRAY));
    }

    public void DrawOverlay(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        Rectangle b = GetWorldBounds();
        Rectangle r = new(b.x + _recoilOffsetPx.X, b.y + _recoilOffsetPx.Y, b.width, b.height);
        Color accentCol = GuiElement.AccentToColor(AccentColor);
        float sh = PhysicsEngine.LogicalHeight;
        bool hasSub = !string.IsNullOrWhiteSpace(SubLabel);

        int mainPref = Math.Max(14, (int)(sh * (hasSub ? 0.023f : 0.026f)));
        int mainFont = ctx.Fonts.FitFontSize(Label, mainPref, 11, MathF.Max(20f, r.width - 14f), out int mainW);
        float mainY = hasSub ? (r.y + r.height * 0.28f - mainFont * 0.45f) : (r.y + (r.height - mainFont) * 0.5f);
        Color mainCol = _hitFlashTimer > 0f ? Color.WHITE : (IsHovered ? Color.GOLD : (IsSelected ? new Color(255, 240, 150, 255) : Color.RAYWHITE));
        ctx.Fonts.DrawTextShadowed(Label, r.x + (r.width - mainW) * 0.5f, mainY, mainFont, mainCol, 1f);

        if (hasSub)
        {
            int subPref = Math.Max(11, (int)(sh * 0.017f));
            int subFont = ctx.Fonts.FitFontSize(SubLabel, subPref, 10, MathF.Max(20f, r.width - 14f), out int subW);
            Color subCol = IsSelected ? accentCol : new Color(185, 200, 220, 240);
            ctx.Fonts.DrawTextShadowed(SubLabel, r.x + (r.width - subW) * 0.5f, r.y + r.height * 0.66f - subFont * 0.4f, subFont, subCol, 1f);
        }

        if (IsToggle)
        {
            float dotR = MathF.Max(3.5f, sh * 0.006f);
            Vector2 dotPos = new(r.x + r.width - dotR * 2.2f, r.y + dotR * 2.2f);
            Raylib.DrawCircleV(dotPos, dotR, IsSelected ? accentCol : new Color(90, 95, 110, 200));
        }
    }

    public void Dispose()
    {
        if (OwnsTexture && Texture is { id: > 0 } tex)
            Raylib.UnloadTexture(tex);
        Texture = null;
        OwnsTexture = false;
    }
}
