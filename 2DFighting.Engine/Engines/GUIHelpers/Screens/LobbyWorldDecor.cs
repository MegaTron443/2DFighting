using System;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Renders world-space lobby room signage, dividers, training grid, GA status banner, and fighter tags.
/// </summary>
public static class LobbyWorldDecor
{
    public static void Draw(GuiContext ctx, EngineServices services, GameData data)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float groundY = PhysicsEngine.GroundY;

        DrawOfflineRoom(ctx.Fonts, sw, sh, groundY);
        DrawCenterRoom(ctx.Fonts, sw, sh, groundY);
        DrawDevAlcove(ctx.Fonts, services, sw, sh, groundY);
        DrawTrainingLab(ctx.Fonts, sw, sh);
    }

    public static void DrawFighterTags(GuiContext ctx, GameData data)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;
        int sh = PhysicsEngine.LogicalHeight;
        int tagFont = Math.Max(12, (int)(sh * 0.018f));

        if (data.Player1?.CurrentCharacter != null)
        {
            int tw = ctx.Fonts.MeasureText("P1", tagFont);
            ctx.Fonts.DrawTextShadowed("P1", data.Player1.Position.X - tw * 0.5f, data.Player1.Position.Y - data.Player1.CurrentCharacter.Height * 0.72f, tagFont, Color.SKYBLUE, 1f);
        }

        if (data.Player2?.CurrentCharacter != null)
        {
            string tag = data.Player2.IsPassiveDummy ? "SPARRING DUMMY" : "DUMMY [AI HARD]";
            int tw = ctx.Fonts.MeasureText(tag, tagFont);
            ctx.Fonts.DrawTextShadowed(tag, data.Player2.Position.X - tw * 0.5f, data.Player2.Position.Y - data.Player2.CurrentCharacter.Height * 0.72f, tagFont, data.Player2.IsPassiveDummy ? Color.GOLD : Color.RED, 1f);
        }
    }

    private static void DrawOfflineRoom(GuiFontPipeline fonts, int sw, int sh, float groundY)
    {
        Raylib.DrawRectangleRec(new Rectangle(-sw, 0f, sw * 0.995f, groundY), new Color(24, 14, 18, 125));
        int titleFont = Math.Max(18, (int)(sh * 0.034f));
        const string header = "// OFFLINE MODES & SYSTEM //";
        fonts.DrawTextShadowed(header, -sw * 0.50f - fonts.MeasureText(header, titleFont) * 0.5f, sh * 0.255f, titleFont, new Color(255, 175, 95, 255));

        float dividerTop = sh * 0.28f;
        Raylib.DrawRectangle(-3, (int)dividerTop, 6, (int)(groundY - dividerTop), new Color(255, 165, 80, 85));
        int signFont = Math.Max(12, (int)(sh * 0.018f));
        fonts.DrawTextShadowed("< OFFLINE", 10f, dividerTop - signFont - 4f, signFont, new Color(255, 185, 110, 220), 1f);
        const string backSign = "ONLINE HUB >";
        fonts.DrawTextShadowed(backSign, -fonts.MeasureText(backSign, signFont) - 10f, dividerTop - signFont - 4f, signFont, new Color(130, 210, 255, 220), 1f);
    }

    private static void DrawCenterRoom(GuiFontPipeline fonts, int sw, int sh, float groundY)
    {
        int titleFont = Math.Max(16, (int)(sh * 0.028f));
        const string header = "// ONLINE HUB & LEADERBOARDS //";
        fonts.DrawTextShadowed(header, sw * 0.50f - fonts.MeasureText(header, titleFont) * 0.5f, sh * 0.265f, titleFont, new Color(135, 210, 255, 245));

        float hatchLeft = sw * PhysicsEngine.LOBBY_HATCH_LEFT_PCT;
        float hatchRight = sw * PhysicsEngine.LOBBY_HATCH_RIGHT_PCT;
        float hatchW = hatchRight - hatchLeft;
        float shaftBottom = sh * 1.02f;
        Raylib.DrawRectangle((int)hatchLeft, (int)groundY, (int)hatchW, (int)(shaftBottom - groundY), new Color(8, 12, 20, 220));
        Raylib.DrawRectangleLinesEx(new Rectangle(hatchLeft, groundY, hatchW, shaftBottom - groundY), 2f, new Color(80, 255, 165, 160));

        int signFont = Math.Max(12, (int)(sh * 0.018f));
        const string hatchLabel = "v TRAINING LAB";
        fonts.DrawTextShadowed(hatchLabel, (hatchLeft + hatchRight - fonts.MeasureText(hatchLabel, signFont)) * 0.5f, groundY - signFont - 12f, signFont, new Color(95, 255, 175, 240), 1f);
        int subFont = Math.Max(10, (int)(sh * 0.014f));
        const string hatchSub = "CROUCH TO DROP";
        fonts.DrawTextShadowed(hatchSub, (hatchLeft + hatchRight - fonts.MeasureText(hatchSub, subFont)) * 0.5f, groundY + 18f, subFont, new Color(170, 235, 200, 210), 1f);
    }

    private static void DrawDevAlcove(GuiFontPipeline fonts, EngineServices services, int sw, int sh, float groundY)
    {
        float portalX = sw * 1.00f;
        float dividerTop = sh * 0.28f;
        Raylib.DrawRectangle((int)(portalX - 3f), (int)dividerTop, 6, (int)(groundY - dividerTop), new Color(0, 235, 220, 75));
        int signFont = Math.Max(12, (int)(sh * 0.018f));
        const string devSign = "DEV >";
        fonts.DrawTextShadowed(devSign, portalX - fonts.MeasureText(devSign, signFont) - 10f, dividerTop - signFont - 4f, signFont, new Color(110, 220, 255, 210), 1f);
        fonts.DrawTextShadowed("< ONLINE", portalX + 10f, dividerTop - signFont - 4f, signFont, new Color(135, 210, 255, 210), 1f);

        Raylib.DrawRectangleRec(new Rectangle(sw * 1.01f, 0f, sw * 0.99f, groundY), new Color(10, 12, 22, 160));
        int gridStep = Math.Max(40, (int)(sw * 0.06f));
        for (int gx = (int)(sw * 1.04f); gx < sw * 2; gx += gridStep)
            Raylib.DrawLine(gx, (int)(sh * 0.12f), gx, (int)groundY, new Color(40, 210, 220, 28));

        int devTitleSize = Math.Max(18, (int)(sh * 0.036f));
        const string devHeader = "// DEVELOPER SANDBOX ALCOVE //";
        fonts.DrawText(devHeader, sw * 1.50f - fonts.MeasureText(devHeader, devTitleSize) * 0.5f, sh * 0.210f, devTitleSize, new Color(90, 250, 235, 255));

        int hintSize = Math.Max(13, (int)(sh * 0.019f));
        const string devHint = "PUNCH OR CLICK TOOLS   |   <- WALK LEFT TO CENTER HUB";
        fonts.DrawText(devHint, sw * 1.50f - fonts.MeasureText(devHint, hintSize) * 0.5f, sh * 0.250f, hintSize, Color.LIGHTGRAY);

        string gaStatus = services.GeneticBalanceTrainer.StatusMessage;
        if (!string.IsNullOrEmpty(gaStatus))
        {
            int statusFont = Math.Max(12, (int)(sh * 0.018f));
            int stW = fonts.MeasureText(gaStatus, statusFont);
            int boxW = stW + 36;
            int boxH = statusFont + 10;
            float bx = sw * 1.50f - boxW * 0.5f;
            float by = sh * 0.278f;
            Color borderCol = services.GeneticBalanceTrainer.IsRunning ? new Color(55, 255, 165, 235) : new Color(115, 220, 255, 220);
            Raylib.DrawRectangle((int)bx, (int)by, boxW, boxH, new Color(12, 18, 30, 230));
            Raylib.DrawRectangleLines((int)bx, (int)by, boxW, boxH, borderCol);
            fonts.DrawTextShadowed(gaStatus, bx + 18f, by + 5f, statusFont, borderCol, 1f);
        }
    }

    private static void DrawTrainingLab(GuiFontPipeline fonts, int sw, int sh)
    {
        float labTop = sh;
        float labGroundY = (1.0f + PhysicsEngine.GROUND_Y_PCT) * sh;
        Raylib.DrawRectangle(0, (int)labTop, sw, sh, new Color(10, 13, 22, 245));
        Raylib.DrawRectangle(0, (int)labGroundY, sw, (int)(sh * 2.0f - labGroundY), new Color(18, 22, 34, 255));

        int stepX = Math.Max(48, (int)(sw * 0.0625f));
        for (int gx = stepX; gx < sw; gx += stepX)
            Raylib.DrawLine(gx, (int)(labTop + sh * 0.06f), gx, (int)labGroundY, new Color(65, 110, 155, 32));
        int stepY = Math.Max(42, (int)(sh * 0.09f));
        for (int gy = (int)(labTop + sh * 0.12f); gy < (int)labGroundY; gy += stepY)
            Raylib.DrawLine(0, gy, sw, gy, new Color(65, 110, 155, 24));

        Raylib.DrawLineEx(new Vector2(0f, labGroundY), new Vector2(sw, labGroundY), 3f, new Color(95, 255, 175, 210));
        float hatchLeft = sw * PhysicsEngine.LOBBY_HATCH_LEFT_PCT;
        float hatchRight = sw * PhysicsEngine.LOBBY_HATCH_RIGHT_PCT;
        Raylib.DrawRectangle((int)hatchLeft, (int)labTop, (int)(hatchRight - hatchLeft), (int)(sh * 0.03f), new Color(22, 48, 42, 180));
        Raylib.DrawRectangleLinesEx(new Rectangle(hatchLeft, labTop, hatchRight - hatchLeft, sh * 0.03f), 2f, new Color(95, 255, 175, 180));

        int titleFont = Math.Max(16, (int)(sh * 0.025f));
        const string header = "// TRAINING LAB — MOUSE-CLICK DUMMY CONTROLS //";
        fonts.DrawTextShadowed(header, sw * 0.50f - fonts.MeasureText(header, titleFont) * 0.5f, labTop + sh * 0.24f, titleFont, new Color(110, 255, 190, 245));
    }
}
