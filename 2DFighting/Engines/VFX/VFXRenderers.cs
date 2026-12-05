using System;
using System.Numerics;
using Raylib_cs;

public sealed class SpriteSheetVFXRenderer : IVFXRenderer
{
    public BlendMode PreferredBlendMode => BlendMode.BLEND_ALPHA;

    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        if (vfx.SpriteSheet is not { id: > 0 } tex || vfx.FrameCount <= 0)
            return;

        int fw = Math.Max(1, vfx.FrameWidth);
        int fh = Math.Max(1, vfx.FrameHeight);
        int frame = Math.Min(vfx.FrameCount - 1, (int)(ctx.Progress * vfx.FrameCount));
        int cols = Math.Max(1, tex.width / fw);
        int srcX = (frame % cols) * fw;
        int srcY = (frame / cols) * fh;

        Rectangle src = new Rectangle(
            srcX,
            srcY,
            vfx.FacingRight ? fw : -fw,
            vfx.FlipY ? -fh : fh
        );
        float size = vfx.EndRadiusPx * 2f;
        Rectangle dst = new Rectangle(vfx.Position.X, vfx.Position.Y, size, size);
        Vector2 origin = new Vector2(size * 0.5f, size * 0.5f);
        float rot = vfx.FacingRight ? vfx.RotationDeg : -vfx.RotationDeg;

        Raylib.DrawTexturePro(tex, src, dst, origin, rot, ctx.Primary);
    }
}

public sealed class ShaderQuadVFXRenderer : IVFXRenderer
{
    private readonly string _shaderId;

    public ShaderQuadVFXRenderer(string shaderId)
    {
        _shaderId = shaderId;
    }

    public BlendMode PreferredBlendMode => BlendMode.BLEND_ALPHA;

    public void Draw(in VFXRenderContext ctx)
    {
        if (!ShaderManager.BeginShader(_shaderId, out Shader shader))
            return;

        VFXInstance vfx = ctx.Instance;
        float size = vfx.EndRadiusPx * 2f;
        Rectangle src = new Rectangle(0, 0, vfx.FacingRight ? 1 : -1, vfx.FlipY ? -1 : 1);
        Rectangle dst = new Rectangle(vfx.Position.X, vfx.Position.Y, size, size);
        Vector2 origin = new Vector2(size * 0.5f, size * 0.5f);
        float rot = vfx.FacingRight ? vfx.RotationDeg : -vfx.RotationDeg;

        ShaderManager.SetFloat(shader, "u_Progress", ctx.Progress);
        ShaderManager.SetFloat(shader, "u_FlipX", 0f);
        ShaderManager.SetFloat(shader, "u_Reverse", 0f);
        ShaderManager.SetVec3(shader, "u_AccentColor", new Vector3(
            vfx.PrimaryColor.r / 255f,
            vfx.PrimaryColor.g / 255f,
            vfx.PrimaryColor.b / 255f
        ));

        Raylib.DrawTexturePro(SharedTextures.WhitePixel, src, dst, origin, rot, Color.WHITE);
        ShaderManager.EndShader();
    }
}

public sealed class HitSparkVFXRenderer : IVFXRenderer
{
    private readonly int _sparkCount;
    private readonly float _speedMult;
    private readonly bool _withCrossSlash;

    public HitSparkVFXRenderer(int sparkCount, float speedMult, bool withCrossSlash)
    {
        _sparkCount = sparkCount;
        _speedMult = speedMult;
        _withCrossSlash = withCrossSlash;
    }

    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float t = ctx.Progress;
        float radius = ctx.Radius;
        byte alpha = ctx.Alpha;
        Color c1 = ctx.Primary;
        Color c2 = ctx.Secondary;

