using System;
using System.IO;
using System.Numerics;
using MoonSharp.Interpreter;
using Raylib_cs;

[MoonSharpUserData]
public class Platform : IDisposable
{
    public string Name { get; }
    public float XPct { get; set; }
    public float YPct { get; set; }
    public float WidthPct { get; set; }
    public float ThicknessPct { get; set; } = 0.016f;
    public bool IsOneWay { get; set; } = true;

    public Texture2D? Texture { get; set; }
    public bool OwnsTexture { get; private set; }
    public RenderMaterial Material { get; set; } = new() { ShaderId = BuiltInShaders.UiButtonId };
    public Vector3 AccentColor { get; set; } = new Vector3(0.45f, 0.78f, 1.0f);
    private readonly ModManager? _modManager;

    public Platform(string name, float xPct, float yPct, float widthPct, float thicknessPct = 0.016f, bool isOneWay = true, ModManager? modManager = null)
    {
        Name = name;
        XPct = xPct;
        YPct = yPct;
        WidthPct = widthPct;
        ThicknessPct = thicknessPct;
        IsOneWay = isOneWay;
        _modManager = modManager;
    }

    public bool LoadTexture(string relativeOrFullPath)
    {
        if (OwnsTexture && Texture is { id: > 0 } oldTex)
        {
            Raylib.UnloadTexture(oldTex);
        }
        Texture = null;
        OwnsTexture = false;

        string? resolved = _modManager?.ResolveFile(relativeOrFullPath)
                        ?? _modManager?.ResolveFile("Assets", "Scenes", relativeOrFullPath)
                        ?? _modManager?.ResolveFile("Assets", "UI", relativeOrFullPath)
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

    public Rectangle GetPixelBounds()
    {
        float sw = PhysicsEngine.LogicalWidth;
        float sh = PhysicsEngine.LogicalHeight;
        return new Rectangle(
            XPct * sw,
            YPct * sh,
            WidthPct * sw,
            MathF.Max(8f, ThicknessPct * sh)
        );
    }

    public void Draw()
    {
        DrawPanel(keepShaderBound: false);
        DrawLandingEdge();
    }

    public void DrawPanel(bool keepShaderBound = false, ShaderManager? shaders = null)
    {
        Rectangle bounds = GetPixelBounds();
        Color accentCol = new Color(
            (byte)Math.Clamp(AccentColor.X * 255f, 0f, 255f),
            (byte)Math.Clamp(AccentColor.Y * 255f, 0f, 255f),
            (byte)Math.Clamp(AccentColor.Z * 255f, 0f, 255f),
            (byte)255
        );

        Material.SetVec2("u_Size", bounds.width, bounds.height);
        Material.SetFloat("u_Hover", 0.35f);
        Material.SetFloat("u_Selected", 0f);
        Material.SetColor("u_AccentColor", AccentColor.X, AccentColor.Y, AccentColor.Z);

        bool isBuiltInUi = string.Equals(Material.ShaderId, BuiltInShaders.UiButtonId, StringComparison.OrdinalIgnoreCase);
        bool shaderStarted = shaders != null && Material.Begin(shaders);

        if (shaderStarted && shaders != null)
        {
            Texture2D quadTex = (!isBuiltInUi && Texture is { id: > 0 } customTex) ? customTex : SharedTextures.WhitePixel;
            Raylib.DrawTexturePro(quadTex, new Rectangle(0, 0, quadTex.width, quadTex.height), bounds, Vector2.Zero, 0f, Color.WHITE);

            bool hasInset = isBuiltInUi && Texture is { id: > 0 };
            Material.End(shaders, true, keepShaderBound && !hasInset);

            if (hasInset && Texture is { id: > 0 } insetTex)
            {
                Rectangle inset = new(bounds.x + 3f, bounds.y + 3f, MathF.Max(2f, bounds.width - 6f), MathF.Max(2f, bounds.height - 6f));
                Raylib.DrawTexturePro(insetTex, new Rectangle(0, 0, insetTex.width, insetTex.height), inset, Vector2.Zero, 0f, new Color(255, 255, 255, 215));
            }
            return;
        }

        shaders?.EndShader();
        if (Texture is { id: > 0 } fallbackTex)
            Raylib.DrawTexturePro(fallbackTex, new Rectangle(0, 0, fallbackTex.width, fallbackTex.height), bounds, Vector2.Zero, 0f, Color.WHITE);
        else
            Raylib.DrawRectangleRec(bounds, new Color(32, 36, 52, 235));

        if (shaders != null)
            Material.End(shaders, false, keepShaderBound: false);
        Raylib.DrawRectangleLinesEx(bounds, 2f, accentCol);
    }

    public void DrawLandingEdge()
    {
        Rectangle bounds = GetPixelBounds();
        Color accentCol = new Color(
            (byte)Math.Clamp(AccentColor.X * 255f, 0f, 255f),
            (byte)Math.Clamp(AccentColor.Y * 255f, 0f, 255f),
            (byte)Math.Clamp(AccentColor.Z * 255f, 0f, 255f),
            (byte)255
        );

        // Bright top-surface landing edge
        Raylib.DrawRectangle(
            (int)bounds.x + 2,
            (int)bounds.y,
            Math.Max(2, (int)bounds.width - 4),
            2,
            accentCol
        );
    }

    public void Dispose()
    {
        if (OwnsTexture && Texture is { id: > 0 } tex)
        {
            Raylib.UnloadTexture(tex);
        }
        Texture = null;
        OwnsTexture = false;
    }
}
