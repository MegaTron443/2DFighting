using System;

public class MatchManager
{
    public const int RoundsToWin = 2;
    public const float DefaultRoundDuration = 99f;
    private const float RoundTransitionDuration = 2.0f;
    private const float TrainingTransitionDuration = 0.05f;

    private readonly EngineServices? _services;

    public MatchManager(EngineServices? services = null)
    {
        _services = services;
    }

    public bool IsTrainingMode { get; set; } = false;
    public string CurrentMatchMode { get; set; } = "1v1_Local";
    public MatchTelemetryTracker Telemetry { get; } = new();
    public DeterministicRng Rng = new(DeterministicRng.DefaultSeed);
    public uint MatchSeed { get; private set; } = DeterministicRng.DefaultSeed;
    public int CurrentRound { get; private set; } = 1;
    public float RoundTimer { get; set; } = DefaultRoundDuration;
    public float RoundTransitionTimer { get; private set; } = 0f;
    public string RoundAnnouncement { get; private set; } = "";
    public string MatchWinnerText { get; private set; } = "";
    public bool IsMatchOver { get; private set; } = false;
    public float HitstopTimer { get; set; } = 0f;

    public void AddHitstop(float seconds) => HitstopTimer = MathF.Max(HitstopTimer, seconds);

    public void SetMatchEndedByDisconnect(string reason)
    {
        IsMatchOver = true;
        RoundTransitionTimer = 0f;
        MatchWinnerText = string.IsNullOrWhiteSpace(reason) ? "OPPONENT DISCONNECTED" : reason;
    }

    public void RestoreStateSnapshot(
        int currentRound,
        float roundTimer,
        float roundTransitionTimer,
        float hitstopTimer,
        string roundAnnouncement,
        string matchWinnerText,
        bool isMatchOver,
        ulong rngState)
    {
        CurrentRound = currentRound;
        RoundTimer = roundTimer;
        RoundTransitionTimer = roundTransitionTimer;
        HitstopTimer = hitstopTimer;
        RoundAnnouncement = roundAnnouncement;
        MatchWinnerText = matchWinnerText;
        IsMatchOver = isMatchOver;
        Rng.RestoreState(rngState);
    }

    public bool TickRoundTransition(GameData data, ProjectileManager projectiles, float dt)
    {
        if (IsMatchOver)
        {
            data.Player1?.SavePreviousState();
            data.Player2?.SavePreviousState();
            return true;
        }

        if (RoundTransitionTimer <= 0f) return false;

        Player p1 = data.Player1!;
        Player p2 = data.Player2!;

        p1.SavePreviousState();
        p2.SavePreviousState();
        RoundTransitionTimer -= dt;

        if (RoundTransitionTimer <= 0f)
        {
            if (p1.RoundsWon >= RoundsToWin || p2.RoundsWon >= RoundsToWin)
            {
                if (IsTrainingMode)
                {
                    if (!Telemetry.HasRecordedCurrentMatch && !PhysicsEngine.IsHeadlessThread)
                    {
                        _services?.LeaderboardDatabase.RecordMatch(Telemetry.FinalizeMatch(p1, p2));
                    }
                    string[] roster = data.Services?.AvailableFighters ?? _services?.AvailableFighters ?? EngineServices.DefaultFighters;
                    p1.ChangeCharacter(data.LuaEngine.CreateCharacter(roster[Rng.NextInt(roster.Length)], slot: 0, skipGpuAssets: true));
                    p2.ChangeCharacter(data.LuaEngine.CreateCharacter(roster[Rng.NextInt(roster.Length)], slot: 1, skipGpuAssets: true));
                    ResetMatch(p1, p2, projectiles);
                }
                else
                {
                    Player winner = p1.RoundsWon > p2.RoundsWon ? p1 : p2;
                    string winRoster = winner.IsTagTeam
                        ? $"{winner.PrimaryCharacter!.Name} & {winner.PartnerCharacter!.Name}"
                        : winner.CurrentCharacter!.Name;
                    MatchWinnerText = $"{winner.Name} ({winRoster}) WINS!";
                    IsMatchOver = true;

                    bool isOnlineSession = data.Services?.OnlineSession.IsActive ?? _services?.OnlineSession.IsActive ?? false;
                    if (!isOnlineSession)
                    {
                        if (!Telemetry.HasRecordedCurrentMatch && !PhysicsEngine.SuppressPresentation)
                        {
                            _services?.LeaderboardDatabase.RecordMatch(Telemetry.FinalizeMatch(p1, p2));
                        }
                        if (!PhysicsEngine.SuppressPresentation && !PhysicsEngine.IsHeadlessThread)
                        {
                            GameState.SetState(State.GameOver);
                        }
                    }
                }
            }
            else
            {
                CurrentRound++;
                StartNextRound(p1, p2, projectiles);
            }
        }

        return true;
    }

