using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Cached texture loader, sprite/9-slice renderer, and shader-backed styled panel pipeline for RaylibGui.
/// </summary>
public sealed class GuiSpritePipeline : IDisposable
{
    private readonly IGuiAssetResolver _resolver;
    private readonly GuiShaderPipeline _shaders;
    private readonly bool _isHeadless;
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly GuiMaterial _closeButtonMaterial = new() { ShaderId = GuiBuiltInShaders.CloseButtonShaderId };
    private Texture2D _whitePixel;

    public int CachedTextureCount => _textures.Count;

    public Texture2D WhitePixel
    {
        get
        {
            if (_whitePixel.id == 0 && !_isHeadless && Raylib.IsWindowReady())
            {
                Image img = Raylib.GenImageColor(1, 1, Color.WHITE);
                _whitePixel = Raylib.LoadTextureFromImage(img);
                Raylib.UnloadImage(img);
            }
            return _whitePixel;
        }
    }

    /// <summary>Creates a sprite and shader-panel rendering pipeline bound to the given resolver and shaders.</summary>
    public GuiSpritePipeline(IGuiAssetResolver resolver, GuiShaderPipeline shaders, bool isHeadless = false)
    {
        _resolver = resolver;
        _shaders = shaders;
        _isHeadless = isHeadless;
    }

    /// <summary>Loads and caches a texture from disk or through the configured asset resolver.</summary>
    public Texture2D LoadTexture(string path)
    {
        if (_isHeadless || !Raylib.IsWindowReady() || string.IsNullOrWhiteSpace(path))
            return default;

        if (_textures.TryGetValue(path, out Texture2D cached) && cached.id > 0)
            return cached;

        string? resolved = _resolver.ResolveFile(path)
                        ?? _resolver.ResolveFile("Assets", "UI", path)
                        ?? _resolver.ResolveFile("UI", path)
                        ?? (File.Exists(path) ? path : null);

        if (resolved == null || !File.Exists(resolved))
            return default;

        if (_textures.TryGetValue(resolved, out Texture2D cachedResolved) && cachedResolved.id > 0)
        {
            _textures[path] = cachedResolved;
            return cachedResolved;
        }

        Texture2D loaded = Raylib.LoadTexture(resolved);
        if (loaded.id == 0)
            return default;

        Raylib.SetTextureFilter(loaded, TextureFilter.TEXTURE_FILTER_BILINEAR);
        Raylib.SetTextureWrap(loaded, TextureWrap.TEXTURE_WRAP_CLAMP);
        _textures[resolved] = loaded;
        _textures[path] = loaded;
        return loaded;
    }

    /// <summary>Loads a texture and wraps it in a GuiSprite descriptor with optional 9-slice insets.</summary>
    public GuiSprite? CreateSprite(string path, Rectangle? sourceRect = null, GuiNineSlice? nineSlice = null, Color? tint = null)
    {
        Texture2D tex = LoadTexture(path);
        return tex.id > 0 ? new GuiSprite(tex, sourceRect, nineSlice, tint) : null;
    }

    /// <summary>Draws a sprite (or 9-slice sprite) into the destination rectangle.</summary>
    public void DrawSprite(GuiSprite? sprite, Rectangle dest, Color? tintOverride = null, bool preserveAspect = false)
    {
        if (sprite == null || !sprite.IsValid || _isHeadless || !Raylib.IsWindowReady())
            return;

        if (sprite.NineSlice.HasValue)
        {
            DrawNineSlice(sprite, dest, tintOverride);
            return;
        }

        Rectangle src = sprite.SourceRect;
        if (sprite.FlipX) src.width = -MathF.Abs(src.width);
        if (sprite.FlipY) src.height = -MathF.Abs(src.height);

        Rectangle target = dest;
        if (preserveAspect && MathF.Abs(src.width) > 0.01f && MathF.Abs(src.height) > 0.01f)
        {
            float srcAspect = MathF.Abs(src.width / src.height);
            float dstAspect = dest.width / MathF.Max(1f, dest.height);
            if (srcAspect > dstAspect)
            {
                float h = dest.width / srcAspect;
                target = new Rectangle(dest.x, dest.y + (dest.height - h) * 0.5f, dest.width, h);
            }
            else
            {
                float w = dest.height * srcAspect;
                target = new Rectangle(dest.x + (dest.width - w) * 0.5f, dest.y, w, dest.height);
            }
        }

        Raylib.DrawTexturePro(sprite.Texture, src, target, Vector2.Zero, 0f, tintOverride ?? sprite.Tint);
    }

