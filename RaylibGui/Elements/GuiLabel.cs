using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Single-line auto-fitted or multi-line wrapped text element.
/// </summary>
public class GuiLabel : GuiElement
{
    private readonly List<string> _wrappedLines = new();
    private string _cachedText = "";
    private int _cachedFont = -1;
    private float _cachedWidth = -1f;

    public string Text { get; set; } = "";
    public Func<GuiContext, string>? TextProvider { get; set; }
    public bool Wrap { get; set; }
    public bool AutoFit { get; set; } = true;
    public int MinFontSize { get; set; } = 11;
    public float ShadowOffset { get; set; } = 1f;
    public bool UseShadow { get; set; } = true;

    /// <summary>Creates a text label element.</summary>
    public GuiLabel(string text = "")
    {
        Text = text ?? "";
        Style.DrawBackground = false;
        Style.TextAlign = GuiTextAlign.Left;
        Style.VerticalTextAlign = GuiVerticalAlign.Middle;
    }

    public override bool CapturesPointer => false;

    protected override void UpdateSelf(GuiContext ctx)
    {
        if (TextProvider != null)
            Text = TextProvider(ctx) ?? "";
    }

    /// <summary>Computes preferred dimensions for single-line or wrapped text.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        int fontPx = ResolveFontSize(ctx, MinFontSize);
        if (string.IsNullOrEmpty(Text)) return new Vector2(0f, fontPx + Style.Padding.Vertical);

        if (Wrap && available.X > 20f)
        {
            ctx.Fonts.WrapText(Text, fontPx, MathF.Max(20f, available.X - Style.Padding.Horizontal), _wrappedLines);
            float lineH = MathF.Ceiling(fontPx * 1.28f);
            return new Vector2(available.X, _wrappedLines.Count * lineH + Style.Padding.Vertical);
        }

        int tw = ctx.Fonts.MeasureText(Text, fontPx);
        return new Vector2(tw + Style.Padding.Horizontal + 2f, fontPx + Style.Padding.Vertical + 4f);
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        base.DrawSelf(ctx);
        if (string.IsNullOrEmpty(Text)) return;

        Rectangle rect = ContentRect;
        int prefFont = ResolveFontSize(ctx, MinFontSize);
        if (!Wrap && rect.height > 4f)
            prefFont = Math.Min(prefFont, Math.Max(MinFontSize, (int)MathF.Floor(rect.height * 0.88f)));

        if (Wrap)
        {
            if (!string.Equals(_cachedText, Text, StringComparison.Ordinal) ||
                _cachedFont != prefFont ||
                MathF.Abs(_cachedWidth - rect.width) > 1f)
            {
                _cachedText = Text;
                _cachedFont = prefFont;
                _cachedWidth = rect.width;
                ctx.Fonts.WrapText(Text, prefFont, MathF.Max(16f, rect.width), _wrappedLines);
            }

            float lineH = MathF.Ceiling(prefFont * 1.28f);
            float totalH = _wrappedLines.Count * lineH;
            float y = Style.VerticalTextAlign switch
            {
                GuiVerticalAlign.Top    => rect.y,
                GuiVerticalAlign.Bottom => rect.y + rect.height - totalH,
                _                       => rect.y + (rect.height - totalH) * 0.5f
            };

            for (int i = 0; i < _wrappedLines.Count; i++)
            {
                string line = _wrappedLines[i];
                int lw = ctx.Fonts.MeasureText(line, prefFont);
                float x = AlignX(rect, lw);
                DrawLine(ctx, line, x, y + i * lineH, prefFont);
            }
            return;
        }

        int tw = 0;
        int fontPx = AutoFit
            ? ctx.Fonts.FitFontSize(Text, prefFont, MinFontSize, MathF.Max(12f, rect.width), out tw)
            : prefFont;
        int textW = AutoFit ? tw : ctx.Fonts.MeasureText(Text, fontPx);

        float drawX = AlignX(rect, textW);
        float drawY = Style.VerticalTextAlign switch
        {
            GuiVerticalAlign.Top    => rect.y,
            GuiVerticalAlign.Bottom => rect.y + rect.height - fontPx,
            _                       => rect.y + (rect.height - fontPx) * 0.5f
        };
        DrawLine(ctx, Text, drawX, drawY, fontPx);
    }

    private float AlignX(Rectangle rect, float textW) => Style.TextAlign switch
    {
        GuiTextAlign.Center => rect.x + (rect.width - textW) * 0.5f,
        GuiTextAlign.Right  => rect.x + rect.width - textW,
        _                   => rect.x
    };

    private void DrawLine(GuiContext ctx, string line, float x, float y, int fontPx)
    {
        if (UseShadow)
            ctx.Fonts.DrawTextShadowed(line, x, y, fontPx, Style.TextColor, ShadowOffset);
        else
            ctx.Fonts.DrawText(line, x, y, fontPx, Style.TextColor);
    }
}
