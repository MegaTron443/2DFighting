# 2DFighting [WIP]

A feature-rich **C#** and **Lua** 2D arena fighting game featuring custom GLSL shaders, Steam multiplayer & Workshop support, an adaptive tactical AI system, and genetic algorithm character balancing.

---

## Showcase & Visuals

### Gameplay & Combat Showcase
<div align="center">
  <img src="docs/media/gameplay-showcase.gif" alt="2DFighting Gameplay Showcase" width="800" />
</div>

### Character Select & Roster
<div align="center">
<img src="docs/media/character-select.gif" alt="Character Select Screen" width="800" />
</div>

## Playable Roster

Characters are driven by modular skeletal/part-based sprites (`Assets/Characters/`) and fully scripted movesets in Lua (`Scripts/characters/`):

| Character | Script | Signature Visuals / Shaders |
| :--- | :--- | :--- |
| **Gravity** | `gravity.lua` | Dual-sword wielder with custom `gravity_ink.fs` shader effects |
| **Lancer** | `lancer.lua` | Agile spearman featuring cape physics and `lancer_wind.fs` wind VFX |
| **Priest** | `priest.lua` | Staff-wielding caster powered by `priest_water.fs` & `rainbow_water.fs` shaders |

---

## Key Features

### Combat, Physics & Rendering
* **Deterministic Simulation:** Built on deterministic RNG (`DeterministicRng.cs`), dedicated hit/hurtbox combat resolution (`CombatResolver.cs`), and custom physics (`PhysicsEngine.cs`).
* **Custom Shader & VFX Pipeline:** Includes fragment shaders (`.fs`) for elemental projectiles, abyss tentacles, wind tornadoes/vortices, cosmic blasts, and screen-space post-processing (`PostFXManager.cs`, `ShaderManager.cs`, `VFXManager.cs`).
* **Dynamic Camera & Audio:** Smooth camera tracking with impact screen shake (`CameraManager.cs`, `CameraShake.cs`), multi-bus audio mixing (`AudioBusMixer.cs`), and procedural sound generation (`ProceduralSoundBank.cs`).

### Adaptive AI & Automated Balancing
* **Tactical AI Opponent:** Multi-layered AI (`PlayerAI.cs`) featuring state evaluation (`AIStateEvaluator.cs`), macro tactical modeling (`MacroTacticalModel.cs`), live player adaptation (`AIAdaptation.cs`), and dynamic Lua move parsing (`LuaMoveTranslator.cs`).
* **Genetic Balance Trainer:** Built-in evolutionary training framework (`GeneticBalanceTrainer.cs`, `CharacterBalanceModels.cs`) to simulate matchups and tune character balance parameters.

### Online Multiplayer & Steam Integration
* **Netcode & Lobbies:** Snapshot-based online matches (`OnlineMatchSession.cs`, `SimulationSnapshot.cs`) over Steam networking (`SteamNetTransport.cs`, `SteamLobbyManager.cs`).
* **Community & Progression:** Integrated Steam Rich Presence (`SteamRichPresence.cs`), Steam Workshop mod support (`SteamWorkshopManager.cs`, `ModManager.cs`), and local/Steam leaderboards (`LeaderboardDatabase.cs`, `SteamLeaderboardSync.cs`).

### Lua Modding API
* Create custom fighters, projectiles, and skills without recompiling C# code. See [`LUA_API.md`](LUA_API.md) for full documentation on bindings, hooks, and character scripting.

---

## Architecture Overview

```text
2DFighting/
├── 2DFighting.slnx                 # Solution file
├── LUA_API.md                      # Complete Lua scripting & modding reference
└── 2DFighting/
    ├── Program.cs                  # Entry point
    ├── 2DFighting.csproj           # Project configuration
    ├── config.json                 # Runtime configuration
    ├── steam_appid.txt             # Steamworks App ID
    ├── Assets/
    │   ├── Characters/             # Layered character sprite parts (gravity, lancer, priest)
    │   ├── Shaders/                # Custom GLSL fragment shaders (.fs)
    │   └── Sounds/                 # Audio assets
    ├── Characters/                 # Character loading, animation, rendering, afterimages & skills
    ├── Engines/
    │   ├── Audio/                  # Audio bus mixer & procedural sound bank
    │   ├── Balance/                # Genetic algorithm balance trainer
    │   ├── Camera/                 # Camera controller & screen shake
    │   ├── GUIHelpers/             # Menus, paginated roster, combat HUD & leaderboards
    │   ├── Networking/             # Steamworks lobbies, P2P transport, snapshots & Workshop
    │   ├── Scene/                  # Multi-layer scenes & platforms
    │   ├── Shaders/                # Built-in shader definitions
    │   ├── Simulation/             # Deterministic RNG, match manager, combat & projectiles
    │   └── Stats/                  # Leaderboard models & database
    ├── PlayerRelated/
    │   └── AIRelated/              # Tactical AI, adaptation & Lua move translator
    └── Scripts/
        ├── Projectile.cs           # Scriptable projectile behavior
        └── characters/             # Lua character definitions (playable fighters + WIP prototypes)
```
## Getting Started
### Prerequisites
- .NET SDK (matching the target framework in 2DFighting.csproj)
- Steam client running in the background (required for Steamworks lobby, networking, and Workshop initialization via steam_appid.txt)
- Raylib, MoonSharp libs.
### Build & Run
**Clone the repository:**
```
git clone https://github.com/megatron443/2dfighting.git
cd 2dfighting
```
**Run the game:**
```
dotnet run --project 2DFighting/2DFighting.csproj
```
