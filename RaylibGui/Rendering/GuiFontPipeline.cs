using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Font loader, measurement cache, word-wrapper, and text renderer for RaylibGui.
/// Falls back to deterministic character metrics when running headless.
/// </summary>
public sealed class GuiFontPipeline : IDisposable
{
    private readonly bool _isHeadless;
    private Font _font;
    private bool _ownsCustomFont;

    public Font ActiveFont => (!_isHeadless && _font.texture.id > 0) ? _font : Raylib.GetFontDefault();

    /// <summary>Creates a font pipeline instance with optional headless deterministic metrics.</summary>
    public GuiFontPipeline(bool isHeadless = false)
    {
        _isHeadless = isHeadless;
    }

    /// <summary>Loads the preferred UI font from asset resolver paths or system fallbacks.</summary>
    public void Initialize(IGuiAssetResolver resolver)
    {
        Dispose();
        if (_isHeadless || !Raylib.IsWindowReady())
            return;

        string? fontPath = FindFontPath(resolver);
        if (fontPath != null && File.Exists(fontPath))
        {
            Font loaded = Raylib.LoadFontEx(fontPath, 64, null!, 0);
            if (loaded.texture.id > 0)
            {
                Raylib.SetTextureFilter(loaded.texture, TextureFilter.TEXTURE_FILTER_BILINEAR);
                Raylib.SetTextureWrap(loaded.texture, TextureWrap.TEXTURE_WRAP_CLAMP);
                _font = loaded;
                _ownsCustomFont = true;
                return;
            }
        }

        _font = Raylib.GetFontDefault();
        _ownsCustomFont = false;
    }

    private static string? FindFontPath(IGuiAssetResolver resolver)
    {
        string? resolved = resolver.ResolveFile("Assets", "Fonts", "ui_font.ttf")
                        ?? resolver.ResolveFile("Assets", "Fonts", "ui_font.otf")
                        ?? resolver.ResolveFile("Assets", "Fonts", "font.ttf")
                        ?? resolver.ResolveFile("Assets", "UI", "font.ttf")
                        ?? resolver.ResolveFile("Fonts", "ui_font.ttf")
                        ?? resolver.ResolveFile("Fonts", "font.ttf");
        if (resolved != null) return resolved;

        var fontDirs = new List<string>(resolver.ResolveDirectories("Assets", "Fonts"));
        foreach (string dir in resolver.ResolveDirectories("Fonts"))
        {
            if (!fontDirs.Contains(dir, StringComparer.OrdinalIgnoreCase))
                fontDirs.Add(dir);
        }
        for (int i = 0; i < fontDirs.Count; i++)
        {
            string[] files = Directory.GetFiles(fontDirs[i]);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int f = 0; f < files.Length; f++)
            {
                if (files[f].EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) ||
                    files[f].EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
                    return files[f];
            }
        }

        try
        {
            string sysFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (!string.IsNullOrEmpty(sysFonts) && Directory.Exists(sysFonts))
            {
                string[] candidates = { "bahnschrift.ttf", "segoeuib.ttf", "segoeui.ttf", "arialbd.ttf" };
                for (int i = 0; i < candidates.Length; i++)
                {
                    string candidate = Path.Combine(sysFonts, candidates[i]);
                    if (File.Exists(candidate)) return candidate;
                }
            }
        }
        catch { }

        string[] unixFallbacks =
        {
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
            "/usr/share/fonts/TTF/DejaVuSans-Bold.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
            "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
            "/System/Library/Fonts/Helvetica.ttc"
        };
        for (int i = 0; i < unixFallbacks.Length; i++)
        {
            if (File.Exists(unixFallbacks[i])) return unixFallbacks[i];
        }