    /// <summary>Draws a 9-slice scalable sprite preserving corner and edge pixel proportions.</summary>
    public void DrawNineSlice(GuiSprite sprite, Rectangle dest, Color? tintOverride = null)
    {
        if (!sprite.IsValid || !sprite.NineSlice.HasValue || _isHeadless || !Raylib.IsWindowReady())
            return;

        GuiNineSlice ns = sprite.NineSlice.Value;
        Rectangle src = sprite.SourceRect;
        Color tint = tintOverride ?? sprite.Tint;

        float l = MathF.Min(ns.Left, src.width * 0.45f);
        float r = MathF.Min(ns.Right, src.width * 0.45f);
        float t = MathF.Min(ns.Top, src.height * 0.45f);
        float b = MathF.Min(ns.Bottom, src.height * 0.45f);

        float[] sx = { src.x, src.x + l, src.x + src.width - r, src.x + src.width };
        float[] sy = { src.y, src.y + t, src.y + src.height - b, src.y + src.height };

        float dl = MathF.Min(l, dest.width * 0.45f);
        float dr = MathF.Min(r, dest.width * 0.45f);
        float dt = MathF.Min(t, dest.height * 0.45f);
        float db = MathF.Min(b, dest.height * 0.45f);

        float[] dx = { dest.x, dest.x + dl, dest.x + dest.width - dr, dest.x + dest.width };
        float[] dy = { dest.y, dest.y + dt, dest.y + dest.height - db, dest.y + dest.height };

        for (int row = 0; row < 3; row++)
        {
            float sh = sy[row + 1] - sy[row];
            float dh = dy[row + 1] - dy[row];
            if (sh <= 0.01f || dh <= 0.01f) continue;

            for (int col = 0; col < 3; col++)
            {
                float sw = sx[col + 1] - sx[col];
                float dw = dx[col + 1] - dx[col];
                if (sw <= 0.01f || dw <= 0.01f) continue;

                Raylib.DrawTexturePro(
                    sprite.Texture,
                    new Rectangle(sx[col], sy[row], sw, sh),
                    new Rectangle(dx[col], dy[row], dw, dh),
                    Vector2.Zero,
                    0f,
                    tint);
            }
        }
    }

    /// <summary>Draws a rounded shader-backed or fallback styled panel with hover, selection, and focus states.</summary>
    public void DrawStyledPanel(
        Rectangle bounds,
        GuiMaterial? material,
        GuiSprite? sprite,
        float hover,
        bool isSelected,
        Vector3 accentColor,
        Color fallbackBg,
        Color fallbackBorder,
        float borderThickness = 1.5f,
        float cornerRadius = 8f,
        bool keepShaderBound = false,
        float focused = 0f,
        bool isPressed = false,
        bool useCustomBg = false)
    {
        if (_isHeadless || !Raylib.IsWindowReady())
            return;

        if (material != null && material.HasShader)
        {
            material.SetVec2("u_Size", bounds.width, bounds.height);
            material.SetFloat("u_Hover", hover);
            material.SetFloat("u_Selected", isSelected ? 1f : 0f);
            material.SetFloat("u_Focused", focused);
            material.SetFloat("u_Pressed", isPressed ? 1f : 0f);
            material.SetFloat("u_Radius", cornerRadius);
            material.SetFloat("u_BorderThickness", borderThickness);
            material.SetColor("u_AccentColor", accentColor.X, accentColor.Y, accentColor.Z);
            material.SetColor("u_BgColor", fallbackBg);
            material.SetFloat("u_UseCustomBg", useCustomBg ? 1f : 0f);

            bool isBuiltIn = material.ShaderId.Equals(GuiBuiltInShaders.PanelShaderId, StringComparison.OrdinalIgnoreCase)
                          || material.ShaderId.Equals(GuiBuiltInShaders.CloseButtonShaderId, StringComparison.OrdinalIgnoreCase);
            bool started = material.Begin(_shaders);
            if (started)
            {
                Texture2D quadTex = (!isBuiltIn && sprite is { IsValid: true }) ? sprite.Texture : WhitePixel;
                Rectangle src = (!isBuiltIn && sprite is { IsValid: true }) ? sprite.SourceRect : new Rectangle(0f, 0f, 1f, 1f);
                Raylib.DrawTexturePro(quadTex, src, bounds, Vector2.Zero, 0f, Color.WHITE);

                bool hasInset = isBuiltIn && sprite is { IsValid: true };
                material.End(_shaders, true, keepShaderBound && !hasInset);

                if (hasInset && sprite != null)
                {
                    Rectangle inset = new(bounds.x + 3f, bounds.y + 3f, MathF.Max(2f, bounds.width - 6f), MathF.Max(2f, bounds.height - 6f));
                    DrawSprite(sprite, inset, new Color(255, 255, 255, 215));
                }
                return;
            }
            material.End(_shaders, false, keepShaderBound: false);
        }

        _shaders.EndShader();
        if (sprite is { IsValid: true })
        {
            DrawSprite(sprite, bounds);
        }
        else
        {
            Raylib.DrawRectangleRec(bounds, fallbackBg);
        }

        if (borderThickness > 0.01f)
        {
            float bt = isSelected ? borderThickness + 1.2f : (hover > 0.25f ? borderThickness + 0.5f : borderThickness);
            Raylib.DrawRectangleLinesEx(bounds, bt, fallbackBorder);
        }
    }

