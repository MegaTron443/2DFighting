using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Centralized color, border, and typography tokens applied by GuiFactory.
/// </summary>
public sealed class GuiTheme
{
    public Color WindowBg { get; set; } = new(16, 21, 34, 245);
    public Color PanelBg { get; set; } = new(22, 26, 38, 225);
    public Color HeaderBg { get; set; } = new(26, 34, 52, 248);
    public Color ControlBg { get; set; } = new(34, 38, 52, 232);
    public Color ControlHoverBg { get; set; } = new(56, 62, 84, 242);
    public Color ControlActiveBg { get; set; } = new(74, 84, 114, 248);
    public Color InputBg { get; set; } = new(12, 16, 26, 240);
    public Color Border { get; set; } = new(96, 112, 148, 210);
    public Color FocusedBorder { get; set; } = new(255, 204, 64, 245);
    public Color Text { get; set; } = Color.RAYWHITE;
    public Color MutedText { get; set; } = new(175, 190, 215, 235);
    public Color Accent { get; set; } = new(115, 198, 255, 255);
    public Vector3 AccentVec3 => new(Accent.r / 255f, Accent.g / 255f, Accent.b / 255f);
    public Color Danger { get; set; } = new(235, 75, 85, 255);
    public Color Success { get; set; } = new(65, 225, 130, 255);
    public Color BackdropScrim { get; set; } = new(6, 9, 16, 180);
    public GuiLength DefaultFontSize { get; set; } = GuiLength.Vh(2.4f);
    public float DefaultCornerRadius { get; set; } = 8f;
    public float DefaultBorderThickness { get; set; } = 1.6f;
    public bool UseCustomShaderBg { get; set; } = false;

    /// <summary>Creates the default dark metallic GUI theme.</summary>
    public static GuiTheme DarkDefault() => new();

    /// <summary>Creates a clean light GUI theme using custom shader background tinting.</summary>
    public static GuiTheme LightDefault() => new()
    {
        WindowBg = new Color(242, 245, 250, 248),
        PanelBg = new Color(230, 235, 243, 240),
        HeaderBg = new Color(210, 220, 235, 250),
        ControlBg = new Color(220, 226, 236, 245),
        ControlHoverBg = new Color(200, 212, 230, 250),
        ControlActiveBg = new Color(180, 196, 222, 255),
        InputBg = new Color(255, 255, 255, 255),
        Border = new Color(120, 135, 160, 220),
        FocusedBorder = new Color(40, 115, 220, 255),
        Text = new Color(24, 28, 38, 255),
        MutedText = new Color(90, 102, 122, 255),
        Accent = new Color(45, 125, 235, 255),
        BackdropScrim = new Color(20, 25, 35, 110),
        UseCustomShaderBg = true
    };
}
