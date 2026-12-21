using System;
using System.Collections.Generic;
using System.Numerics;
using RaylibGui;

/// <summary>
/// Builds, syncs, updates, and draws all 4-room interactive CombatWorldButton nodes for the lobby.
/// </summary>
public sealed class LobbyWorldButtons : IDisposable
{
    private readonly GuiContext _ctx;
    private readonly EngineServices _services;
    private readonly LobbyActions _actions;
    private readonly LeaderboardOverlay _leaderboard;
    private readonly Func<string?> _getSelectedFighter;
    private readonly Action<string> _showToast;
    private readonly List<CombatWorldButton> _buttons = new();

    private CombatWorldButton? _modFilterBtn;
    private CombatWorldButton? _queue1v1Btn;
    private CombatWorldButton? _queue2v2Btn;
    private CombatWorldButton? _leaderboardsBtn;
    private CombatWorldButton? _debugHitboxBtn;
    private CombatWorldButton? _dummyModeBtn;
    private CombatWorldButton? _gaRunBtn;
    private CombatWorldButton? _gaToggleBtn;
    private CombatWorldButton? _labDummyBtn;
    private CombatWorldButton? _labBlockBtn;
    private CombatWorldButton? _labAutoHealBtn;

    public LobbyWorldButtons(
        GuiContext ctx,
        EngineServices services,
        LobbyActions actions,
        LeaderboardOverlay leaderboard,
        PaginatedRosterWidget roster,
        Action<string> showToast)
    {
        _ctx = ctx;
        _services = services;
        _actions = actions;
        _leaderboard = leaderboard;
        _getSelectedFighter = () => roster.SelectedFighterId;
        _showToast = showToast;

        BuildOfflineRoom();
        BuildCenterHub();
        BuildDevAlcove(roster);
        BuildTrainingLab();
    }

    private CombatWorldButton Add(string id, string label, string sub, LobbyRoom room, Vector2 pos, Vector2 size, Vector3 accent, bool toggle, Action<GameGuiSession> onTrigger, bool allowCombat = true)
    {
        var btn = new CombatWorldButton
        {
            Id = id,
            Label = label,
            SubLabel = sub,
            Room = room,
            WorldPositionPct = pos,
            SizePct = size,
            AccentColor = accent,
            IsToggle = toggle,
            AllowCombatTrigger = allowCombat,
            OnTriggered = onTrigger
        };

        string? texPath = _services.ModManager.ResolveFile("Assets", "UI", $"world_btn_{id}.png");
        if (texPath != null) btn.LoadTexture(texPath, _services.ModManager);

        _buttons.Add(btn);
        return btn;
    }

    private void BuildOfflineRoom()
    {
        Add("settings", "SETTINGS", "OPTIONS & KEYS", LobbyRoom.LeftOffline, new(-0.75f, 0.37f), new(0.20f, 0.09f), new(0.45f, 0.78f, 1.0f), false, _ => GameState.SetState(State.Settings));
        Add("exit", "EXIT", "QUIT GAME", LobbyRoom.LeftOffline, new(-0.25f, 0.37f), new(0.18f, 0.09f), new(0.95f, 0.32f, 0.36f), false, _ => GameState.SetState(State.Exit));
        Add("local_1v1", "LOCAL 1v1", "VERSUS SELECT", LobbyRoom.LeftOffline, new(-0.79f, 0.505f), new(0.20f, 0.095f), new(1.0f, 0.62f, 0.28f), false, s => _actions.LaunchLocalPvp(s, _getSelectedFighter(), false));
        Add("local_2v2", "LOCAL 2v2", "TAG VERSUS", LobbyRoom.LeftOffline, new(-0.50f, 0.505f), new(0.20f, 0.095f), new(0.95f, 0.48f, 0.72f), false, s => _actions.LaunchLocalPvp(s, _getSelectedFighter(), true));
        Add("vs_ai", "VS AI", "QUICK START", LobbyRoom.LeftOffline, new(-0.21f, 0.505f), new(0.20f, 0.095f), new(0.25f, 0.90f, 0.48f), false, s => _actions.LaunchVsAi(s, _getSelectedFighter()));
    }

