# 2DFighting

A deterministic 60Hz 2D arena fighting game built with **C# (.NET 10)**, **Raylib-cs**, **MoonSharp (Lua 2.0.0)**, and **Steamworks.NET**, featuring **1v1 & 2v2 Tag-Team combat**, **rollback netcode**, **Steam Workshop mod sync**, **66 custom GLSL shaders**, **adaptive tactical AI**, and **genetic algorithm auto-balancing**.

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

---

## Playable Roster

All 8 base fighters combine modular part-based sprite rigs (`2DFighting/Assets/Characters/<id>/`), custom GLSL fragment shaders, per-character sound banks, and full movesets scripted in Lua (`2DFighting/Scripts/characters/`):

| Fighter | Lua Script | Archetype & Mechanics | Signature Shaders |
| :--- | :--- | :--- | :--- |
| **Brawler** | `brawler.lua` | Rushdown boxer with overdrive aura, parries, guard crush, and meteor dive impacts | `brawler_overdrive`, `brawler_punch_burst`, `brawler_parry_shield`, `brawler_meteor_impact` |
| **Chronos** | `chronos.lua` | Temporal rapier duelist with a 4-state Overclock/Tired system, time-stop riposte, delayed echo strikes, and Rift Rewind recall | `chronos_armor`, `chronos_stasis_wave`, `chronos_delayed_converge`, `chronos_rift` |
| **GravitySamurai** | `gravity.lua` | Dual-stance swordsman with gravity wells, counters, crescent waves, and execution collapses | `gravity_ink`, `gravity_singularity_orb`, `gravity_collapse_burst`, `gravity_meteor_anchor` |
| **Lancer** | `lancer.lua` | Aerial spearman with wind vortices, deflect barriers, tornadoes, and dragoon dives | `lancer_wind`, `wind_vortex`, `wind_tornado`, `lancer_deflect_barrier` |
| **Phantom** | `phantom.lua` | High-mobility blood/shadow assassin with chakrams, blink rifts, kunai fans, and eclipse bursts | `phantom_blood`, `cosmic_slash`, `phantom_blink_rift`, `blood_eclipse_orb` |
| **ChromaticPriest** | `priest.lua` | Color-shifting water/spectral caster with healing pulses, sunburn fireballs, abyssal tentacles, violet warp, and Lux Aeterna beam | `priest_water`, `rainbow_water`, `abyss_tentacle`, `priest_sunburn_nova` |
| **Titan** | `titan.lua` | Heavy grappler/bruiser with vacuum clap, boulder toss, aegis barrier, juggernaut tackle, and cataclysm slams | `cobalt_titan`, `titan_aegis_barrier`, `titan_cataclysm_crater`, `ground_shockwave` |
| **Vesper** | `vesper.lua` | Cyber-archer zoner with ricochet arrows, deployable pylon stakes, tether snares, recoil vault, and Grand Orrery beam | `vesper_cyber`, `vesper_pylon`, `vesper_ricochet`, `vesper_orrery_beam` |

---

## Game Modes

* **Local:** `Local 1v1`, `Local 2v2` (Tag Versus), and `VS AI`
* **Online (Steam):** `Online 1v1` and `Online 2v2` with queue filters (`Vanilla`, `Vanilla + Mods`, `Mods Only`), automatic Steam Workshop mod download/hash verification, and Season 1 Leaderboards
* **Training & Dev Lab:** `AI vs AI` (10x turbo simulation), `GA Auto-Balance` (multi-generation headless roster evolution), and live Lua mod reload

---

## Key Features & Engineering

### Combat, Tag-Team & Deterministic Simulation
* Reusable **`2DFighting.Engine`** class library housing the core simulation, rendering, audio, networking, AI, and balancing systems, cleanly separated from the thin `2DFighting` game host executable.
* Fixed **60Hz** simulation loop (`GameHost`, `Timer`, `PhysicsEngine`, `CombatResolver`, `MatchManager`, `ProjectileManager`) wired through dependency-injected **`EngineServices`** so online rollback, UI, and headless AI/GA workers run in isolated simulation contexts.
* **2v2 Tag-Team combat** supporting active fighter swapping (`TagSwitch`), recoverable bench health, forced incoming tag-in on KO, and off-screen `Assist` calls with independent cooldown tracking and HUD team badges (`CombatHud`).
* Cross-platform **PCG32** `DeterministicRng` shared across physics, combat, projectiles, and MoonSharp's `math.random`.

