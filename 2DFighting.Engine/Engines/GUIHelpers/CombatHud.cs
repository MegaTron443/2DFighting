using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Live match HUD built from RaylibGui elements (health bars, partner bars, cooldown pills, timer, combos, net stats).
/// </summary>
public sealed class CombatHud
{
    private readonly GuiContext _ctx;
    private readonly GuiLabel _p1Name;
    private readonly GuiLabel _p2Name;
    private readonly GuiProgressBar _p1Bar;
    private readonly GuiProgressBar _p2Bar;
    private readonly GuiProgressBar _p1PartnerBar;
    private readonly GuiProgressBar _p2PartnerBar;
    private readonly GuiLabel _p1PartnerLbl;
    private readonly GuiLabel _p2PartnerLbl;
    private readonly GuiProgressBar _p1TagPill;
    private readonly GuiProgressBar _p1AstPill;
    private readonly GuiProgressBar _p2TagPill;
    private readonly GuiProgressBar _p2AstPill;

    private readonly GuiContainer _timerBox;
    private readonly GuiLabel _timerText;
    private readonly GuiLabel _roundLabel;
    private readonly GuiLabel _announcementLabel;
    private readonly GuiLabel _p1ComboLabel;
    private readonly GuiLabel _p2ComboLabel;
    private readonly GuiLabel _netStatsLabel;
    private readonly GuiLabel _netWarnLabel;

    private readonly List<GuiProgressBar> _p1Cooldowns = new();
    private readonly List<GuiProgressBar> _p2Cooldowns = new();

    private float _p1Trail = 1f;
    private float _p2Trail = 1f;
    private int _lastTimerSec = -1;
    private int _lastRound = -1;
    private int _lastP1Combo = -1;
    private int _lastP2Combo = -1;