        float flashScale = MathF.Max(0f, 1f - t * 2.2f);
        if (flashScale > 0f)
        {
            Raylib.DrawCircleV(vfx.Position, radius * 0.36f * flashScale, c2);
            Raylib.DrawCircleV(vfx.Position, radius * 0.18f * flashScale, new Color((byte)255, (byte)255, (byte)255, alpha));

            if (_withCrossSlash)
            {
                float ringThick = MathF.Max(1.5f, sh * 0.012f * (1f - t));
                Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 0.85f - ringThick), radius * 0.85f, 0f, 360f, 32, c1);
            }
        }

        if (_withCrossSlash && t < 0.55f)
        {
            float crossT = 1f - (t / 0.55f);
            float slashLen = radius * (0.9f + 0.5f * ctx.EaseOut);
            float slashThick = MathF.Max(1.5f, sh * 0.008f * crossT);
            Color coreWhite = new Color((byte)255, (byte)255, (byte)245, (byte)(255 * crossT));

            Vector2 d1 = new Vector2(0.866f, -0.5f);
            Vector2 d2 = new Vector2(0.5f, 0.866f);
            Raylib.DrawLineEx(vfx.Position - d1 * slashLen, vfx.Position + d1 * slashLen, slashThick * 2.2f, c2);
            Raylib.DrawLineEx(vfx.Position - d1 * slashLen * 0.7f, vfx.Position + d1 * slashLen * 0.7f, slashThick, coreWhite);
            Raylib.DrawLineEx(vfx.Position - d2 * slashLen * 0.75f, vfx.Position + d2 * slashLen * 0.75f, slashThick * 1.6f, c1);
        }

        float baseSpeed = _speedMult * sh;
        float grav = sh * 1.20f;
        float tau = vfx.Elapsed;

        for (int s = 0; s < _sparkCount; s++)
        {
            uint hSeed = vfx.Seed * 747796405u + (uint)s * 2891336453u;
            float rAngle = VFXRenderContext.Hash01(hSeed);
            float rSpeed = VFXRenderContext.Hash01(hSeed ^ 0x9E3779B9u);

            float spread = (rAngle - 0.5f) * 2.5f - 0.35f;
            float angle = vfx.FacingRight ? spread : (MathF.PI - spread);
            float speed = baseSpeed * (0.45f + 0.85f * rSpeed);

            Vector2 v0 = new Vector2(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed);
            Vector2 pos = vfx.Position + (v0 * tau) + new Vector2(0f, 0.5f * grav * tau * tau);
            Vector2 vel = v0 + new Vector2(0f, grav * tau);

            if (pos.Y > ctx.GroundY)
            {
                pos.Y = ctx.GroundY - (pos.Y - ctx.GroundY) * 0.45f;
                vel.Y = -MathF.Abs(vel.Y) * 0.45f;
            }

            float streakDt = 0.030f * (1f - t * 0.45f);
            Vector2 tailPos = pos - (vel * streakDt);

            Raylib.DrawLineEx(tailPos, pos, 4.0f * (1f - t * 0.75f), c2);
            Raylib.DrawLineEx(tailPos, pos, 1.8f * (1f - t * 0.65f), new Color((byte)255, (byte)255, (byte)230, alpha));
        }
    }
}

public sealed class BlockSparkVFXRenderer : IVFXRenderer
{
    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float t = ctx.Progress;
        float fade = ctx.Fade;
        float radius = ctx.Radius;
        Color c1 = ctx.Primary;
        Color c2 = ctx.Secondary;

        float shieldPulse = MathF.Max(0f, 1f - t * 1.8f);
        if (shieldPulse > 0f)
        {
            Color coreFill = new Color(vfx.PrimaryColor.r, vfx.PrimaryColor.g, vfx.PrimaryColor.b, (byte)(95 * shieldPulse));
            Raylib.DrawPoly(vfx.Position, 6, radius * 0.72f, 30f, coreFill);
        }