    private void BuildCenterHub()
    {
        _modFilterBtn = Add("mod_filter", "MOD FILTER", LobbyActions.GetFilterLabel(_services.ModManager.ActiveModFilter), LobbyRoom.Center, new(0.50f, 0.365f), new(0.23f, 0.090f), new(1.0f, 0.75f, 0.25f), true, _actions.CycleModFilter);
        _leaderboardsBtn = Add("leaderboards", "LEADERBOARDS", "RANKINGS", LobbyRoom.Center, new(0.50f, 0.505f), new(0.23f, 0.095f), new(1.0f, 0.80f, 0.25f), true, _ =>
        {
            _leaderboard.Toggle(_services.ModManager.ActiveModFilter);
            if (_leaderboard.IsOpen) _showToast("SEASON 1 LEADERBOARDS");
        });
        _queue1v1Btn = Add("play_1v1", "ONLINE 1v1", "QUEUE 1v1", LobbyRoom.Center, new(0.22f, 0.505f), new(0.21f, 0.095f), new(0.28f, 0.78f, 1.0f), true, _ => _actions.ToggleQueueMode(LobbyActions.QueueMode.Queue1v1));
        _queue2v2Btn = Add("play_2v2", "ONLINE 2v2", "QUEUE 2v2", LobbyRoom.Center, new(0.78f, 0.505f), new(0.21f, 0.095f), new(0.68f, 0.45f, 1.0f), true, _ => _actions.ToggleQueueMode(LobbyActions.QueueMode.Queue2v2));
    }

    private void BuildDevAlcove(PaginatedRosterWidget roster)
    {
        Vector2 sz = new(0.195f, 0.088f);
        _debugHitboxBtn = Add("dev_hitboxes", "DEBUG HITBOXES", Character.ShowDebugBoxes ? "ON" : "OFF", LobbyRoom.RightDev, new(1.15f, 0.370f), sz, new(0.0f, 1.0f, 0.95f), true, _ =>
        {
            Character.ShowDebugBoxes = !Character.ShowDebugBoxes;
            _showToast($"DEBUG HITBOXES: {(Character.ShowDebugBoxes ? "ON" : "OFF")}");
        });
        _dummyModeBtn = Add("dev_dummy_mode", "DUMMY MODE", "PASSIVE", LobbyRoom.RightDev, new(1.383f, 0.370f), sz, new(0.38f, 1.0f, 0.30f), true, _actions.ToggleDummyMode);
        Add("dev_ai_train", "AI VS AI", "TURBO TRAIN", LobbyRoom.RightDev, new(1.617f, 0.370f), sz, new(1.0f, 0.18f, 0.85f), false, _actions.LaunchAiTraining);
        _gaRunBtn = Add("dev_ga_run", "GA AUTO-BALANCE", "EVOLVE ROSTER", LobbyRoom.RightDev, new(1.85f, 0.370f), sz, new(0.20f, 1.0f, 0.62f), true, _actions.ToggleGaRun);
        Add("dev_reload_mods", "RELOAD MODS", "HOT REFRESH", LobbyRoom.RightDev, new(1.15f, 0.500f), sz, new(1.0f, 0.72f, 0.12f), false, s => _actions.ReloadMods(s, roster));
        Add("dev_reset_weights", "RESET AI WEIGHTS", "CLEAR RL MODEL", LobbyRoom.RightDev, new(1.383f, 0.500f), sz, new(1.0f, 0.25f, 0.30f), false, _ =>
        {
            MacroTacticalModel.SharedInstance.ResetWeights();
            _showToast("AI WEIGHTS RESET TO PRETRAINED");
        });
        _gaToggleBtn = Add("dev_ga_toggle", "GA PATCHES", BalanceOverrideStore.IsEnabled ? "ON" : "OFF", LobbyRoom.RightDev, new(1.617f, 0.500f), sz, new(0.35f, 0.85f, 1.0f), true, _actions.ToggleGaPatches);
        Add("dev_ga_reset", "RESET GA PATCHES", "RESTORE LUA", LobbyRoom.RightDev, new(1.85f, 0.500f), sz, new(1.0f, 0.42f, 0.25f), false, _actions.ResetGaPatches);
    }