### Custom Shaders & Modular VFX
* **66 custom GLSL `.fs` shaders** (`ShaderManager`, `PostFXManager`) driving character rim/material overlays, elemental projectiles, time-stop waves, abyssal tentacles, wind tornadoes, and screen-space post-processing.
* Layered skeletal/part sprite rendering with velocity afterimages (`CharacterRenderer`, `AfterimageSystem`), smooth tracking camera with impact shake (`CameraManager`, `CameraShake`), and a Strategy + Preset Registry VFX system (`VFXManager`, `Engines/VFX/VFXTypes.cs`, `VFXRenderers.cs`).

### Baked Audio Pipeline
* **`BakedSoundBank`** loads **119 base SFX keys** (**357 mono 16-bit 44.1kHz WAVs**, 3 variants per key) from `2DFighting/Assets/Sounds/SFX/`. *(The original `ProceduralSoundBank.cs` synthesizer was archived after baking the WAVs.)*
* Routed through `SoundHandler`, `AudioBusMixer`, `NativeAudio`, and `Character_Sounds` with pitch/volume jitter, hit-driven world ducking, and fallback sound handling.

### Rollback Netcode & Steamworks Integration
* **Rollback & Snapshots:** `OnlineMatchSession` and `SimulationSnapshot` capture, hash, and restore full match state (both team slots, recoverable HP, assist entities, active projectiles, key edges, telemetry, and PCG32 `RngState`), driven by compact `NetInput` bitmasks (`TagSwitch` and `Assist` included).
* **Steam Multiplayer & Workshop:** `SteamManager`, `SteamNetTransport`, `SteamLobbyManager` (dual-character handshake for 2v2 queues), `SteamWorkshopManager` (`ISteamUGC` auto-subscribe/download/progress tracking), `SteamRichPresence`, and `SteamLeaderboardSync`.

### Hardened Lua Modding
* **Sandboxed MoonSharp 2.0.0 runtime** (`LuaEngine`, `CharacterLoader`, `ModManager`): strict `CoreModules` whitelist (`OS`/`IO`/`Debug`/`Dynamic` excluded), `InvalidScriptLoader`, per-call instruction cap against infinite loops, and path traversal checks.
* Shared Lua prelude forwarding `Clamp`, `Lerp`, `SmoothStep`, `LerpPart`, `FacingDir`, and `PlaySkillSfx`, paired with standardized `(player, target, ...)` callback signatures.
* Full scripting documentation in [`LUA_API.md`](LUA_API.md) and quick-reference rules/pitfalls in [`ForAgents.md`](ForAgents.md).

### Adaptive AI & Genetic Auto-Balance
* **Tactical AI (`PlayerRelated/AIRelated/`):** Multi-layered combat bot (`PlayerAI`, `AIStateEvaluator`, `MacroTacticalModel`, `AIAdaptation`, `AIInputExecutor`, `AITacticalExecutor`, `LuaMoveTranslator`) that parses Lua movesets dynamically and adapts to opponent habits.
* **Genetic Balance Trainer (`Engines/Balance/`):** `GeneticBalanceTrainer` and `CharacterBalanceModels` run headless multi-generation simulations to tune fighter balance parameters without GPU/audio overhead.

---

## Default Controls (`2DFighting/config.json`)

| Action | Player 1 | Player 2 |
| :--- | :--- | :--- |
| Move Left / Right | `A` / `D` | `Left` / `Right` |
| Jump / Crouch | `W` / `S` | `Up` / `Down` |
| Skill Top (`KeyTop`) | `T` | `I` |
| Skill Left (`KeyLeft`) | `F` | `J` |
| Skill Bottom (`KeyBottom`) | `G` | `K` |
| Skill Right (`KeyRight`) | `H` | `L` |
| Tag Switch (`TagSwitch`) | `R` | `U` |
| Quick Assist (`Assist`) | `Y` | `O` |

* **Pause Menu:** `=` (`KEY_EQUAL`) — local modes only
* **Hitbox / Hurtbox Debug Overlay:** `CapsLock`

---

## Architecture Overview