        float ringThick = MathF.Max(2f, sh * 0.011f * fade);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius - ringThick), radius, 0f, 360f, 6, c1);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 0.68f - ringThick * 0.6f), radius * 0.68f, 0f, 360f, 32, c2);

        float dirSign = vfx.FacingRight ? 1f : -1f;
        for (int s = 0; s < 8; s++)
        {
            uint bSeed = vfx.Seed * 918273645u + (uint)s * 123456789u;
            float a = ((VFXRenderContext.Hash01(bSeed) - 0.5f) * 2.1f) + (dirSign > 0f ? 0f : MathF.PI);
            float spd = sh * (0.28f + 0.35f * VFXRenderContext.Hash01(bSeed ^ 0x55AA55AAu));
            Vector2 p = vfx.Position + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (spd * vfx.Elapsed);
            Vector2 tail = p - new Vector2(MathF.Cos(a), MathF.Sin(a)) * (sh * 0.022f * fade);
            Raylib.DrawLineEx(tail, p, 3.2f * fade, c1);
            Raylib.DrawLineEx(tail, p, 1.4f * fade, new Color((byte)230, (byte)250, (byte)255, ctx.Alpha));
        }
    }
}

public sealed class CounterFlashVFXRenderer : IVFXRenderer
{
    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float t = ctx.Progress;
        float fade = ctx.Fade;
        float radius = ctx.Radius;
        Color c2 = ctx.Secondary;

        float burst = MathF.Sin(MathF.Min(1f, t * 2.4f) * MathF.PI * 0.5f);
        float coreFade = MathF.Max(0f, 1f - t * 1.4f);

        float horizW = radius * (1.8f + 1.4f * ctx.EaseOut);
        float horizH = MathF.Max(2f, sh * 0.014f * coreFade);
        Raylib.DrawTriangle(
            vfx.Position + new Vector2(-horizW, 0f),
            vfx.Position + new Vector2(0f, horizH),
            vfx.Position + new Vector2(0f, -horizH),
            c2);
        Raylib.DrawTriangle(
            vfx.Position + new Vector2(horizW, 0f),
            vfx.Position + new Vector2(0f, -horizH),
            vfx.Position + new Vector2(0f, horizH),
            c2);

        float innerW = horizW * 0.65f;
        float innerH = horizH * 0.45f;
        Color pureWhite = new Color((byte)255, (byte)255, (byte)255, (byte)(255 * coreFade));
        Raylib.DrawTriangle(
            vfx.Position + new Vector2(-innerW, 0f),
            vfx.Position + new Vector2(0f, innerH),
            vfx.Position + new Vector2(0f, -innerH),
            pureWhite);
        Raylib.DrawTriangle(
            vfx.Position + new Vector2(innerW, 0f),
            vfx.Position + new Vector2(0f, -innerH),
            vfx.Position + new Vector2(0f, innerH),
            pureWhite);

        for (int s = 0; s < 4; s++)
        {
            float angle = (s * MathF.PI * 0.5f) + (MathF.PI * 0.25f) + (t * 0.6f);
            Vector2 dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            float rayLen = radius * (1.25f * burst);
            Raylib.DrawLineEx(vfx.Position - dir * rayLen, vfx.Position + dir * rayLen, 4.5f * fade, c2);
            Raylib.DrawLineEx(vfx.Position - dir * rayLen * 0.65f, vfx.Position + dir * rayLen * 0.65f, 2.0f * fade, pureWhite);
        }

        float rThick = MathF.Max(2f, sh * 0.013f * fade);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 1.15f - rThick), radius * 1.15f, 0f, 360f, 40, c2);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 0.72f - rThick * 0.6f), radius * 0.72f, 0f, 360f, 32, pureWhite);
        Raylib.DrawCircleV(vfx.Position, radius * 0.28f * coreFade, pureWhite);
    }
}

public sealed class ExplosionVFXRenderer : IVFXRenderer
{
    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float t = ctx.Progress;
        float easeOut = ctx.EaseOut;
        float fade = ctx.Fade;
        float radius = ctx.Radius;
        Color c1 = ctx.Primary;
        Color c2 = ctx.Secondary;