        return null;
    }

    /// <summary>Computes proportional glyph spacing for the given font pixel size.</summary>
    public float GetFontSpacing(float fontSize) =>
        _ownsCustomFont ? MathF.Max(0.5f, fontSize * 0.035f) : MathF.Max(1f, fontSize * 0.08f);

    /// <summary>Measures the rendered pixel width of a single-line string.</summary>
    public int MeasureText(string text, int fontSize)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (_isHeadless || !Raylib.IsWindowReady())
            return (int)MathF.Ceiling(text.Length * fontSize * 0.56f);

        return (int)MathF.Ceiling(Raylib.MeasureTextEx(ActiveFont, text, fontSize, GetFontSpacing(fontSize)).X);
    }

    /// <summary>Returns the largest font size within bounds that fits the specified width.</summary>
    public int FitFontSize(string text, int preferredSize, int minSize, float maxWidth) =>
        FitFontSize(text, preferredSize, minSize, maxWidth, out _);

    /// <summary>Returns the largest fitting font size and outputs its measured pixel width.</summary>
    public int FitFontSize(string text, int preferredSize, int minSize, float maxWidth, out int measuredWidth)
    {
        int size = Math.Max(minSize, preferredSize);
        measuredWidth = MeasureText(text, size);
        while (size > minSize && measuredWidth > maxWidth)
        {
            size--;
            measuredWidth = MeasureText(text, size);
        }
        return size;
    }

    /// <summary>Word-wraps text into lines that fit within the specified pixel width.</summary>
    public void WrapText(string text, int fontSize, float maxWidth, List<string> output)
    {
        output.Clear();
        if (string.IsNullOrEmpty(text)) return;

        string[] paragraphs = text.Replace("\r\n", "\n").Split('\n');
        foreach (string rawPara in paragraphs)
        {
            if (rawPara.Length == 0)
            {
                output.Add("");
                continue;
            }

            string[] words = rawPara.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                output.Add("");
                continue;
            }

            string current = "";
            foreach (string word in words)
            {
                string candidate = string.IsNullOrEmpty(current) ? word : $"{current} {word}";
                if (MeasureText(candidate, fontSize) <= maxWidth)
                {
                    current = candidate;
                }
                else
                {
                    if (!string.IsNullOrEmpty(current))
                    {
                        output.Add(current);
                        current = "";
                    }

                    if (MeasureText(word, fontSize) <= maxWidth)
                        current = word;
                    else
                        SplitLongWord(word, fontSize, maxWidth, output, ref current);
                }
            }

            if (!string.IsNullOrEmpty(current))
                output.Add(current);
        }
    }

    private void SplitLongWord(string word, int fontSize, float maxWidth, List<string> output, ref string remainder)
    {
        string chunk = "";
        for (int i = 0; i < word.Length; i++)
        {
            string next = chunk + word[i];
            if (!string.IsNullOrEmpty(chunk) && MeasureText(next, fontSize) > maxWidth)
            {
                output.Add(chunk);
                chunk = word[i].ToString();
            }
            else
            {
                chunk = next;
            }
        }
        remainder = chunk;
    }

    /// <summary>Draws text at the specified position using the active font.</summary>
    public void DrawText(string text, float x, float y, int fontSize, Color color)
    {
        if (string.IsNullOrEmpty(text) || _isHeadless || !Raylib.IsWindowReady()) return;
        Raylib.DrawTextEx(ActiveFont, text, new Vector2(x, y), fontSize, GetFontSpacing(fontSize), color);
    }

    /// <summary>Draws text with a crisp dark drop shadow for readability over panels.</summary>
    public void DrawTextShadowed(string text, float x, float y, int fontSize, Color color, float shadowOffset = 1.5f)
    {
        if (string.IsNullOrEmpty(text) || _isHeadless || !Raylib.IsWindowReady()) return;
        float spacing = GetFontSpacing(fontSize);
        Font font = ActiveFont;
        Raylib.DrawTextEx(font, text, new Vector2(x + shadowOffset, y + shadowOffset), fontSize, spacing, new Color(0, 0, 0, 210));
        Raylib.DrawTextEx(font, text, new Vector2(x, y), fontSize, spacing, color);
    }

    /// <summary>Unloads any custom loaded font resource.</summary>
    public void Dispose()
    {
        if (_ownsCustomFont && !_isHeadless && Raylib.IsWindowReady() && _font.texture.id > 0)
            Raylib.UnloadFont(_font);

        _font = default;
        _ownsCustomFont = false;
    }
}