    public CombatHud(GuiContext ctx, GuiContainer parent)
    {
        _ctx = ctx;

        _p1Name = CreateAbsLabel(ctx, 10f, 2.2f, 32f, 2.5f, GuiTextAlign.Left, Color.WHITE, 1.7f);
        _p2Name = CreateAbsLabel(ctx, 58f, 2.2f, 32f, 2.5f, GuiTextAlign.Right, Color.WHITE, 1.7f);

        _p1Bar = CreateBar(ctx, 10f, 5f, 32f, 4.5f, new Color(235, 45, 60, 255), rtl: false);
        _p2Bar = CreateBar(ctx, 58f, 5f, 32f, 4.5f, new Color(50, 135, 255, 255), rtl: true);

        _p1PartnerBar = CreateBar(ctx, 10f, 10.1f, 19.2f, 2.2f, new Color(55, 210, 175, 255), rtl: false);
        _p2PartnerBar = CreateBar(ctx, 70.8f, 10.1f, 19.2f, 2.2f, new Color(135, 110, 255, 255), rtl: true);
        _p1PartnerLbl = CreateAbsLabel(ctx, 10f, 12.6f, 24f, 2.0f, GuiTextAlign.Left, new Color(210, 235, 245, 255), 1.5f);
        _p2PartnerLbl = CreateAbsLabel(ctx, 66f, 12.6f, 24f, 2.0f, GuiTextAlign.Right, new Color(210, 235, 245, 255), 1.5f);

        _p1TagPill = CreateBar(ctx, 29.8f, 10.1f, 5.8f, 2.2f, Color.DARKGREEN, rtl: false);
        _p1AstPill = CreateBar(ctx, 36.2f, 10.1f, 5.8f, 2.2f, Color.DARKGREEN, rtl: false);
        _p2TagPill = CreateBar(ctx, 58.0f, 10.1f, 5.8f, 2.2f, Color.DARKGREEN, rtl: true);
        _p2AstPill = CreateBar(ctx, 64.4f, 10.1f, 5.8f, 2.2f, Color.DARKGREEN, rtl: true);

        _timerBox = ctx.Factory.Panel()
            .Absolute(left: GuiLength.Pct(46f), top: GuiLength.Pct(4f))
            .Size(GuiLength.Pct(8f), GuiLength.Pct(6.5f))
            .Accent(1f, 0.82f, 0.28f)
            .Justify(GuiJustify.Center)
            .Align(GuiAlign.Center);

        _timerText = ctx.Factory.Label("00")
            .TextAlign(GuiTextAlign.Center)
            .TextColor(Color.WHITE)
            .FontSize(GuiLength.Vh(4.3f))
            .Size(GuiLength.Fill(), GuiLength.Fill());
        _timerBox.AddChild(_timerText);

        _roundLabel = CreateAbsLabel(ctx, 43f, 11.2f, 14f, 2.6f, GuiTextAlign.Center, new Color(215, 220, 235, 255), 2.0f);
        _announcementLabel = CreateAbsLabel(ctx, 15f, 34f, 70f, 7f, GuiTextAlign.Center, Color.GOLD, 5.5f);
        _announcementLabel.ShadowOffset = 3f;

        _p1ComboLabel = CreateAbsLabel(ctx, 10f, 16f, 28f, 5f, GuiTextAlign.Left, Color.GOLD, 4.3f);
        _p2ComboLabel = CreateAbsLabel(ctx, 62f, 16f, 28f, 5f, GuiTextAlign.Right, Color.GOLD, 4.3f);

        _netStatsLabel = CreateAbsLabel(ctx, 25f, 1.0f, 50f, 2.4f, GuiTextAlign.Center, new Color(135, 225, 255, 255), 1.65f);
        _netWarnLabel = CreateAbsLabel(ctx, 25f, 14f, 50f, 2.8f, GuiTextAlign.Center, Color.YELLOW, 1.8f);

        parent.AddRange(
            _p1Name, _p2Name, _p1Bar, _p2Bar,
            _p1PartnerBar, _p2PartnerBar, _p1PartnerLbl, _p2PartnerLbl,
            _p1TagPill, _p1AstPill, _p2TagPill, _p2AstPill,
            _timerBox, _roundLabel, _announcementLabel,
            _p1ComboLabel, _p2ComboLabel, _netStatsLabel, _netWarnLabel);

        for (int i = 0; i < 6; i++)
        {
            var b1 = CreateBar(ctx, 10f + i * 4.8f, 10.5f, 4.2f, 2.2f, Color.DARKGREEN, rtl: false);
            var b2 = CreateBar(ctx, 85.8f - i * 4.8f, 10.5f, 4.2f, 2.2f, Color.DARKGREEN, rtl: true);
            b1.IsVisible = false;
            b2.IsVisible = false;
            b1.Style.FontSize = GuiLength.Vh(1.4f);
            b2.Style.FontSize = GuiLength.Vh(1.4f);
            _p1Cooldowns.Add(b1);
            _p2Cooldowns.Add(b2);
            parent.AddRange(b1, b2);
        }
    }

    private static GuiLabel CreateAbsLabel(GuiContext ctx, float xPct, float yPct, float wPct, float hPct, GuiTextAlign align, Color col, float fontVh) =>
        ctx.Factory.Label("")
            .Absolute(left: GuiLength.Pct(xPct), top: GuiLength.Pct(yPct))
            .Size(GuiLength.Pct(wPct), GuiLength.Pct(hPct))
            .TextAlign(align)
            .TextColor(col)
            .FontSize(GuiLength.Vh(fontVh));

    private static GuiProgressBar CreateBar(GuiContext ctx, float xPct, float yPct, float wPct, float hPct, Color fill, bool rtl)
    {
        var bar = ctx.Factory.ProgressBar(1f)
            .Absolute(left: GuiLength.Pct(xPct), top: GuiLength.Pct(yPct))
            .Size(GuiLength.Pct(wPct), GuiLength.Pct(hPct));
        bar.FillColor = fill;
        bar.RightToLeft = rtl;
        bar.Style.BorderColor = new Color(220, 225, 240, 255);
        bar.Style.BorderThickness = 2f;
        bar.Style.FontSize = GuiLength.Vh(1.35f);
        return bar;
    }