        Raylib.EndBlendMode();
        byte smokeAlpha = (byte)(145 * fade);
        Color smokeCol = new Color((byte)28, (byte)24, (byte)32, smokeAlpha);
        for (int sm = 0; sm < 6; sm++)
        {
            uint sSeed = vfx.Seed * 48271u + (uint)sm * 99991u;
            float ang = VFXRenderContext.Hash01(sSeed) * MathF.Tau;
            float dist = radius * (0.25f + 0.55f * VFXRenderContext.Hash01(sSeed ^ 0x11223344u)) * easeOut;
            Vector2 sPos = vfx.Position + new Vector2(MathF.Cos(ang) * dist, MathF.Sin(ang) * dist - sh * 0.04f * t);
            float sRad = radius * (0.34f + 0.22f * VFXRenderContext.Hash01(sSeed ^ 0x778899AAu));
            Raylib.DrawCircleV(sPos, sRad, smokeCol);
        }
        Raylib.BeginBlendMode(BlendMode.BLEND_ADDITIVE);

        for (int lobe = 0; lobe < 5; lobe++)
        {
            uint lSeed = vfx.Seed * 16807u + (uint)lobe * 31337u;
            float ang = (lobe / 5f) * MathF.Tau + VFXRenderContext.Hash01(lSeed) * 0.8f;
            float off = radius * 0.28f * easeOut;
            Vector2 lPos = vfx.Position + new Vector2(MathF.Cos(ang) * off, MathF.Sin(ang) * off);
            float lRad = radius * (0.62f - t * 0.22f);
            Raylib.DrawCircleV(lPos, lRad, c2);
            Raylib.DrawCircleV(lPos, lRad * 0.62f, c1);
        }

        float coreFlash = MathF.Max(0f, 1f - t * 1.8f);
        if (coreFlash > 0f)
        {
            Raylib.DrawCircleV(vfx.Position, radius * 0.45f * coreFlash, new Color((byte)255, (byte)250, (byte)210, (byte)(255 * coreFlash)));
        }

        float blastThick = MathF.Max(2f, sh * 0.015f * fade);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 1.18f - blastThick), radius * 1.18f, 0f, 360f, 40, c1);

        for (int em = 0; em < 12; em++)
        {
            uint eSeed = vfx.Seed * 65537u + (uint)em * 13337u;
            float ang = VFXRenderContext.Hash01(eSeed) * MathF.Tau;
            float spd = sh * (0.35f + 0.55f * VFXRenderContext.Hash01(eSeed ^ 0xABCDEFu));
            Vector2 ePos = vfx.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (spd * vfx.Elapsed);
            Vector2 eTail = ePos - new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (sh * 0.028f * fade);
            Raylib.DrawLineEx(eTail, ePos, 3.0f * fade, c1);
        }
    }
}

public sealed class DustVFXRenderer : IVFXRenderer
{
    public BlendMode PreferredBlendMode => BlendMode.BLEND_ALPHA;

    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float fade = ctx.Fade;
        float tau = vfx.Elapsed;
        float dragT = (1f - MathF.Exp(-5.5f * tau)) / 5.5f;
        byte dustAlpha = (byte)(105 * fade);
        Color puffCol = new Color(vfx.PrimaryColor.r, vfx.PrimaryColor.g, vfx.PrimaryColor.b, dustAlpha);

        for (int d = 0; d < 7; d++)
        {
            uint dSeed = vfx.Seed * 2654435761u + (uint)d * 1013904223u;
            float rx = VFXRenderContext.Hash01(dSeed) - 0.5f;
            float ry = VFXRenderContext.Hash01(dSeed ^ 0xA5A5A5A5u);
            float rs = VFXRenderContext.Hash01(dSeed ^ 0x5A5A5A5Au);

            Vector2 v0 = new Vector2(rx * sh * 0.34f, -sh * (0.04f + 0.12f * ry));
            Vector2 puffPos = vfx.Position + (v0 * dragT) + new Vector2(0f, -sh * 0.08f * tau * tau);
            float puffRad = vfx.StartRadiusPx * (0.65f + 0.9f * rs) + (vfx.EndRadiusPx * 0.45f * ctx.EaseOut);

            Raylib.DrawCircleV(puffPos, puffRad, puffCol);
        }

