using Raylib_cs;

if (args.Length > 0)
{
    if (string.Equals(args[0], "--run-online-tests", StringComparison.OrdinalIgnoreCase))
    {
        return OnlineMatchTests.RunAll();
    }
    if (string.Equals(args[0], "--run-ga-tests", StringComparison.OrdinalIgnoreCase))
    {
        return GeneticBalanceTests.RunAll();
    }
    if (string.Equals(args[0], "--run-sound-tests", StringComparison.OrdinalIgnoreCase))
    {
        return SoundBankTests.RunAll();
    }
    if (string.Equals(args[0], "--run-all-tests", StringComparison.OrdinalIgnoreCase))
    {
        int onlineExit = OnlineMatchTests.RunAll();
        int gaExit = GeneticBalanceTests.RunAll();
        int soundExit = SoundBankTests.RunAll();
        return (onlineExit == 0 && gaExit == 0 && soundExit == 0) ? 0 : 1;
    }
    // Runtime SFX are loaded from pre-baked WAV files under Assets/Sounds/SFX/.
    // (Originally synthesized and exported once using the archived Engines/Audio/ProceduralSoundBank.cs.)
}

const int TrainingModeSubSteps = 10;

AppConfig config = AppConfig.Load("config.json");
int sw = config.Display.ScreenWidth;
int sh = config.Display.ScreenHeight;

Raylib.SetConfigFlags(ConfigFlags.FLAG_MSAA_4X_HINT);
Raylib.InitWindow(sw, sh, config.Display.Title);
Raylib.SetExitKey(KeyboardKey.KEY_NULL);
Raylib.SetTargetFPS(config.Display.TargetFps);
Raylib.InitAudioDevice();

EngineServices services = new EngineServices(config);
services.InitializeAll();

GameState.SetState(State.MainMenu);

while (GameState.CurrentState != State.Exit && !Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();
    UIInput.BeginFrame();
    services.SteamWrapper.RunCallbacks();
    services.OnlineSession.PollNonMatchTraffic(services);
    services.SyncSessionForCurrentState();

    GameData data = services.CreateGameData();
    Player? p1 = services.Player1;
    Player? p2 = services.Player2;

    services.GUIEngine.Update(ref p1, ref p2, data);
    services.Player1 = p1;
    services.Player2 = p2;

    services.EnsureMatchSoundHandler();
    data = services.CreateGameData();

    HandlePauseInput();

    bool isLiveArena = GameState.IsLiveArena && p1 != null && p2 != null;
    bool isOnlinePlaying = services.OnlineSession.IsActive && GameState.CurrentState == State.Playing;
    bool isTraining = !isOnlinePlaying && GameState.CurrentState == State.Playing && services.Match.IsTrainingMode;

    if (isLiveArena)
    {
        services.Timer.Update(dt);

        if (isOnlinePlaying)
        {
            services.OnlineSession.SampleHardwareEdgesForRenderFrame(services);
            while (services.Timer.CheckFixedTick())
            {
                if (!GameState.IsLiveArena || !services.OnlineSession.IsActive) break;
                services.OnlineSession.StepFixedTick(data);
            }
        }
        else
        {
            p1!.PollInput();
            p2!.PollInput();

            int subSteps = isTraining ? TrainingModeSubSteps : 1;
            while (services.Timer.CheckFixedTick())
            {
                for (int step = 0; step < subSteps; step++)
                {
                    if (!GameState.IsLiveArena) break;

                    if (services.Match.HitstopTimer <= 0f)
                    {
                        p1.ConsumeInput();
                        p2.ConsumeInput();
                    }
                    services.Physics.Update(data);
                }
            }
        }
    }

    float alpha = services.Timer.Alpha;

    if (isLiveArena && !isTraining)
    {
        if (GameState.CurrentState == State.MainMenu)
        {
            services.CameraManager.UpdateLobby(dt, p1!.Position, services.SceneManager.CurrentScene);
        }
        else
        {
            services.CameraManager.Update(dt, p1!.Position, p2!.Position, services.SceneManager.CurrentScene?.Bounds);
        }
    }

    if (!isTraining)
    {
        services.ShaderManager.BeginFrame();
    }

    bool usePostFx = isLiveArena && !isTraining && services.PostFXManager.HasActiveEffects;
    if (usePostFx)
    {
        services.PostFXManager.BeginSceneCapture();
        DrawArenaScene(p1!, p2!, services.Projectiles, data, alpha);
        services.PostFXManager.EndSceneCapture();
    }

    Raylib.BeginDrawing();
    Raylib.ClearBackground(isTraining ? new Color(14, 16, 22, 255) : Color.RAYWHITE);

    if (isLiveArena && !isTraining)
    {
        if (usePostFx)
        {
            services.PostFXManager.PresentScene();
        }
        else
        {
            DrawArenaScene(p1!, p2!, services.Projectiles, data, alpha);
        }
    }

    services.GUIEngine.Draw(data);
    if (!isTraining)
    {
        services.ShaderManager.EndShader();
    }
    Raylib.EndDrawing();
}

void DrawArenaScene(Player p1, Player p2, ProjectileManager projectiles, GameData data, float alpha)
{
    services.CameraManager.BeginMode();

    services.SceneManager.DrawBackground(services.CameraManager.Target);

    Rectangle b = services.SceneManager.CurrentScene?.Bounds ?? new Rectangle(0, 0, PhysicsEngine.LogicalWidth, PhysicsEngine.LogicalHeight);
    Raylib.DrawLine((int)b.x, (int)PhysicsEngine.GroundY, (int)(b.x + b.width), (int)PhysicsEngine.GroundY, new Color(120, 130, 175, 90));

    services.GUIEngine.DrawWorld(data);
    services.SceneManager.DrawPlatforms();

    p1.Draw(alpha, services.ShaderManager);
    p2.Draw(alpha, services.ShaderManager);
    projectiles.Draw(alpha, services.ShaderManager);
    services.VFXManager.Draw();

    services.SceneManager.DrawForeground(services.CameraManager.Target);

    services.ShaderManager.EndShader();
    services.CameraManager.EndMode();
}

void HandlePauseInput()
{
    if (Raylib.IsKeyPressed(KeyboardKey.KEY_CAPS_LOCK))
    {
        Character.ShowDebugBoxes = !Character.ShowDebugBoxes;
    }

    if (Raylib.IsKeyPressed(config.Controls.Pause) && !services.OnlineSession.IsActive)
    {
        if (GameState.CurrentState == State.Playing)
            GameState.SetState(State.Paused);
        else if (GameState.CurrentState == State.Paused)
            GameState.SetState(State.Playing);
    }
}

services.DisposeAll();
Raylib.CloseAudioDevice();
Raylib.CloseWindow();
return 0;
