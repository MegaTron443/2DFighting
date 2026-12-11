using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using MoonSharp.Interpreter;
using Raylib_cs;

[MoonSharpUserData]
public class Projectile
{
    private static readonly Dictionary<string, Texture2D> _spriteCache = new(StringComparer.OrdinalIgnoreCase);

    public static Texture2D? LoadSprite(string? path)
    {
        if (PhysicsEngine.IsPresentationSuppressed) return null;
        if (string.IsNullOrWhiteSpace(path)) return null;

        if (_spriteCache.TryGetValue(path, out Texture2D cached))
            return cached.id != 0 ? cached : null;

        if (!File.Exists(path))
        {
            DiagnosticsLogger.LogSilentIssueOnce($"proj_tex_missing_{path}", $"Projectile sprite not found: {path}", LogSeverity.Warning);
            _spriteCache[path] = default;
            return null;
        }

        Texture2D tex = Raylib.LoadTexture(path);
        Raylib.SetTextureFilter(tex, TextureFilter.TEXTURE_FILTER_BILINEAR);
        _spriteCache[path] = tex;
        return tex;
    }

    public static void UnloadAllSprites()
    {
        foreach (var tex in _spriteCache.Values)
        {
            if (tex.id > 0)
                Raylib.UnloadTexture(tex);
        }
        _spriteCache.Clear();
    }

    public Player Owner { get; }
    public Player Target { get; }

    public Vector2 Position;
    public Vector2 PreviousPosition;
    public Vector2 Velocity;

    public float PosX => Position.X;
    public float PosY => Position.Y;
    public float VelX => Velocity.X;
    public float VelY => Velocity.Y;
    public float GroundY => PhysicsEngine.GetEffectiveGroundY(Position);

    public float WidthPct { get; set; } = 0.035f;
    public float HeightPct { get; set; } = 0.055f;

    public int Damage { get; set; } = 12;
    public float HitStun { get; set; } = 0.30f;
    public float KnockbackPct { get; set; } = 0.15f;
    public AttackHeight attackHeight { get; set; } = AttackHeight.Mid;

