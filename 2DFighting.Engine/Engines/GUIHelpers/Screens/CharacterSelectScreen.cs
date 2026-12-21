using System;
using System.Numerics;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Character select screen for local 1v1/2v2 and Steam online lobbies, built declaratively on RaylibGui.
/// </summary>
public sealed class CharacterSelectScreen : GuiScreen
{
    private readonly EngineServices _services;
    private SteamLobbyManager LobbyManager => _services.SteamWrapper.LobbyManager;

    private readonly GuiLabel _p1Header;
    private readonly GuiLabel _p2Header;
    private readonly GuiRadioGroup _p1SlotTabs;
    private readonly GuiRadioGroup _p2SlotTabs;
    private readonly PaginatedRosterWidget _p1Roster;
    private readonly PaginatedRosterWidget _p2Roster;
    private readonly GuiContainer _p1LockOverlay;
    private readonly GuiContainer _p2LockOverlay;
    private readonly GuiScrollText _p1Desc;
    private readonly GuiScrollText _p2Desc;
    private readonly GuiLabel _statusLabel;
    private readonly GuiButton _startBtn;

    private int _p1PickSlot;
    private int _p2PickSlot;
    private int _knownCatalogVersion = -1;
    private bool _knownIsOnline;
    private int _knownLocalSlot = -1;
    private string _knownP1Key = "";
    private string _knownP2Key = "";

    private bool Is2v2Mode =>
        string.Equals(_services.Match.CurrentMatchMode, "2v2", StringComparison.OrdinalIgnoreCase) ||
        (LobbyManager.IsInMatchLobby && LobbyManager.Is2v2Lobby);