    public void Sync(GameData data)
    {
        if (data.Player1 == null || data.Player2 == null) return;

        Player p1 = data.Player1;
        Player p2 = data.Player2;
        float dt = _ctx.DeltaTime;

        float p1Pct = Math.Clamp(p1.Health / (float)Math.Max(1, p1.ActiveMember.MaxHealth), 0f, 1f);
        float p2Pct = Math.Clamp(p2.Health / (float)Math.Max(1, p2.ActiveMember.MaxHealth), 0f, 1f);
        _p1Trail = UpdateTrail(_p1Trail, p1Pct, p1.IsInHitstun, dt);
        _p2Trail = UpdateTrail(_p2Trail, p2Pct, p2.IsInHitstun, dt);

        _p1Name.Text = (p1.CurrentCharacter?.Name ?? p1.Name).ToUpperInvariant();
        _p2Name.Text = (p2.CurrentCharacter?.Name ?? p2.Name).ToUpperInvariant();
        _p1Bar.Value = p1Pct;
        _p1Bar.TrailValue = _p1Trail;
        _p2Bar.Value = p2Pct;
        _p2Bar.TrailValue = _p2Trail;

        SyncPartner(p1, _p1PartnerBar, _p1PartnerLbl, _p1TagPill, _p1AstPill, rtl: false);
        SyncPartner(p2, _p2PartnerBar, _p2PartnerLbl, _p2TagPill, _p2AstPill, rtl: true);
        SyncCooldowns(p1, _p1Cooldowns, p1.IsTagTeam ? 15.5f : 10.5f);
        SyncCooldowns(p2, _p2Cooldowns, p2.IsTagTeam ? 15.5f : 10.5f);

        MatchManager? match = data.Services?.Match;
        int sec = (int)MathF.Ceiling(match?.RoundTimer ?? PhysicsEngine.RoundTimer);
        if (sec != _lastTimerSec) { _lastTimerSec = sec; _timerText.Text = sec.ToString("00"); }

        int round = match?.CurrentRound ?? PhysicsEngine.CurrentRound;
        if (round != _lastRound) { _lastRound = round; _roundLabel.Text = $"ROUND {round}"; }

        string announce = match?.RoundAnnouncement ?? PhysicsEngine.RoundAnnouncement;
        _announcementLabel.IsVisible = !string.IsNullOrEmpty(announce);
        _announcementLabel.Text = announce;

        SyncCombo(p1.ComboCount, ref _lastP1Combo, _p1ComboLabel, p1.IsTagTeam);
        SyncCombo(p2.ComboCount, ref _lastP2Combo, _p2ComboLabel, p2.IsTagTeam);

        OnlineMatchSession? net = data.Services?.OnlineSession;
        bool netActive = net is { IsActive: true };
        _netStatsLabel.IsVisible = netActive;
        if (netActive && net != null)
        {
            _netStatsLabel.Text = $"PING: {net.PingMs}ms  |  DELAY: {net.InputDelayFrames}f  |  ROLLBACKS: {net.RollbackCount}";
            _netStatsLabel.Style.TextColor = net.DesyncDetected ? Color.RED : (net.IsStalledWaitingForPeer ? Color.YELLOW : new Color(135, 225, 255, 255));
            _netWarnLabel.IsVisible = net.DesyncDetected || net.IsStalledWaitingForPeer;
            _netWarnLabel.Text = net.DesyncDetected ? "NET DESYNC DETECTED!" : "WAITING FOR PEER INPUT...";
            _netWarnLabel.Style.TextColor = net.DesyncDetected ? Color.RED : Color.YELLOW;
        }
        else
        {
            _netWarnLabel.IsVisible = false;
        }
    }

    private static float UpdateTrail(float current, float target, bool inHitstun, float dt)
    {
        if (target > current) return target;
        if (!inHitstun && current > target) return MathF.Max(target, current - dt * 0.45f);
        return current;
    }