        float grav = sh * 1.4f;
        for (int g = 0; g < 4; g++)
        {
            uint gSeed = vfx.Seed * 1597334677u + (uint)g * 3812015801u;
            float gx = (VFXRenderContext.Hash01(gSeed) - 0.5f) * 2f;
            float gy = VFXRenderContext.Hash01(gSeed ^ 0x12345678u);
            Vector2 gv0 = new Vector2(gx * sh * 0.25f, -sh * (0.14f + 0.18f * gy));
            Vector2 gPos = vfx.Position + (gv0 * tau) + new Vector2(0f, 0.5f * grav * tau * tau);
            if (gPos.Y <= ctx.GroundY + 2f)
            {
                Raylib.DrawCircleV(gPos, MathF.Max(1.5f, sh * 0.0035f * fade), ctx.Secondary);
            }
        }
    }
}

public sealed class HealGlowVFXRenderer : IVFXRenderer
{
    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float t = ctx.Progress;
        float fade = ctx.Fade;
        float radius = ctx.Radius;

        float pulse = 0.85f + 0.15f * MathF.Sin(t * 14f);
        Color auraFill = new Color(vfx.PrimaryColor.r, vfx.PrimaryColor.g, vfx.PrimaryColor.b, (byte)(55 * fade));
        Raylib.DrawCircleV(vfx.Position, radius * 0.75f * pulse, auraFill);

        float ringThick = MathF.Max(2f, sh * 0.010f * fade);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius - ringThick), radius, 0f, 360f, 36, ctx.Primary);

        for (int h = 0; h < 10; h++)
        {
            uint hSeed = vfx.Seed * 33331u + (uint)h * 77773u;
            float rx = (VFXRenderContext.Hash01(hSeed) - 0.5f) * 2f;
            float speedScale = 0.65f + 0.70f * VFXRenderContext.Hash01(hSeed ^ 0x33445566u);
            float xOff = rx * vfx.EndRadiusPx * 0.72f + MathF.Sin(t * 8f + h) * (sh * 0.008f);
            float yOff = (sh * 0.04f) - (vfx.EndRadiusPx * 1.45f * t * speedScale);

            Vector2 motePos = vfx.Position + new Vector2(xOff, yOff);
            float streakH = sh * 0.024f * fade;
            Raylib.DrawLineEx(motePos + new Vector2(0f, streakH), motePos - new Vector2(0f, streakH), 3.0f * fade, ctx.Secondary);
            Raylib.DrawCircleV(motePos - new Vector2(0f, streakH * 0.6f), MathF.Max(1.5f, sh * 0.004f * fade), new Color((byte)220, (byte)255, (byte)230, ctx.Alpha));
        }
    }
}

public sealed class ShockwaveVFXRenderer : IVFXRenderer
{
    public void Draw(in VFXRenderContext ctx)
    {
        VFXInstance vfx = ctx.Instance;
        float sh = ctx.ScreenHeight;
        float fade = ctx.Fade;
        float radius = ctx.Radius;

        float outerThick = MathF.Max(2.5f, sh * 0.016f * fade);
        float innerThick = MathF.Max(1.5f, sh * 0.008f * fade);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius - outerThick), radius, 0f, 360f, 44, ctx.Primary);
        Raylib.DrawRing(vfx.Position, MathF.Max(0f, radius * 0.68f - innerThick), radius * 0.68f, 0f, 360f, 36, ctx.Secondary);

        float flash = MathF.Max(0f, 1f - ctx.Progress * 3.0f);
        if (flash > 0f)
        {
            Raylib.DrawCircleV(vfx.Position, radius * 0.35f * flash, new Color((byte)255, (byte)255, (byte)255, (byte)(210 * flash)));
        }
    }
}