    public bool TickHitstop(Player p1, Player p2, float dt)
    {
        if (HitstopTimer <= 0f) return false;

        p1.SavePreviousState();
        p2.SavePreviousState();
        HitstopTimer -= dt;
        return true;
    }

    public void TickRoundTimer(float dt) => RoundTimer = MathF.Max(0f, RoundTimer - dt);

    public void CheckRoundEndCondition(GameData data, Player p1, Player p2)
    {
        p1.TryHandleForcedTagOnKO(data);
        p2.TryHandleForcedTagOnKO(data);

        bool p1Dead = !p1.IsTeamAlive;
        bool p2Dead = !p2.IsTeamAlive;
        bool timeOut = RoundTimer <= 0f;

        if (!PhysicsEngine.IsPresentationSuppressed)
        {
            if (p1Dead) data.SoundHandler?.PlaySound(p1, SoundType.Death);
            else if (p2Dead) data.SoundHandler?.PlaySound(p2, SoundType.Death);
        }

        if (!p1Dead && !p2Dead && !timeOut)
            return;

        bool isDoubleKO = p1Dead && p2Dead;
        if (isDoubleKO)
        {
            if (p1.RoundsWon < RoundsToWin - 1) p1.RoundsWon++;
            if (p2.RoundsWon < RoundsToWin - 1) p2.RoundsWon++;
            RoundAnnouncement = "DOUBLE K.O.!";
        }
        else if (p1Dead)
        {
            p2.RoundsWon++;
            RoundAnnouncement = $"K.O.! {p2.Name} takes Round {CurrentRound}!";
        }
        else if (p2Dead)
        {
            p1.RoundsWon++;
            RoundAnnouncement = $"K.O.! {p1.Name} takes Round {CurrentRound}!";
        }
        else if (timeOut)
        {
            if (p1.TotalTeamHealth > p2.TotalTeamHealth)
            {
                p1.RoundsWon++;
                RoundAnnouncement = $"TIME OVER! {p1.Name} takes Round {CurrentRound}!";
            }
            else if (p2.TotalTeamHealth > p1.TotalTeamHealth)
            {
                p2.RoundsWon++;
                RoundAnnouncement = $"TIME OVER! {p2.Name} takes Round {CurrentRound}!";
            }
            else
            {
                RoundAnnouncement = "TIME OVER! DRAW ROUND!";
            }
        }

        bool p1WonRound = !isDoubleKO && (p2Dead || (timeOut && p1.TotalTeamHealth > p2.TotalTeamHealth));
        bool p2WonRound = !isDoubleKO && (p1Dead || (timeOut && p2.TotalTeamHealth > p1.TotalTeamHealth));

        p1.NotifyRoundEnd(p1WonRound);
        p2.NotifyRoundEnd(p2WonRound);

        RoundTransitionTimer = IsTrainingMode ? TrainingTransitionDuration : RoundTransitionDuration;
    }

    public void ResetMatch(Player p1, Player p2, ProjectileManager projectiles, IPlayerIdentityProvider? identity = null, uint? matchSeed = null)
    {
        uint seed = matchSeed ?? unchecked((uint)DateTime.UtcNow.Ticks);
        if (seed == 0u) seed = DeterministicRng.DefaultSeed;
        MatchSeed = seed;
        Rng.Seed(seed);

        CurrentRound = 1;
        p1.RoundsWon = 0;
        p2.RoundsWon = 0;
        MatchWinnerText = "";
        IsMatchOver = false;
        Telemetry.BeginMatch(p1, p2, CurrentMatchMode, _services?.ModManager.ActiveModFilter ?? ModFilterMode.VanillaAndMods, identity ?? _services?.Identity);
        StartNextRound(p1, p2, projectiles);
    }

    public void StartNextRound(Player p1, Player p2, ProjectileManager projectiles)
    {
        projectiles.Clear();
        HitstopTimer = 0f;
        RoundTimer = DefaultRoundDuration;
        RoundTransitionTimer = 0f;
        RoundAnnouncement = "";
        p1.ResetState(faceRight: true);
        p2.ResetState(faceRight: false);
        if (!PhysicsEngine.IsPresentationSuppressed && !IsTrainingMode && _services != null)
        {
            _services.PostFXManager.ResetAll();
            _services.VFXManager.Clear();
            _services.CameraManager.SnapTo(p1.Position, p2.Position, _services.SceneManager.CurrentScene?.Bounds);
        }
    }
}