    public float ElapsedTime { get; private set; } = 0f;
    public float Lifetime { get; set; } = 3.0f;
    public bool DestroyOnHit { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public bool HasHit { get; set; } = false;
    public bool FacingRight { get; set; } = true;
    public bool IsBlockBreak { get; set; } = false;

    public Color FillColor { get; set; } = new Color(255, 140, 0, 220);
    public Color BorderColor { get; set; } = Color.YELLOW;
    public RenderMaterial Material { get; } = new();
    public bool RotateToVelocity { get; set; } = true;
    public float SpinSpeed { get; set; } = 0f; // Degrees per second (for spinning projectiles)

    public string? SpritePath { get; set; }
    public Texture2D? SpriteTexture { get; set; }

    public DynValue? Trajectory { get; set; }
    public DynValue? OnHit { get; set; }

    public float Width => WidthPct * PhysicsEngine.ViewportWidth;
    public float Height => HeightPct * PhysicsEngine.ViewportHeight;

    public Projectile CloneForSnapshot()
    {
        return new Projectile(Owner, Target, Position, Velocity)
        {
            PreviousPosition = PreviousPosition,
            WidthPct = WidthPct,
            HeightPct = HeightPct,
            Damage = Damage,
            HitStun = HitStun,
            KnockbackPct = KnockbackPct,
            attackHeight = attackHeight,
            ElapsedTime = ElapsedTime,
            Lifetime = Lifetime,
            DestroyOnHit = DestroyOnHit,
            IsActive = IsActive,
            HasHit = HasHit,
            FacingRight = FacingRight,
            IsBlockBreak = IsBlockBreak,
            FillColor = FillColor,
            BorderColor = BorderColor,
            RotateToVelocity = RotateToVelocity,
            SpinSpeed = SpinSpeed,
            SpritePath = SpritePath,
            SpriteTexture = SpriteTexture,
            Trajectory = Trajectory,
            OnHit = OnHit
        };
    }

    public Projectile(Player owner, Player target, Vector2 spawnPos, Vector2 initialVelocity)
    {
        Owner = owner;
        Target = target;
        Position = spawnPos;
        PreviousPosition = spawnPos;
        Velocity = initialVelocity;
        FacingRight = owner.FacingRight;
        owner.JustExecutedAction = GameAction.ProjectileAttack;
    }

    public void SavePreviousState()
    {
        PreviousPosition = Position;
    }

    public void Translate(float dx, float dy)
    {
        Position.X += dx;
        Position.Y += dy;
    }

    public void SetVelocity(float vx, float vy)
    {
        Velocity.X = vx;
        Velocity.Y = vy;
    }

    public void ResetHit()
    {
        HasHit = false;
    }

    public void Destroy()
    {
        IsActive = false;
    }

    public void Update(float dt)
    {
        if (!IsActive) return;

        ElapsedTime += dt;
        if (ElapsedTime >= Lifetime)
        {
            IsActive = false;
            return;
        }

        // Custom Lua trajectory callback: function(proj, dt)
        if (Trajectory != null && Trajectory.Type == DataType.Function)
        {
            try
            {
                LuaEngine.CallSandboxed(Trajectory, LuaEngine.MaxTickInstructions, this, dt);
            }
            catch (ScriptRuntimeException ex)
            {
                DiagnosticsLogger.LogSilentIssueOnce($"lua_proj_traj_{Owner?.CurrentCharacter?.CharacterId}", $"Projectile trajectory error: {ex.DecoratedMessage}", LogSeverity.Error);
                IsActive = false;
                return;
            }
        }

        Position += Velocity * dt;

        float sw = PhysicsEngine.ViewportWidth;
        Rectangle? sceneBounds = PhysicsEngine.GetCurrentSceneBounds();
        float leftLimit = (sceneBounds?.x ?? 0f) - (sw * 0.25f);
        float rightLimit = (sceneBounds.HasValue ? sceneBounds.Value.x + sceneBounds.Value.width : sw) + (sw * 0.25f);
        if (Position.X < leftLimit || Position.X > rightLimit)
        {
            IsActive = false;
        }
    }

    public Rectangle GetHitbox()
    {
        float w = Width;
        float h = Height;
        return new Rectangle(Position.X - (w / 2f), Position.Y - (h / 2f), w, h);
    }

    public Rectangle GetRenderHitbox(float alpha)
    {
        Vector2 renderPos = Vector2.Lerp(PreviousPosition, Position, alpha);
        float w = Width;
        float h = Height;
        return new Rectangle(renderPos.X - (w / 2f), renderPos.Y - (h / 2f), w, h);
    }

    public void Draw(float alpha, ShaderManager shaders)
    {
        if (!IsActive) return;

        Rectangle dst = GetRenderHitbox(alpha);

        // Debug mode: plain rectangle hitbox
        if (Character.ShowDebugBoxes)
        {
            Raylib.DrawRectangleRec(dst, FillColor);
            Raylib.DrawRectangleLinesEx(dst, 2f, BorderColor);
            return;
        }

        bool hasSprite = SpriteTexture.HasValue && SpriteTexture.Value.id != 0;
        Texture2D tex = hasSprite ? SpriteTexture!.Value : SharedTextures.WhitePixel;
        Color tint = hasSprite ? Color.WHITE : FillColor;

        float dirSign = FacingRight ? 1f : -1f;
        Rectangle src = new Rectangle(0, 0, tex.width * dirSign, tex.height);

        float angleDeg = 0f;
        if (MathF.Abs(SpinSpeed) > 0.01f)
        {
            angleDeg = (ElapsedTime * SpinSpeed * dirSign) % 360f;
        }
        else if (RotateToVelocity && Velocity.LengthSquared() > 1f)
        {
            angleDeg = MathF.Atan2(Velocity.Y, Velocity.X) * (180f / MathF.PI);
            src = new Rectangle(0, 0, tex.width, tex.height);
        }

        Vector2 origin = new Vector2(dst.width * 0.5f, dst.height * 0.5f);
        Rectangle centeredDst = new Rectangle(dst.x + origin.X, dst.y + origin.Y, dst.width, dst.height);

        if (Material.HasShader)
        {
            bool shaderStarted = Material.Begin(shaders);
            Raylib.DrawTexturePro(tex, src, centeredDst, origin, angleDeg, tint);
            Material.End(shaders, shaderStarted);
            return;
        }

        if (hasSprite)
        {
            Raylib.DrawTexturePro(tex, src, centeredDst, origin, angleDeg, tint);
            return;
        }

        // Fallback for projectiles without a sprite or shader
        Raylib.DrawRectangleRec(dst, FillColor);
        Raylib.DrawRectangleLinesEx(dst, 2f, BorderColor);
    }
}

public static class ProjectileFactory
{
    public static Projectile CreateShorthand(
        Player owner,
        Vector2 offsetPct,
        Vector2 velocityPct,
        DynValue? onHit = null,
        DynValue? trajectory = null)
    {
        Player target = owner.TargetOpponent!;
        float dir = owner.FacingRight ? 1f : -1f;
        int sw = PhysicsEngine.ViewportWidth;
        int sh = PhysicsEngine.ViewportHeight;

        Vector2 spawnPos = new Vector2(
            owner.Position.X + (dir * offsetPct.X * sw),
            owner.Position.Y + (offsetPct.Y * sh)
        );

        Vector2 vel = new Vector2(
            dir * velocityPct.X * sw,
            velocityPct.Y * sh
        );

        var proj = new Projectile(owner, target, spawnPos, vel)
        {
            OnHit = onHit,
            Trajectory = trajectory
        };

        PhysicsEngine.SpawnProjectile(proj);
        return proj;
    }