    private void BuildTrainingLab()
    {
        Vector2 sz = new(0.175f, 0.082f);
        _labDummyBtn = Add("lab_dummy", "DUMMY", "PASSIVE", LobbyRoom.BottomTraining, new(0.11f, 1.32f), sz, new(0.38f, 1.0f, 0.30f), true, _actions.ToggleDummyMode, false);
        _labBlockBtn = Add("lab_block", "BLOCK", "OFF", LobbyRoom.BottomTraining, new(0.305f, 1.32f), sz, new(0.35f, 0.75f, 1.0f), true, _actions.CycleDummyBlock, false);
        _labAutoHealBtn = Add("lab_autoheal", "AUTO-HEAL", "ON", LobbyRoom.BottomTraining, new(0.50f, 1.32f), sz, new(0.25f, 0.92f, 0.55f), true, _actions.ToggleAutoHeal, false);
        Add("lab_reset", "RESET POSITIONS", "HP & SPAWN", LobbyRoom.BottomTraining, new(0.695f, 1.32f), sz, new(1.0f, 0.72f, 0.18f), false, _actions.ResetTrainingPositions, false);
        Add("lab_return", "RETURN TO LOBBY", "CENTER HUB", LobbyRoom.BottomTraining, new(0.89f, 1.32f), sz, new(0.45f, 0.85f, 1.0f), false, _actions.ReturnFromTrainingLab, false);
    }

    public void SyncLabels(GameData data)
    {
        if (_modFilterBtn != null)
        {
            _modFilterBtn.SubLabel = LobbyActions.GetFilterLabel(_services.ModManager.ActiveModFilter);
            _modFilterBtn.IsSelected = _services.ModManager.ActiveModFilter != ModFilterMode.VanillaOnly;
        }
        if (_queue1v1Btn != null)
        {
            _queue1v1Btn.IsSelected = _actions.ActiveQueueMode == LobbyActions.QueueMode.Queue1v1;
            _queue1v1Btn.SubLabel = _queue1v1Btn.IsSelected ? "IN QUEUE" : "QUEUE 1v1";
        }
        if (_queue2v2Btn != null)
        {
            _queue2v2Btn.IsSelected = _actions.ActiveQueueMode == LobbyActions.QueueMode.Queue2v2;
            _queue2v2Btn.SubLabel = _queue2v2Btn.IsSelected ? "IN QUEUE" : "QUEUE 2v2";
        }
        if (_leaderboardsBtn != null)
        {
            _leaderboardsBtn.IsSelected = _leaderboard.IsOpen;
            _leaderboardsBtn.SubLabel = _leaderboard.IsOpen ? "VIEWING" : "RANKINGS";
        }
        if (_debugHitboxBtn != null)
        {
            _debugHitboxBtn.IsSelected = Character.ShowDebugBoxes;
            _debugHitboxBtn.SubLabel = Character.ShowDebugBoxes ? "ON" : "OFF";
        }
        if (data.Player2 != null)
        {
            bool fighting = !data.Player2.IsPassiveDummy;
            if (_dummyModeBtn != null) { _dummyModeBtn.IsSelected = fighting; _dummyModeBtn.SubLabel = fighting ? "AI (HARD)" : "PASSIVE"; }
            if (_labDummyBtn != null) { _labDummyBtn.IsSelected = fighting; _labDummyBtn.SubLabel = fighting ? "AI (HARD)" : "PASSIVE"; }
            if (_labBlockBtn != null) { _labBlockBtn.IsSelected = data.Player2.DummyBlock != DummyBlockMode.Off; _labBlockBtn.SubLabel = LobbyActions.GetDummyBlockLabel(data.Player2.DummyBlock); }
            if (_labAutoHealBtn != null) { _labAutoHealBtn.IsSelected = data.Player2.AutoHealEnabled; _labAutoHealBtn.SubLabel = data.Player2.AutoHealEnabled ? "ON" : "OFF"; }
        }
        if (_gaRunBtn != null)
        {
            bool running = _services.GeneticBalanceTrainer.IsRunning;
            _gaRunBtn.IsSelected = running;
            _gaRunBtn.SubLabel = running ? $"GEN {_services.GeneticBalanceTrainer.CurrentGeneration}/{_services.GeneticBalanceTrainer.TotalGenerations}" : "EVOLVE ROSTER";
        }
        if (_gaToggleBtn != null)
        {
            _gaToggleBtn.IsSelected = BalanceOverrideStore.IsEnabled;
            _gaToggleBtn.SubLabel = BalanceOverrideStore.IsEnabled ? "ON" : "OFF";
        }
    }

    public void UpdateAll(GameGuiSession session, bool blockMouseInput)
    {
        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].Update(_ctx, session, blockMouseInput);
    }

    public void DrawAll()
    {
        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].DrawPanel(_services.ShaderManager, keepShaderBound: true);
        _services.ShaderManager.EndShader();

        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].DrawOverlay(_ctx);
    }

    public void Dispose()
    {
        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].Dispose();
        _buttons.Clear();
    }
}