    /// <summary>Draws a crisp window close button using the built-in SDF close-button shader.</summary>
    public void DrawCloseButton(Rectangle bounds, float hover, bool isPressed, Vector3? accentColor = null, float cornerRadius = 5f)
    {
        if (_isHeadless || !Raylib.IsWindowReady())
            return;

        Vector3 accent = accentColor ?? new Vector3(0.95f, 0.24f, 0.30f);
        _closeButtonMaterial.SetVec2("u_Size", bounds.width, bounds.height);
        _closeButtonMaterial.SetFloat("u_Hover", Math.Clamp(hover, 0f, 1f));
        _closeButtonMaterial.SetFloat("u_Pressed", isPressed ? 1f : 0f);
        _closeButtonMaterial.SetFloat("u_Radius", cornerRadius);
        _closeButtonMaterial.SetColor("u_AccentColor", accent.X, accent.Y, accent.Z);

        bool started = _closeButtonMaterial.Begin(_shaders);
        if (started)
        {
            Raylib.DrawTexturePro(WhitePixel, new Rectangle(0f, 0f, 1f, 1f), bounds, Vector2.Zero, 0f, Color.WHITE);
            _closeButtonMaterial.End(_shaders, true, keepShaderBound: false);
            return;
        }
        _closeButtonMaterial.End(_shaders, false, keepShaderBound: false);

        Raylib.DrawRectangleRec(bounds, hover > 0.2f ? new Color(210, 58, 68, 255) : new Color(62, 40, 48, 220));
        Raylib.DrawRectangleLinesEx(bounds, 1f, hover > 0.2f ? Color.WHITE : new Color(210, 120, 125, 220));
        float pad = bounds.width * 0.28f;
        Raylib.DrawLineEx(new Vector2(bounds.x + pad, bounds.y + pad), new Vector2(bounds.x + bounds.width - pad, bounds.y + bounds.height - pad), 2f, Color.WHITE);
        Raylib.DrawLineEx(new Vector2(bounds.x + bounds.width - pad, bounds.y + pad), new Vector2(bounds.x + pad, bounds.y + bounds.height - pad), 2f, Color.WHITE);
    }

    /// <summary>Unloads all cached textures and the shared fallback white pixel.</summary>
    public void Dispose()
    {
        if (!_isHeadless && Raylib.IsWindowReady())
        {
            var unique = new HashSet<uint>();
            foreach (var tex in _textures.Values)
            {
                if (tex.id > 0 && unique.Add(tex.id))
                    Raylib.UnloadTexture(tex);
            }
            if (_whitePixel.id > 0)
                Raylib.UnloadTexture(_whitePixel);
        }
        _textures.Clear();
        _whitePixel = default;
    }
}
