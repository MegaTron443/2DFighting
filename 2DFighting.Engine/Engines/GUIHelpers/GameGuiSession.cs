using System;

/// <summary>
/// Per-frame game payload stored inside GuiContext so RaylibGui stays completely decoupled from game types.
/// </summary>
public sealed class GameGuiSession
{
    public GameData Data { get; private set; }
    public EngineServices Services { get; }
    public Action<Player?> SetP1 { get; private set; }
    public Action<Player?> SetP2 { get; private set; }

    public GameGuiSession(EngineServices services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
        SetP1 = _ => { };
        SetP2 = _ => { };
    }

    public void Update(GameData data, Action<Player?> setP1, Action<Player?> setP2)
    {
        Data = data;
        SetP1 = setP1;
        SetP2 = setP2;
    }
}