    public CharacterSelectScreen(GuiContext ctx, EngineServices services)
        : base(GUIEngine.CharacterSelectScreenId, zIndex: 10)
    {
        _services = services;
        CanFocus = true;

        Root.Style.Display = GuiDisplay.Column;
        Root.Style.Padding = GuiEdges.Symmetric(20f, 32f);
        Root.Style.Gap = 10f;

        var columns = ctx.Factory.Row().Gap(28f).Height(GuiLength.Fill());

        // Player 1 column
        var p1Col = ctx.Factory.Column().Width(GuiLength.Fill()).Gap(6f);
        _p1Header = ctx.Factory.Label("P1: None").TextColor(Color.DARKBLUE).FontSize(GuiLength.Vh(2.7f)).Height(GuiLength.Vh(3.5f));
        _p1SlotTabs = ctx.Factory.RadioGroup(new[] { "SLOT 1: POINT", "SLOT 2: PARTNER" }, 0, GuiRadioStyle.TabButton, GuiDisplay.Row, (_, idx, _) => _p1PickSlot = idx)
            .Height(GuiLength.Vh(3.8f));
        _p1SlotTabs.Style.AccentColor = new Vector3(0.30f, 0.72f, 1.0f);
        _p1SlotTabs.Style.FontSize = GuiLength.Vh(1.65f);

        var p1RosterStack = ctx.Factory.Stack().Height(GuiLength.Pct(46f));
        _p1Roster = new PaginatedRosterWidget(ctx, services, 4, 2) { AccentColor = new Vector3(0.30f, 0.72f, 1.0f) };
        _p1Roster.Size(GuiLength.Fill(), GuiLength.Fill());
        _p1LockOverlay = BuildLockOverlay(ctx);
        p1RosterStack.AddRange(_p1Roster, _p1LockOverlay);

        _p1Desc = ctx.Factory.ScrollText("PLAYER 1 FIGHTER", "Select a fighter on the left roster.")
            .Height(GuiLength.Fill())
            .Accent(0.30f, 0.72f, 1.0f);
        _p1Desc.Style.FontSize = GuiLength.Vh(1.9f);
        p1Col.AddRange(_p1Header, _p1SlotTabs, p1RosterStack, _p1Desc);

        // Player 2 column
        var p2Col = ctx.Factory.Column().Width(GuiLength.Fill()).Gap(6f);
        _p2Header = ctx.Factory.Label("P2: None").TextColor(Color.MAROON).FontSize(GuiLength.Vh(2.7f)).Height(GuiLength.Vh(3.5f));
        _p2SlotTabs = ctx.Factory.RadioGroup(new[] { "SLOT 1: POINT", "SLOT 2: PARTNER" }, 0, GuiRadioStyle.TabButton, GuiDisplay.Row, (_, idx, _) => _p2PickSlot = idx)
            .Height(GuiLength.Vh(3.8f));
        _p2SlotTabs.Style.AccentColor = new Vector3(1.0f, 0.35f, 0.35f);
        _p2SlotTabs.Style.FontSize = GuiLength.Vh(1.65f);

        var p2RosterStack = ctx.Factory.Stack().Height(GuiLength.Pct(46f));
        _p2Roster = new PaginatedRosterWidget(ctx, services, 4, 2) { AccentColor = new Vector3(1.0f, 0.35f, 0.35f) };
        _p2Roster.Size(GuiLength.Fill(), GuiLength.Fill());
        _p2LockOverlay = BuildLockOverlay(ctx);
        p2RosterStack.AddRange(_p2Roster, _p2LockOverlay);

        _p2Desc = ctx.Factory.ScrollText("PLAYER 2 FIGHTER", "Select a fighter on the right roster.")
            .Height(GuiLength.Fill())
            .Accent(1.0f, 0.35f, 0.35f);
        _p2Desc.Style.FontSize = GuiLength.Vh(1.9f);
        p2Col.AddRange(_p2Header, _p2SlotTabs, p2RosterStack, _p2Desc);

        columns.AddRange(p1Col, p2Col);

        _statusLabel = ctx.Factory.Label("")
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.4f))
            .Height(GuiLength.Vh(3.6f));

        var footer = ctx.Factory.Row()
            .Height(GuiLength.Vh(8f))
            .Justify(GuiJustify.SpaceBetween)
            .Align(GuiAlign.Center);

        var backBtn = ctx.Factory.Button("BACK TO LOBBY", _ =>
        {
            _p1PickSlot = 0;
            _p2PickSlot = 0;
            if (LobbyManager.IsInMatchLobby) LobbyManager.LeaveLobby();
            GameState.SetState(State.MainMenu);
        }).Size(GuiLength.Vw(18f), GuiLength.Vh(6.2f)).Accent(0.60f, 0.65f, 0.80f);

        _startBtn = ctx.Factory.Button("START MATCH", OnStartOrReady)
            .Size(GuiLength.Vw(24f), GuiLength.Fill())
            .Accent(0.25f, 0.90f, 0.48f);

        var spacer = ctx.Factory.Column().Size(GuiLength.Vw(18f), GuiLength.Px(1f));
        footer.AddRange(backBtn, _startBtn, spacer);

        AddRange(columns, _statusLabel, footer);
    }

    private static GuiContainer BuildLockOverlay(GuiContext ctx)
    {
        var overlay = ctx.Factory.Panel()
            .Size(GuiLength.Fill(), GuiLength.Fill())
            .ShaderPanel(false)
            .Bg(new Color(10, 12, 20, 175))
            .Border(new Color(165, 175, 205, 185), 1.5f)
            .Justify(GuiJustify.Center)
            .Align(GuiAlign.Center)
            .Visible(false);

        var badge = ctx.Factory.Panel()
            .Size(GuiLength.Auto, GuiLength.Px(42f))
            .Padding(8f, 18f)
            .ShaderPanel(false)
            .Bg(new Color(18, 22, 34, 235))
            .Border(new Color(255, 195, 80, 220), 1.5f)
            .Justify(GuiJustify.Center)
            .Align(GuiAlign.Center);
        badge.AddChild(ctx.Factory.Label("OPPONENT ROSTER (LOCKED)")
            .TextColor(new Color(255, 210, 110, 255))
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.0f)));
        overlay.AddChild(badge);
        return overlay;
    }

    private void RefreshRosters()
    {
        string[] fighters = _services.FilteredFighters.Length > 0 ? _services.FilteredFighters : _services.AvailableFighters;
        bool isOnline = LobbyManager.IsInMatchLobby;

        if (!isOnline || LobbyManager.LocalSlot == 0)
            _p1Roster.SetFighters(fighters, (id, s) => AssignFighter(s, 0, id));
        else
            _p1Roster.SetFighters(fighters, (_, _) => { });

        if (!isOnline || LobbyManager.LocalSlot == 1)
            _p2Roster.SetFighters(fighters, (id, s) => AssignFighter(s, 1, id));
        else
            _p2Roster.SetFighters(fighters, (_, _) => { });

        _knownCatalogVersion = _services.ModManager.CatalogVersion;
        _knownIsOnline = isOnline;
        _knownLocalSlot = LobbyManager.LocalSlot;
    }

    private void AssignFighter(GameGuiSession session, int slot, string fighterId)
    {
        if (LobbyManager.IsInMatchLobby && slot != LobbyManager.LocalSlot) return;

        Player? target = slot == 0 ? session.Data.Player1 : session.Data.Player2;
        if (target == null) return;

        if (Is2v2Mode)
        {
            int pickSlot = slot == 0 ? _p1PickSlot : _p2PickSlot;
            if (pickSlot == 0)
            {
                Character primary = session.Data.LuaEngine.CreateCharacter(fighterId, slot: slot);
                Character? existingPartner = target.PartnerCharacter;
                target.SetTeam(primary, existingPartner);
                if (existingPartner == null)
                {
                    if (slot == 0) { _p1PickSlot = 1; _p1SlotTabs.Select(1, null, false); }
                    else { _p2PickSlot = 1; _p2SlotTabs.Select(1, null, false); }
                }
            }
            else
            {
                Character partner = session.Data.LuaEngine.CreateCharacter(fighterId, slot: slot + 2);
                target.SetPartnerCharacter(partner);
            }

            if (LobbyManager.IsInMatchLobby && target.PrimaryCharacter != null)
            {
                Character pChar = target.PrimaryCharacter;
                Character? part = target.PartnerCharacter;
                LobbyManager.SetLocalSelection(pChar.CharacterId, pChar.ScriptHash, pChar.BaseScriptHash, false, pChar.WorkshopId,
                    part?.CharacterId ?? "", part?.ScriptHash ?? "", part?.BaseScriptHash ?? "", part?.WorkshopId ?? 0UL);
            }
            return;
        }

        Character ch = session.Data.LuaEngine.CreateCharacter(fighterId, slot: slot);
        target.ChangeCharacter(ch);
        if (LobbyManager.IsInMatchLobby)
            LobbyManager.SetLocalSelection(ch.CharacterId, ch.ScriptHash, ch.BaseScriptHash, false, ch.WorkshopId);
    }

    private void OnStartOrReady(GuiContext ctx)
    {
        if (!ctx.TryGetService(out GameGuiSession session)) return;
        bool is2v2 = Is2v2Mode;

        if (LobbyManager.IsInMatchLobby)
        {
            Player? local = LobbyManager.LocalSlot == 0 ? session.Data.Player1 : session.Data.Player2;
            Character? c = local?.PrimaryCharacter;
            Character? p = local?.PartnerCharacter;
            if (c == null || (is2v2 && p == null)) return;

            LobbyManager.SetLocalSelection(c.CharacterId, c.ScriptHash, c.BaseScriptHash, true, c.WorkshopId,
                is2v2 ? p!.CharacterId : "", is2v2 ? p!.ScriptHash : "", is2v2 ? p!.BaseScriptHash : "", is2v2 ? p!.WorkshopId : 0UL);

            if (LobbyManager.HandshakeState == ModHandshakeState.Verified && LobbyManager.PeerReady && LobbyManager.IsHost)
                LobbyManager.TryRequestMatchStart();
            return;
        }

        bool p1Ready = session.Data.Player1?.PrimaryCharacter != null && (!is2v2 || session.Data.Player1?.PartnerCharacter != null);
        bool p2Ready = session.Data.Player2?.PrimaryCharacter != null && (!is2v2 || session.Data.Player2?.PartnerCharacter != null);
        if (p1Ready && p2Ready)
        {
            _p1PickSlot = 0;
            _p2PickSlot = 0;
            _services.SceneManager.LoadMatchScene();
            _services.Match.ResetMatch(session.Data.Player1!, session.Data.Player2!, _services.Projectiles);
            _services.PruneUnusedCharacterSpriteSheets();
            GameState.SetState(State.Playing);
        }
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (!ctx.TryGetService(out GameGuiSession session))
            return;

        bool isOnline = LobbyManager.IsInMatchLobby;
        if (_knownCatalogVersion != _services.ModManager.CatalogVersion || _knownIsOnline != isOnline || _knownLocalSlot != LobbyManager.LocalSlot)
            RefreshRosters();

        bool is2v2 = Is2v2Mode;
        if (!is2v2) { _p1PickSlot = 0; _p2PickSlot = 0; }
        _p1SlotTabs.IsVisible = is2v2;
        _p2SlotTabs.IsVisible = is2v2;

        _p1Roster.IsEnabled = !isOnline || LobbyManager.LocalSlot == 0;
        _p2Roster.IsEnabled = !isOnline || LobbyManager.LocalSlot == 1;
        _p1LockOverlay.IsVisible = isOnline && LobbyManager.LocalSlot != 0;
        _p2LockOverlay.IsVisible = isOnline && LobbyManager.LocalSlot != 1;
        _p1SlotTabs.IsEnabled = _p1Roster.IsEnabled;
        _p2SlotTabs.IsEnabled = _p2Roster.IsEnabled;

        SyncPlayerDisplay(session.Data, isOnline, is2v2);

        if (isOnline && LobbyManager.IsHost && LobbyManager.LocalReady && LobbyManager.PeerReady && LobbyManager.HandshakeState == ModHandshakeState.Verified)
            LobbyManager.TryRequestMatchStart();

        _startBtn.Text = isOnline ? (LobbyManager.LocalReady ? "READY (WAITING...)" : "LOCK IN / READY") : "START MATCH";
        base.OnUpdate(ctx);
    }

    private void SyncPlayerDisplay(GameData data, bool isOnline, bool is2v2)
    {
        if (is2v2)
        {
            _p1SlotTabs.Buttons[0].Option.Label = $"1: {data.Player1?.PrimaryCharacter?.Name.ToUpperInvariant() ?? "POINT"}";
            _p1SlotTabs.Buttons[1].Option.Label = $"2: {data.Player1?.PartnerCharacter?.Name.ToUpperInvariant() ?? "PARTNER"}";
            _p2SlotTabs.Buttons[0].Option.Label = $"1: {data.Player2?.PrimaryCharacter?.Name.ToUpperInvariant() ?? "POINT"}";
            _p2SlotTabs.Buttons[1].Option.Label = $"2: {data.Player2?.PartnerCharacter?.Name.ToUpperInvariant() ?? "PARTNER"}";
            _p1SlotTabs.Select(_p1PickSlot, null, false);
            _p2SlotTabs.Select(_p2PickSlot, null, false);
        }

        string p1Name = FormatSlotHeader(data.Player1, 0, isOnline, is2v2);
        string p2Name = FormatSlotHeader(data.Player2, 1, isOnline, is2v2);
        _p1Header.Text = isOnline ? $"P1 - {p1Name}" : $"P1: {p1Name}";
        _p2Header.Text = isOnline ? $"P2 - {p2Name}" : $"P2: {p2Name}";

        SyncDescPanel(data.Player1, _p1Desc, _p1Roster, _p1PickSlot, ref _knownP1Key, is2v2, "PLAYER 1 FIGHTER", "P1", "left");
        SyncDescPanel(data.Player2, _p2Desc, _p2Roster, _p2PickSlot, ref _knownP2Key, is2v2, "PLAYER 2 FIGHTER", "P2", "right");

        if (isOnline)
        {
            Color col = LobbyManager.HandshakeState switch
            {
                ModHandshakeState.Verified        => Color.DARKGREEN,
                ModHandshakeState.MismatchBlocked => Color.RED,
                ModHandshakeState.SyncingMod      => Color.ORANGE,
                _                                 => Color.DARKBLUE
            };
            string hs = LobbyManager.HandshakeState.ToString().ToUpperInvariant();
            if (LobbyManager.HandshakeState == ModHandshakeState.SyncingMod && LobbyManager.ActiveSyncWorkshopId != 0UL)
            {
                int pct = (int)Math.Round(_services.SteamWrapper.SteamWorkshopManager.GetDownloadProgress(LobbyManager.ActiveSyncWorkshopId) * 100f);
                hs = $"SYNCING WORKSHOP MOD ({pct}%)";
            }
            _statusLabel.Text = $"STEAM HANDSHAKE: {hs}  |  {LobbyManager.StatusText}";
            _statusLabel.Style.TextColor = col;
            return;
        }

        bool ready = data.Player1?.PrimaryCharacter != null && data.Player2?.PrimaryCharacter != null &&
                     (!is2v2 || (data.Player1?.PartnerCharacter != null && data.Player2?.PartnerCharacter != null));
        _statusLabel.Text = ready ? (is2v2 ? "2v2 TEAMS READY!" : "FIGHTERS READY!") : "";
        _statusLabel.Style.TextColor = Color.DARKGREEN;
    }

    private string FormatSlotHeader(Player? player, int slot, bool isOnline, bool is2v2)
    {
        if (isOnline)
        {
            bool isLocal = LobbyManager.LocalSlot == slot;
            string who = isLocal ? _services.SteamWrapper.SteamManager.LocalPersonaName : LobbyManager.PeerPersonaName;
            if (is2v2)
                return isLocal
                    ? $"{who}: {player?.PrimaryCharacter?.Name ?? "?"} + {player?.PartnerCharacter?.Name ?? "?"}"
                    : $"{who}: {FormatPeerPair(LobbyManager.PeerCharId, LobbyManager.PeerPartnerCharId)}";

            return isLocal
                ? $"{who}: {player?.CurrentCharacter?.Name ?? "Selecting"}"
                : $"{who}: {(!string.IsNullOrEmpty(LobbyManager.PeerCharId) ? LobbyManager.PeerCharId.ToUpperInvariant() : "Selecting")}";
        }

        return is2v2
            ? $"{player?.PrimaryCharacter?.Name ?? "None"} + {player?.PartnerCharacter?.Name ?? "None"}"
            : player?.CurrentCharacter?.Name ?? "None";
    }

    private static void SyncDescPanel(Player? player, GuiScrollText desc, PaginatedRosterWidget roster, int pickSlot, ref string cacheKey, bool is2v2, string fallbackTitle, string pfx, string side)
    {
        Character? c = player?.PrimaryCharacter;
        Character? partner = player?.PartnerCharacter;
        string key = $"{c?.Name ?? ""}|{c?.ScriptHash ?? ""}|{partner?.Name ?? ""}|{partner?.ScriptHash ?? ""}|{pickSlot}|{is2v2}";
        if (!string.Equals(cacheKey, key, StringComparison.Ordinal))
        {
            cacheKey = key;
            if (is2v2)
            {
                Character? focused = (pickSlot == 1 ? partner : c) ?? c ?? partner;
                desc.Title = $"{pfx}: {c?.Name.ToUpperInvariant() ?? "?"} + {partner?.Name.ToUpperInvariant() ?? "?"}";
                desc.Text = focused?.Description ?? "Pick Slot 1 (Point) and Slot 2 (Partner).";
            }
            else
            {
                desc.Title = c != null ? $"{pfx}: {c.Name.ToUpperInvariant()}" : fallbackTitle;
                desc.Text = c?.Description ?? $"Select a fighter on the {side} roster.";
            }
        }
        Character? sel = is2v2 ? (pickSlot == 1 ? partner : c) : c;
        roster.SetSelectedFighter(sel?.CharacterId);
    }

    private static string FormatPeerPair(string primaryId, string partnerId) =>
        $"{(string.IsNullOrEmpty(primaryId) ? "Selecting" : primaryId.ToUpperInvariant())} + {(string.IsNullOrEmpty(partnerId) ? "Partner" : partnerId.ToUpperInvariant())}";
}
