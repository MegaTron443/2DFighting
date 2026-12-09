using System;
using Raylib_cs;

public class PlayingHudScreen : IUIScreen
{
    public void Initialize() { }

    public void Update(ButtonContext context) { }

    public void Draw(GameData data)
    {
        if (data.Services is { Match.IsTrainingMode: true, OnlineSession.IsActive: false })
        {
            DrawLogicOnlyTrainingOverlay(data);
            return;
        }

        CombatHUD.Draw(data);
    }

    private static void DrawLogicOnlyTrainingOverlay(GameData data)
    {
        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();
        EngineServices services = data.Services!;
        MatchManager match = services.Match;

        int padX = Math.Max(32, (int)(sw * 0.06f));
        int titleFont = Math.Max(20, (int)(sh * 0.036f));
        int bodyFont = Math.Max(14, (int)(sh * 0.022f));
        int smallFont = Math.Max(12, (int)(sh * 0.018f));

        Raylib.DrawText("AI VS AI TRAINING - LOGIC-ONLY SIMULATION", padX, (int)(sh * 0.08f), titleFont, new Color(110, 235, 160, 255));

        string vramText = $"Shaders in VRAM: {services.ShaderManager.LoadedShaderCount}  |  Sprite Textures: {CharacterLoader.LoadedTextureCount}  |  Scene/PostFX/VFX/Audio: OFF";
        Raylib.DrawText(vramText, padX, (int)(sh * 0.14f), smallFont, new Color(160, 175, 195, 255));

        Player? p1 = data.Player1;
        Player? p2 = data.Player2;
        if (p1 != null && p2 != null)
        {
            string p1Name = p1.CurrentCharacter?.Name ?? p1.Name;
            string p2Name = p2.CurrentCharacter?.Name ?? p2.Name;
            string matchupText = $"ROUND {match.CurrentRound}  |  TIME {(int)MathF.Ceiling(match.RoundTimer):00}s  |  {p1Name} ({p1.RoundsWon}W) VS {p2Name} ({p2.RoundsWon}W)";
            Raylib.DrawText(matchupText, padX, (int)(sh * 0.22f), bodyFont, Color.WHITE);

            int barW = (int)(sw * 0.36f);
            int barH = Math.Max(18, (int)(sh * 0.03f));
            int barY = (int)(sh * 0.29f);

            DrawPlainHpBar(padX, barY, barW, barH, p1, p1Name, new Color(220, 65, 75, 255), smallFont);
            DrawPlainHpBar(sw - padX - barW, barY, barW, barH, p2, p2Name, new Color(65, 145, 235, 255), smallFont);
        }

        string episodeText = $"Episodes Learned: {MacroTacticalModel.SharedInstance.EpisodesTrained}";
        Raylib.DrawText(episodeText, padX, (int)(sh * 0.44f), bodyFont, new Color(245, 205, 85, 255));

        string pauseHint = $"Press {data.AppConfig.Controls.Pause} to Pause / Return to Menu";
        Raylib.DrawText(pauseHint, padX, sh - Math.Max(48, (int)(sh * 0.08f)), smallFont, new Color(185, 195, 210, 255));
    }

    private static void DrawPlainHpBar(int x, int y, int width, int height, Player player, string name, Color fillColor, int fontSize)
    {
        int maxHp = Math.Max(1, player.ActiveMember.MaxHealth);
        float pct = Math.Clamp(player.Health / (float)maxHp, 0f, 1f);
        int fillW = (int)MathF.Round(width * pct);

        Raylib.DrawText($"{name}: {player.Health}/{maxHp} HP", x, y - fontSize - 6, fontSize, Color.LIGHTGRAY);
        Raylib.DrawRectangle(x, y, width, height, new Color(28, 32, 42, 255));
        if (fillW > 0)
            Raylib.DrawRectangle(x, y, fillW, height, fillColor);
        Raylib.DrawRectangleLines(x, y, width, height, new Color(180, 190, 210, 255));
    }
}