    private static void SyncPartner(Player player, GuiProgressBar bar, GuiLabel lbl, GuiProgressBar tagPill, GuiProgressBar astPill, bool rtl)
    {
        bool show = player.IsTagTeam && player.ActivePartnerCharacter != null;
        bar.IsVisible = lbl.IsVisible = tagPill.IsVisible = astPill.IsVisible = show;
        if (!show) return;

        TagTeamMember partner = player.PartnerMember;
        bar.Value = Math.Clamp(partner.Health / (float)Math.Max(1, partner.MaxHealth), 0f, 1f);
        bar.TrailValue = partner.IsAlive ? Math.Clamp((partner.Health + partner.RecoverableHealth) / (float)Math.Max(1, partner.MaxHealth), 0f, 1f) : -1f;
        bar.FillColor = partner.IsAlive ? (rtl ? new Color(135, 110, 255, 255) : new Color(55, 210, 175, 255)) : Color.DARKGRAY;

        lbl.Text = partner.IsAlive
            ? $"PARTNER: {player.ActivePartnerCharacter!.Name.ToUpperInvariant()}"
            : $"PARTNER: {player.ActivePartnerCharacter!.Name.ToUpperInvariant()} [K.O.]";
        lbl.Style.TextColor = partner.IsAlive ? new Color(210, 235, 245, 255) : Color.GRAY;

        SyncPill(tagPill, "TAG", player.TagCooldownTimer, Player.TAG_SWITCH_COOLDOWN, partner.IsAlive);
        SyncPill(astPill, "AST", player.AssistCooldownTimer, Player.ASSIST_COOLDOWN, partner.IsAlive);
    }

    private static void SyncPill(GuiProgressBar pill, string label, float rem, float maxCd, bool enabled)
    {
        pill.Value = !enabled ? 0f : (rem <= 0f ? 1f : 1f - Math.Clamp(rem / MathF.Max(0.01f, maxCd), 0f, 1f));
        pill.FillColor = !enabled ? Color.DARKGRAY : (rem <= 0f ? Color.DARKGREEN : Color.ORANGE);
        pill.Label = !enabled ? $"{label} KO" : (rem <= 0f ? $"{label} RDY" : $"{label} {rem:0.0}s");
    }

    private static void SyncCooldowns(Player player, List<GuiProgressBar> bars, float yPct)
    {
        for (int i = 0; i < bars.Count; i++) bars[i].IsVisible = false;
        if (player.CurrentCharacter == null) return;

        var skills = player.CurrentCharacter.SkillController.SkillList;
        int idx = 0;
        for (int i = 0; i < skills.Count && idx < bars.Count; i++)
        {
            var skill = skills[i];
            if (skill.CooldownTime <= 0f) continue;

            GuiProgressBar bar = bars[idx++];
            bar.IsVisible = true;
            bar.Style.Top = GuiLength.Pct(yPct);
            bar.Value = 1f - Math.Clamp(skill.CurrentCooldown / skill.CooldownTime, 0f, 1f);
            bar.FillColor = skill.CurrentCooldown <= 0f ? Color.DARKGREEN : Color.ORANGE;
            bar.Label = skill.ShortLabel;
        }
    }

    private static void SyncCombo(int combo, ref int cached, GuiLabel label, bool isTag)
    {
        label.IsVisible = combo >= 2;
        if (combo < 2) return;
        label.Style.Top = GuiLength.Pct(isTag ? 21f : 16f);
        if (combo != cached)
        {
            cached = combo;
            label.Text = $"{combo} HIT COMBO!";
        }
    }

    public void DrawRoundPips(GuiContext ctx, GameData data)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady() || data.Player1 == null || data.Player2 == null) return;
        int sw = (int)ctx.ViewportWidth;
        int sh = (int)ctx.ViewportHeight;
        float radius = sh * 0.011f;
        int y = (int)(sh * 0.03f);
        int spacing = (int)(radius * 2.6f);

        for (int i = 0; i < MatchManager.RoundsToWin; i++)
        {
            int p1X = (int)(sw * 0.41f) - (i * spacing);
            Raylib.DrawCircle(p1X, y, radius, i < data.Player1.RoundsWon ? Color.GOLD : Color.DARKGRAY);
            Raylib.DrawCircleLines(p1X, y, radius, Color.BLACK);

            int p2X = (int)(sw * 0.59f) + (i * spacing);
            Raylib.DrawCircle(p2X, y, radius, i < data.Player2.RoundsWon ? Color.GOLD : Color.DARKGRAY);
            Raylib.DrawCircleLines(p2X, y, radius, Color.BLACK);
        }
    }
}