```text
2DFighting/
├── 2DFighting.slnx                         # Solution file (Engine library + Exe host)
├── LUA_API.md                              # Complete Lua modding & API reference
├── ForAgents.md                            # Quick-reference Lua rules & rollback gotchas
├── docs/media/                             # Showcase GIFs for README
├── 2DFighting.Engine/                      # Reusable C# game engine class library (.NET 10)
│   ├── 2DFighting.Engine.csproj            # Engine library config & NuGet dependencies
│   ├── GameHost.cs                         # Window bootstrap, fixed-tick loop & arena rendering
│   ├── Characters/                         # Loader, animations, renderer, afterimages & sound banks
│   ├── Engines/
│   │   ├── Audio/                          # AudioBusMixer, BakedSoundBank, NativeAudio
│   │   ├── Balance/                        # GeneticBalanceTrainer & balance genome models
│   │   ├── Camera/                         # CameraManager & impact screen shake
│   │   ├── GUIHelpers/Screens/             # MainMenu, CharacterSelect, PlayingHud, Settings, GameOver
│   │   ├── Networking/                     # Rollback snapshots, Steamworks lobbies, transport & Workshop
│   │   ├── Scene/                          # Multi-layer arena scenes & platforms
│   │   ├── Shaders/                        # Built-in shader definitions & uniform helpers
│   │   ├── Simulation/                     # DeterministicRng (PCG32), MatchManager, CombatResolver, Projectiles
│   │   ├── Stats/                          # Match telemetry, SQLite/local & Steam leaderboards
│   │   └── VFX/                            # Modular VFX types & strategy renderers
│   ├── PlayerRelated/AIRelated/            # Tactical AI, adaptation & Lua move translator
│   └── Scripts/Projectile.cs               # Scriptable projectile factory & trajectories
├── 2DFighting.Tokens/                      # Bidirectional Character IR library (Lua <-> Tokens <-> AXML)
│   ├── 2DFighting.Tokens.csproj
│   ├── Models/                             # BlockType enum, typed ActionBlocks (with Id) & CharacterIr graph
│   ├── Validation/                         # BlockConnectionRules (tree guards) & BlockIdAssigner
│   ├── Lexing/                             # Positioned Lua 5.2 lexer & START/END marker capture
│   ├── Parsing/                            # Recursive Lua-to-IR parser
│   ├── Emission/                           # Deterministic IR-to-Lua emitter with VisualBlock markers
│   ├── AvaloniaXml/                        # Deterministic AXML serializer & deserializer with block markers
│   └── CharacterIrTranslator.cs            # High-level translation & canonical hash facade
├── 2DFighting.Avalonia/                    # Avalonia 11 Character Studio (Skill Preview, Gizmos & Block Editor)
│   ├── 2DFighting.Avalonia.csproj
│   ├── Services/                           # ModWorkspaceService (Mods/<ModName> auto-save/.zip) & SkillPreviewEvaluator
│   ├── ViewModels/                         # CharacterEditorViewModel & Scratch-style VisualBlockNodeViewModel
│   ├── Controls/                           # SkillPreviewCanvas (interactive drag gizmos) & VisualBlockView
│   └── Views/                              # MainWindow.axaml
├── 2DFighting.Tests/                       # Headless test library (Online, GA, Sound, Tokens, Avalonia)
│   ├── 2DFighting.Tests.csproj
│   ├── AvaloniaUiTests.cs
│   ├── GeneticBalanceTests.cs
│   ├── OnlineMatchTests.cs
│   ├── SoundBankTests.cs
│   └── TokenIrTests.cs
└── 2DFighting/                             # Thin game host & content assets
    ├── Program.cs                          # Headless test CLI flags & GameHost launcher
    ├── 2DFighting.csproj                   # Executable config referencing Engine, Tokens & Tests
    ├── config.json                         # Display, controls, audio & AI difficulty config
    ├── steam_appid.txt                     # Steamworks App ID
    ├── Assets/
    │   ├── Characters/                     # Sprite parts for all 8 base fighters
    │   ├── Shaders/                        # 66 GLSL fragment shaders (.fs)
    │   └── Sounds/SFX/                     # 357 baked 44.1kHz mono WAVs (119 base keys)
    └── Scripts/characters/                 # 8 Lua fighter definitions
```

---

## Getting Started

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* Steam client running in the background (required for Steamworks lobbies, P2P networking, and Workshop integration via `2DFighting/steam_appid.txt`)
* NuGet dependencies (`Raylib-cs 4.2.0`, `MoonSharp 2.0.0`, `Steamworks.NET.AnyCPU 2026.165.3`) are restored automatically on build.

### Build & Run
```bash
git clone https://github.com/megatron443/2dfighting.git
cd 2dfighting
dotnet run --project 2DFighting/2DFighting.csproj
```

---

## Automated Tests

The binary includes built-in headless CLI test runners in `2DFighting.Tests` covering rollback netcode, Lua determinism, genetic balancing, the baked audio pipeline, bidirectional Token IR translation, and the Avalonia Character Studio (35 tests total):

```bash
# Run all test suites (Online + GA + Sound + Tokens + Avalonia)
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-all-tests

# Or run individual suites:
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-online-tests    # 7 rollback, disconnect & Lua determinism tests
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-ga-tests        # 7 genetic balance & headless eval tests
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-sound-tests     # 10 baked WAV, ABI & SoundHandler tests
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-token-tests     # 6 Lua <-> Tokens <-> AvaloniaXML IR tests
dotnet run --project 2DFighting/2DFighting.csproj -c Release -- --run-avalonia-tests  # 5 Avalonia Studio, gizmo & auto-save tests
```