    public static Projectile CreateFromTable(Player owner, Table config)
    {
        Player target = owner.TargetOpponent!;
        float dir = owner.FacingRight ? 1f : -1f;
        int sw = PhysicsEngine.ViewportWidth;
        int sh = PhysicsEngine.ViewportHeight;

        float offXPct = (float)(config.Get("x_offset_pct").CastToNumber() ?? 0.06);
        float offYPct = (float)(config.Get("y_offset_pct").CastToNumber() ?? 0.0);
        float velXPct = (float)(config.Get("speed_x_pct").CastToNumber() ?? 0.45);
        float velYPct = (float)(config.Get("speed_y_pct").CastToNumber() ?? 0.0);

        Vector2 spawnPos = new Vector2(
            owner.Position.X + (dir * offXPct * sw),
            owner.Position.Y + (offYPct * sh)
        );

        Vector2 vel = new Vector2(
            dir * velXPct * sw,
            velYPct * sh
        );

        string heightStr = (config.Get("attack_height").String ?? "mid").ToLowerInvariant();
        AttackHeight atkHeight = heightStr switch
        {
            "low"      => AttackHeight.Low,
            "overhead" => AttackHeight.Overhead,
            _          => AttackHeight.Mid
        };

        Color fill = new Color(255, 140, 0, 220);
        var colorTbl = config.Get("color").Table;
        if (colorTbl != null)
        {
            fill = new Color(
                (int)(colorTbl.Get(1).CastToNumber() ?? 255),
                (int)(colorTbl.Get(2).CastToNumber() ?? 140),
                (int)(colorTbl.Get(3).CastToNumber() ?? 0),
                230
            );
        }

        string? spritePath = config.Get("sprite_sheet").String ?? config.Get("sprite").String;
        bool suppressPresentation = PhysicsEngine.IsPresentationSuppressed;

        var proj = new Projectile(owner, target, spawnPos, vel)
        {
            WidthPct = (float)(config.Get("width_pct").CastToNumber() ?? 0.035),
            HeightPct = (float)(config.Get("height_pct").CastToNumber() ?? 0.055),
            Damage = (int)(config.Get("damage").CastToNumber() ?? 12),
            HitStun = (float)(config.Get("hitStun").CastToNumber() ?? 0.30),
            KnockbackPct = (float)(config.Get("knockback_pct").CastToNumber() ?? 0.14),
            Lifetime = (float)(config.Get("lifetime").CastToNumber() ?? 3.0),
            DestroyOnHit = config.Get("destroy_on_hit").IsNil() || config.Get("destroy_on_hit").CastToBool(),
            IsBlockBreak = config.Get("is_blockbreak").CastToBool(),
            attackHeight = atkHeight,
            FillColor = fill,
            SpinSpeed = (float)(config.Get("spin_speed").CastToNumber() ?? 0.0),
            SpritePath = spritePath,
            SpriteTexture = suppressPresentation ? null : Projectile.LoadSprite(spritePath),
            Trajectory = config.Get("trajectory"),
            OnHit = config.Get("on_hit")
        };

        string? shaderId = config.Get("shader").String;
        if (!suppressPresentation && !string.IsNullOrEmpty(shaderId))
        {
            proj.Material.ShaderId = shaderId;
            proj.Material.SetColor("u_AccentColor", fill.r, fill.g, fill.b);
            proj.Material.SetFloat("u_FlipX", 0f);
            proj.Material.SetFloat("u_ScrollSpeed", (float)(config.Get("scroll_speed").CastToNumber() ?? 1.2));
        }

        if (!config.Get("rotate_to_velocity").IsNil())
        {
            proj.RotateToVelocity = config.Get("rotate_to_velocity").CastToBool();
        }

        PhysicsEngine.SpawnProjectile(proj);
        return proj;
    }
}
