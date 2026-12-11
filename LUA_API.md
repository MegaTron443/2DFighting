# Lua Character Scripting Guide & API Reference

Welcome to the Lua character scripting guide for **2DFighting**. Characters live as self-contained `.lua` scripts inside `Scripts/characters/` (or inside a mod's `characters/` folder) and return a single `Character` table defining physics, visuals, animations, skills, and custom logic.

---

## Table of Contents

1. [Quick Start: Minimal Character](#1-quick-start-minimal-character)
2. [Core Concepts: Coordinates, Timing & Sandbox](#2-core-concepts-coordinates-timing--sandbox)
3. [Character Definition Schema](#3-character-definition-schema)
4. [Player, Character & SkillData Objects](#4-player-character--skilldata-objects)
5. [Combat, Math & `PhysicsEngine` Globals](#5-combat-math--physicsengine-globals)
6. [Projectiles & `Trajectories`](#6-projectiles--trajectories)
7. [VFX, Afterimages & Shaders](#7-vfx-afterimages--shaders)
8. [Audio](#8-audio)
9. [Camera, PostFX & Scene Layers](#9-camera-postfx--scene-layers)
10. [Practical Recipes](#10-practical-recipes)

---

## 1. Quick Start: Minimal Character

A minimal playable character needs only `name`, `physics`, `rendering`, `skills`, and `return Character`.

```lua
local Character = {
    name = "Striker",
    description = "Balanced rushdown fighter with a quick jab and sliding sweep.",

    physics = {
        width_pct      = 0.055, -- 5.5% of screen width (~105 px)
        height_pct     = 0.21,  -- 21% of screen height (~227 px)
        walk_speed_pct = 0.28,
        jump_force_pct = -0.68, -- Negative Y moves upward
        gravity_pct    = 1.45,
        friction       = 0.84,
    },

    rendering = {
        body_color = { 60, 140, 240 },
    },

    skills = {
        jab = {
            input_trigger   = Keys.KeyLeft,
            damage          = 14,
            attack_height   = "mid",
            startup_frames  = 5,
            active_frames   = 4,
            recovery_frames = 8,
            hitStun         = 0.24,
            cooldown_time   = 0.25,
            hitbox = { x_offset_pct = 0.65, y_offset_pct = 0.15, width_pct = 1.0, height_pct = 0.35 },
        },

        sweep = {
            input_trigger   = Keys.KeyLeft + Keys.KeyBottom,
            damage          = 22,
            attack_height   = "low",
            startup_frames  = 9,
            active_frames   = 6,
            recovery_frames = 14,
            hitStun         = 0.36,
            cooldown_time   = 0.60,
            hitbox = { x_offset_pct = 0.55, y_offset_pct = 0.72, width_pct = 1.25, height_pct = 0.28 },
        },
    },
}

return Character
```

Save this as `Scripts/characters/striker.lua`. If you don't specify a `sprite_sheet`, the engine draws clean colored hitboxes/silhouettes automatically—great for prototyping frame data before adding art.

---

## 2. Core Concepts: Coordinates, Timing & Sandbox

### Fixed Logical Screen (`1920 x 1080`)
Every simulation calculation runs in a fixed `1920 x 1080` logical coordinate space regardless of window size:
- **Origin `(0, 0)`** is the **top-left** corner of the screen.
- **`+X`** points right; **`-X`** points left.
- **`+Y`** points **down**; **`-Y`** points **up** (so jump forces and launch velocities are negative).
- **`GroundY`** is `918` (`0.85 * 1080`). `player.Position` is the **center** of the fighter's box.

### Two Different Percentage Bases
Be careful which percentage base each API uses:

| Context | Percentage Base | Example |
| :--- | :--- | :--- |
| `physics`, `TranslatePct`, `SetVelocityPct`, `CreateProjectile`, `SpawnVFX` | **Screen (`1920 x 1080`)** | `width_pct = 0.05` = `96 px` |
| Skill `hitbox` (`x_offset_pct`, `y_offset_pct`, `width_pct`, `height_pct`), `SetHitbox(...)` | **Character (`Width x Height`)** | `width_pct = 1.2` = `1.2 * character.Width` |

### Automatic vs. Manual Facing Flips
- **Automatically flipped** based on `player.FacingRight`: skill `hitbox.x_offset_pct`, `CreateProjectile` (`x_offset_pct`, `speed_x_pct`), `SpawnVFX` (`x_offset_pct`, `rotation`), and `character:SetPartOffset` (`offsetXPct`, `rotationDeg`).
- **NOT automatically flipped** (multiply X by `local dir = player.FacingRight and 1 or -1`): `player:SetVelocity`, `player:SetVelocityPct`, `player:Translate`, `player:TranslatePct`, and direct `player.Position` assignments.

### Fixed 60 Hz Simulation & Rollback Safety
- Combat updates at a strict fixed **60 ticks per second** (`dt = 1 / 60`).
- Online matches use **rollback netcode**: the engine may rewind and replay ticks using saved snapshots.
- **Never store mutable match state** (stances, charge timers, stack counts, combo trackers) in top-level Lua `local` variables—they are not rolled back and are shared across mirror matches. Store numeric state in `character.CustomData["my_key"]`, which is snapshotted, rolled back, and cleared cleanly each round.

### Lua Sandbox & Determinism
Scripts run inside a strict MoonSharp sandbox so custom characters and Workshop mods are safe online:
- **Allowed modules:** `Basic`, `Table`, `TableIterators`, `String`, `Math`, `Bit32`, `Metatables`, `ErrorHandling`.
- **Blocked:** `os`, `io`, `debug`, `require`, `dofile`, `loadfile`, `loadstring`, `coroutine`.
- **Instruction limits:** `500,000` instructions max when loading a script; `50,000` instructions max per tick callback (`on_passive`, `on_customlogic`, `on_hit`, `on_counter`, `on_blockbreak`, projectile `trajectory` / `on_hit`). Exceeding the limit raises a runtime error instead of freezing the game.
- **Deterministic RNG:** `math.random` and `math.randomseed` automatically route through the match's snapshot-backed **PCG32** RNG (`PhysicsEngine.NextRandomFloat()` / `NextRandomRange()`) so both clients roll identical numbers and rollback restores exact sequences.
- **No mutable closure upvalues in `trajectory`:** Compute evolving projectile positions from immutable spawn coordinates and `proj.ElapsedTime` (never mutating closed-over `baseY` variables tick-to-tick, which diverge on rollback).
- **Safe asset paths:** Asset paths (sprites, sounds, shaders) are resolved relative to the game or mod folder and must not contain `..`, drive letters (`C:`), or leading slashes.

---

## 3. Character Definition Schema

Your script returns a `Character` table with these top-level fields:

| Field | Type | Description |
| :--- | :--- | :--- |
| `name` | `string` | Display name shown in menus and HUD. |
| `description` | `string` | Short fighter summary shown on character select. |
| `physics` | `table` | Fighter size, movement speed, jump, gravity, and friction. |
| `rendering` | `table` | Base sprite sheet, fallback color, shader, and layered parts. |
| `animations` | `table` | Named animation clips (`idle`, `walk`, `jump`, `hurt`, `death`, or skill clip names). |
| `on_passive` | `function` | Optional `function(player, character, dt)` called every tick. |
| `skills` | `table` | Dictionary of named moves (`skills.jab`, `skills.assist`, etc.). |

### `physics`

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `width_pct` | `0.05` | Hurtbox width as a fraction of screen width (`1920`). |
| `height_pct` | `0.20` | Hurtbox height as a fraction of screen height (`1080`). |
| `walk_speed_pct` | `0.25` | Horizontal walk speed (screen width / sec). |
| `jump_force_pct` | `-0.65` | Vertical jump impulse (screen height / sec; negative = up). |
| `gravity_pct` | `1.40` | Downward acceleration (screen height / sec^2). |
| `friction` | `0.85` | Ground horizontal velocity damping applied per tick when idle. |

### `rendering` & `rendering.parts`

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `sprite_sheet` | `nil` | Relative path to sprite sheet image (e.g. `"Assets/Characters/brawler.png"`). |
| `frame_width` | `128` | Frame width in pixels. |
| `frame_height` | `128` | Frame height in pixels. |
| `draw_offset_x_pct` | `0.0` | Horizontal draw offset as a fraction of character `Width`. |
| `draw_offset_y_pct` | `0.0` | Vertical draw offset as a fraction of character `Height`. |
| `body_color` | `{30,80,180}` | `{ R, G, B }` (`0..255`) primary color / fallback box color. |
| `shader` | `nil` | Built-in or custom shader ID (e.g. `"sprite_lut"`). |
| `parts` | `nil` | Table of named visual layers drawn relative to the fighter. |

Each entry inside `rendering.parts.<part_name>` accepts:

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `sprite_sheet` | `nil` | Relative path to part texture/atlas. |
| `shader` | base shader | Optional shader override for this part. |
| `z_order` | `0` | Draw order (higher draws in front). |
| `visible` | `true` | Initial visibility. |
| `x_offset_pct`, `y_offset_pct` | `0.0` | Offset relative to character `Width` / `Height` (X auto-flips). |
| `width_pct`, `height_pct` | `1.0` | Part size relative to character `Width` / `Height`. |
| `rotation` | `0.0` | Rotation in degrees (auto-flips with facing). |
| `is_socket` | `false` | Attaches part offset/angle to animation keyframe `weapon_*` sockets. |
| `is_atlas` | `false` | Uses sprite atlas frames rather than single texture. |
| `additive` | `false` | Draws part with additive blending. |
| `portal_mode` | `false` | Sets `u_PortalMode = 1.0` uniform on the part's material. |
| `color` | `{255,255,255}` | `{ R, G, B }` (`0..255`) primary tint (`u_PrimaryColor`). |
| `secondary_color` | `nil` | `{ R, G, B }` (`0..255`) secondary shader color (`u_SecondaryColor`). |
| `glow_color` | `nil` | `{ R, G, B }` (`0..255`) glow shader color (`u_GlowColor`). |

### `animations`

Each entry inside `animations.<clip_name>` accepts:

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `start_frame` | `0` | First frame index in the sprite sheet. |
| `frame_count` | `1` | Number of frames in this clip. |
| `speed` | `8.0` | Playback frames per second (when not using keyframes). |
| `keyframes` | `nil` | Array of `{ frame, duration, afterimage, weapon_x, weapon_y, weapon_angle }` steps (`duration` in 60 Hz ticks). |

### `skills.<skill_name>`

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `input_trigger` | `0` | `Keys` combination (`Keys.KeyLeft + Keys.KeyTop`). Use `0` for non-input moves like `assist`. |
| `animation` | skill name | Animation clip name inside `animations`. |
| `damage` | `10` | Base health damage on clean hit. |
| `attack_height` | `"mid"` | `"mid"`, `"low"` (must crouch-block), or `"overhead"` (must stand-block). |
| `startup_frames` | `0` | Ticks before the hitbox activates. |
| `active_frames` | `0` | Ticks the hitbox stays active. |
| `recovery_frames` | `0` | Endlag ticks after active frames finish. |
| `hitStun` | `0.25` | Hitstun duration in seconds on hit. |
| `cooldown_time` | `0.0` | Cooldown in seconds before the skill can be used again. |
| `hitbox` | `{0,0,0.2,0.2}` | `{ x_offset_pct, y_offset_pct, width_pct, height_pct }` relative to **character `Width`/`Height`**. |
| `is_blockbreak` | `false` | Shatters guard and triggers `on_blockbreak` on blocked hit. |
| `is_counter` | `false` | Marks move as a counter/parry stance; triggers `on_counter` when struck. |
| `is_hyperframes` | `false` | Enables super/hyper armor window during this skill. |
| `hyper_start_frame` | `0` | Action frame when armor starts. |
| `hyper_frames` | `0` | Duration of armor in ticks. |
| `on_customlogic` | `nil` | `function(player, character, dt)` called **every tick** while skill is active (`is_customlogic = true` optional; callback also fires automatically when provided). Note: setting `is_customlogic = true` skips default auto-air-stall and signals custom movement/hitbox control. |
| `on_hit` | `nil` | `function(player, target, skill)` — **replaces** default damage/knockback/VFX on hit. |
| `on_counter` | `nil` | `function(player, target)` — runs when a counter move absorbs a hit (`player` = defending counter user, `target` = attacker). |
| `on_blockbreak` | `nil` | `function(player, target)` — runs when a block-breaking hit breaks guard. |

> **2v2 Assist Support:** Adding `skills.assist` with `input_trigger = 0` lets the engine pick that exact move whenever this fighter is called in as a 2v2 tag assist. Without `skills.assist`, the engine picks the simplest non-counter skill automatically.

---

## 4. Player, Character & SkillData Objects

Remember Lua's syntax rule: read or write **properties** with a dot (`.`), and call **methods** with a colon (`:`).

### `Player` Properties & Methods

| Group | Members |
| :--- | :--- |
| **Position & Physics** | `Position` (`Vector2`, replace whole value with `NewVec2(x, y)`), `PosX`, `PosY`, `Velocity` (`Vector2`), `ScreenWidth` (`1920`), `ScreenHeight` (`1080`), `FacingRight`, `IsGrounded`, `IsOnPlatform`, `IsCrouching`, `PlatformDropTimer`, `IsAirStalled`, `HasUsedAirStall` |
| **Movement Methods** | `player:Translate(dx, dy)`, `player:TranslatePct(dxPct, dyPct)`, `player:SetVelocity(vx, vy)`, `player:SetVelocityPct(vxPct, vyPct)`, `player:RequestPlatformDrop()`, `player:SavePreviousState()` *(call after teleports so rendering snaps cleanly instead of interpolating)* |
| **Health & Combat** | `Health`, `MAX_HEALTH` (`350`), `IsAlive`, `HitstunTimer`, `TimeSinceHitstun`, `InvulnerableTimer`, `TechPopupTimer`, `IsInHitstun`, `IsInvulnerable`, `IsNeutralBlocking`, `IsHoldingBack`, `ComboCount`, `RoundsWon`, `LastExecutedSkillName`, `TargetOpponent` |
| **Identity & Team** | `PlayerIndex`, `Name`, `IsAI`, `CurrentCharacter`, `PrimaryCharacter`, `PartnerCharacter`, `ActivePartnerCharacter`, `ActiveMemberIndex` (`0` or `1`), `HasPartner`, `IsTagTeam`, `IsTeamAlive`, `TotalTeamHealth`, `TagCooldownTimer`, `AssistCooldownTimer`, `IsAssistActive`, `AssistFacingRight`, `AssistActionFrame` |
| **Tag & Assist Methods** | `player:TryTagSwitch(forced)`, `player:TryCallAssist()` |

### `Character` Properties & Methods

| Group | Members |
| :--- | :--- |
| **Identity & State** | `CharacterId`, `WorkshopId`, `Name`, `Description`, `ScriptHash`, `BaseScriptHash`, `CustomData` (`character.CustomData["key"]` float map), `Skills`, `SkillCooldowns` (`character.SkillCooldowns["name"]`), `ActiveSkill`, `CurrentActionFrame` (`0` on first tick), `HasHit`, `IsHitboxActive`, `IsHyperArmorActive` |
| **Stats (Pixels & Ratios)** | `Width`, `Height`, `WalkSpeed`, `JumpForce`, `Gravity`, `WidthPct`, `HeightPct`, `WalkSpeedPct`, `JumpForcePct`, `GravityPct`, `Friction`, `HitStun`, `DrawOffsetXPct`, `DrawOffsetYPct`, `FrameWidth`, `FrameHeight` |
| **Movement & Skills** | `character:Move(player, dir)`, `character:Jump(player)`, `character:ExecuteSkill(player, skillName)` |
| **Parts & Shaders** | `BaseMaterial`, `Parts`, `character:SetPartVisible(part, visible)`, `character:IsPartVisible(part)`, `character:SetPartTexture(part, relPath)`, `character:SetPartScale(part, wPct, hPct)`, `character:SetPartOffset(part, xPct, yPct[, rotDeg])`, `character:SetPartShaderFloat(part, uniform, val)`, `character:SetPartShaderVec2(part, uniform, x, y)`, `character:SetPartShaderColor(part, uniform, r, g, b)`, `character:SetShaderFloat(uniform, val)`, `character:SetShaderVec2(uniform, x, y)`, `character:SetShaderColor(uniform, r, g, b)` |
| **Afterimages** | `EmitAfterimages` (`bool`), `AfterimageTint` (`Vector3`), `character:SpawnAfterimage([r, g, b])` |

### `SkillData` Properties & Methods

- **Properties:** `Name`, `AnimationClipName`, `ShortLabel`, `TriggerMask`, `Damage`, `Height`, `StartupFrames`, `ActiveFrames`, `RecoveryFrames`, `HitStun`, `CooldownTime`, `CurrentCooldown`, `IsBlockBreak`, `IsCounter`, `IsHyperFrames`, `HyperStartFrame`, `HyperFrames`.
- **Method:** `skill:SetHitbox(xOffPct, yOffPct, widthPct, heightPct)` (character-relative percentages; same as global `SetHitbox(skill, ...)`).

---

## 5. Combat, Math & `PhysicsEngine` Globals

### Global Functions

| Function | Description |
| :--- | :--- |
| `NewVec2(x, y)` | Creates a `Vector2` (use when assigning `player.Position = NewVec2(x, y)`). |
| `ApplyHitForce(player, target, dmg, hitStunSec, groundKnockbackPct)` | Deals damage, applies hitstun, pushes `target` along the ground (`groundKnockbackPct` is screen-width %), respects block/counter/armor. |
| `ApplyLaunchForce(player, target, dmg, hitStunSec, launchXPct, launchYPct)` | Deals damage and launches `target` into the air (`launchYPct` should be negative to launch up). |
| `SetHitbox(skill, xOffPct, yOffPct, wPct, hPct)` | Updates a `SkillData` hitbox dynamically (percentages of character `Width`/`Height`). |
| `SetHitstop(frames)` | Pauses hitstop simulation for `frames` ticks (takes the max of current and requested hitstop). |
| `Log(value)` | Logs a debug message to diagnostics. |

### Shared Lua Prelude Helpers
Loaded automatically into every character environment by `LuaEngine`—do **not** redefine these locally in character files:

| Helper | Description |
| :--- | :--- |
| `Clamp(v, lo, hi)` | Clamps numeric value `v` into `[lo, hi]`. |
| `Lerp(a, b, t)` | Clamped linear interpolation (`t` in `0..1`). |
| `SmoothStep(t)` | Smooth Hermite interpolation (`t` clamped to `0..1`). |
| `LerpPart(character, partName, x0, y0, r0, x1, y1, r1, t)` | Smoothly interpolates `character:SetPartOffset(partName, x, y, rot)` from pose 0 to pose 1. |
| `FacingDir(player)` | Returns `1` when `player.FacingRight`, `-1` otherwise. |
| `PlaySkillSfx(player, entry[, overrides])` | Copies `entry` (`sound`, `bus`, `pitch`, `volume`, `pitch_jitter`, `volume_jitter`, `duck_*`), applies optional `overrides`, and calls `PlaySound(player, payload)`. |

### `Keys` Constants

Combine buttons with `+` for `input_trigger`:

| Constant | Bit Value | Meaning |
| :--- | :--- | :--- |
| `Keys.KeyTop` | `1` | Light / Top attack |
| `Keys.KeyBottom` | `2` | Heavy / Bottom attack |
| `Keys.KeyLeft` | `4` | Back / Special 1 |
| `Keys.KeyRight` | `8` | Forward / Special 2 |

### `PhysicsEngine` Global

- **Arena & Timing:** `PhysicsEngine.LogicalWidth` (`1920`), `PhysicsEngine.LogicalHeight` (`1080`), `PhysicsEngine.GroundY` (`918.0`), `PhysicsEngine.LeftBoundary`, `PhysicsEngine.RightBoundary`, `PhysicsEngine.GetEffectiveGroundY(posVec2)`, `PhysicsEngine.CurrentRound`, `PhysicsEngine.RoundTimer`, `PhysicsEngine.HitstopTimer`, `PhysicsEngine.IsTrainingMode`.
- **Deterministic RNG (PCG32):** `PhysicsEngine.NextRandomUInt()`, `PhysicsEngine.NextRandomInt(max)`, `PhysicsEngine.NextRandomRange(min, max)`, `PhysicsEngine.NextRandomFloat()`, `PhysicsEngine.NextRandomDouble()`, `PhysicsEngine.SeedRng(seed)` (automatically snapshotted & restored during rollback; `math.random()` calls `NextRandomFloat()` / `NextRandomRange()`).

---

## 6. Projectiles & `Trajectories`

Spawn a configurable projectile with `CreateProjectile(owner, configTable)` or quick linear/scripted shots with `CreateProjectile(owner, offsetPctVec2, velocityPctVec2[, onHitFunc, trajectoryFunc])`.

### `CreateProjectile(owner, config)` Keys

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `x_offset_pct`, `y_offset_pct` | `0.06`, `0.0` | Spawn offset relative to screen `1920x1080` (X auto-flips). |
| `speed_x_pct`, `speed_y_pct` | `0.45`, `0.0` | Initial velocity in screen-size / sec (X auto-flips). |
| `width_pct`, `height_pct` | `0.035`, `0.055` | Hitbox size relative to screen `1920x1080`. |
| `damage` | `12` | Base damage. |
| `hitStun` | `0.30` | Hitstun in seconds. |
| `knockback_pct` | `0.14` | Ground pushback as screen width %. |
| `lifetime` | `3.0` | Auto-despawn time in seconds. |
| `attack_height` | `"mid"` | `"mid"`, `"low"`, or `"overhead"`. |
| `destroy_on_hit` | `true` | If `false`, projectile survives hitting (call `proj:ResetHit()` to re-arm it). |
| `is_blockbreak` | `false` | Breaks guard on block. |
| `sprite_sheet` (or `sprite`) | `nil` | Optional relative path to projectile sprite texture. |
| `spin_speed` | `0.0` | Angular spin speed in degrees/sec for sprite/shader projectiles. |
| `color` | `{255,140,0}` | `{ R, G, B }` (`0..255`) fallback color and `u_AccentColor`. |
| `shader` | `nil` | Optional projectile shader ID (sets `u_AccentColor`, `u_FlipX`, `u_ScrollSpeed`). |
| `scroll_speed` | `1.2` | Passed to `u_ScrollSpeed` when `shader` is set. |
| `rotate_to_velocity` | `false` | Rotates projectile visual toward velocity vector. |
| `trajectory` | `nil` | `function(proj, dt)` run every tick, or one of `Trajectories.*`. |
| `on_hit` | `nil` | `function(player, target, proj)` — replaces default hit handling when set (`player` = owner, `target` = struck opponent). |

### Built-in `Trajectories` Presets

- `Trajectories.Linear()` — Constant velocity.
- `Trajectories.SineWave(amplitudePx, frequency)` — Vertical wave motion.
- `Trajectories.Gravity(gravityPxPerSec, bounceFactor)` — Ballistic arc (`bounceFactor > 0` bounces off floor; `0` destroys on landing).
- `Trajectories.Boomerang(turnAroundTime, accelPx)` — Decelerates, reverses toward owner, and automatically calls `proj:ResetHit()` once at `turnAroundTime`.
- `Trajectories.Homing(turnRate)` — Steers vertically toward `proj.Target`.

### `Projectile` Object

- **Properties:** `PosX`, `PosY`, `VelX`, `VelY`, `Position`, `GroundY`, `Width`, `Height`, `WidthPct`, `HeightPct`, `Damage`, `HitStun`, `KnockbackPct`, `ElapsedTime`, `Lifetime`, `DestroyOnHit`, `IsActive`, `HasHit`, `FacingRight`, `IsBlockBreak`, `RotateToVelocity`, `Material` (`RenderMaterial`), `Owner`, `Target`.
- **Methods:** `proj:SetVelocity(vx, vy)`, `proj:Translate(dx, dy)`, `proj:ResetHit()`, `proj:Destroy()`, `proj:SavePreviousState()`.

---

## 7. VFX, Afterimages & Shaders

### `SpawnVFX(owner, config)`

```lua
SpawnVFX(player, {
    preset = "SlashArc",
    x_offset_pct = 0.06,
    y_offset_pct = -0.02,
    scale = 1.4,
    rotation = -25,
    color = { 120, 220, 255 },
})
```

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `preset` (or `type`) | `"Shockwave"` | `"HitSpark"`, `"HeavyHitSpark"`, `"BlockSpark"`, `"BlockBreak"`, `"CounterFlash"`, `"Shockwave"`, `"Explosion"`, `"Dust"`, `"HealGlow"`, `"Afterimage"`, `"SlashArc"` |
| `spawn_at_target` | `false` | Anchors at `owner.TargetOpponent` instead of `owner`. |
| `x_offset_pct`, `y_offset_pct` | `0.0`, `0.0` | Screen-percentage offset from anchor (X auto-flips). |
| `scale` | `1.0` | Radius/size multiplier. |
| `lifetime` | preset default | Custom duration in seconds (`> 0`). |
| `color` | preset default | `{ R, G, B }` (`0..255`). |
| `rotation` | `0.0` | Degrees (auto-flips horizontally with facing). |
| `flip_y` | `false` | Flips `SlashArc` or sprite vertically. |
| `sprite` | `nil` | Custom sprite-sheet name in VFX textures. |
| `frame_width`, `frame_height` | `128`, `128` | Frame dimensions when `sprite` is provided. |
| `shader` | `nil` | Custom shader ID rendered on a VFX quad. |

### `RenderMaterial` & Shaders

Access `character.BaseMaterial` or `proj.Material` (both return `RenderMaterial`):
- Properties: `mat.ShaderId` (get/set), `mat.BlendMode`, `mat.HasShader`.
- Methods: `mat:SetFloat(uniform, val)`, `mat:SetVec2(uniform, x, y)`, `mat:SetColor(uniform, r, g, b)` *(accepts either `0..1` or `0..255`)*.
- Built-in shader IDs include `"sprite_lut"`, `"cosmic_slash"`, `"postfx_cosmic"`, `"scene_default"`, `"scene_parallax"`, `"scene_foreground"`, `"ui_button"`, `"hud_bar"`, plus custom `.fs` shaders placed in `Assets/Shaders/<id>.fs`.

---

## 8. Audio

| Function | Description |
| :--- | :--- |
| `PlaySound(playerOrNil, soundNameOrTable)` | Plays a sound attached to `player` or globally (`nil`). |
| `PlaySkillSfx(player, entry[, overrides])` | Shared prelude wrapper merging an `SFX` entry table with optional overrides and calling `PlaySound`. |
| `TriggerAudioDuck(targetGain, holdFrames, recoverySec)` | Ducks background music/world buses temporarily for dramatic impact. |
| `SetAudioBusVolume(busName, vol)` | Sets mixer bus volume (`0.0` to `1.0`). |
| `SetAudioBusLowPass(busName, cutoffHz)` | Applies low-pass filter to a bus (`60` to `20000` Hz). |

- **Sound table schema (`PlaySound(player, config)`):**
  ```lua
  {
      sound         = "brawler_jab_whoosh", -- also accepts name / synth aliases or SoundType names
      bus           = "sfx_character",      -- "bgm" | "sfx_world" | "sfx_character"
      pitch         = 1.0,                  -- clamped 0.2..3.0
      volume        = 0.85,                 -- multiplier clamped 0.0..1.0 after bus gain
      pitch_jitter  = 0.04,                 -- clamped 0.0..0.15
      volume_jitter = 0.05,                 -- clamped 0.0..0.20
      duck_world    = 0.05,                 -- optional: ducks bgm & sfx_world
      duck_frames   = 10,                   -- optional hold duration in ticks
      duck_recovery = 0.60,                 -- optional recovery time in seconds
  }
  ```
- **Built-in baked SFX groups (`Assets/Sounds/SFX/`, 119 keys x 3 random variants):**
  - **Core / Cosmic:** `default`, `cosmic_sub_drop`, `cosmic_heavy_slash`, `cosmic_light_slash`, `cosmic_recall`, `prism_chime`.
  - **Combat & Movement:** `combat_hurt_light`, `combat_hurt`, `combat_hurt_heavy`, `combat_block`, `combat_block_break`, `combat_counter`, `combat_ko`, `combat_tag_in`, `combat_heal`, `combat_tech`, `parry_stance`.
  - **Archetypes:** `punch_whoosh`, `punch_impact`, `heavy_slam`, `blade_thrust`, `blade_cleave`, `wind_gale`, `cyber_bow_twang`, `cyber_shotgun`, `cyber_laser_charge`, `cyber_laser_fire`, `shadow_blink`, `chakram_spin`, `holy_bell`, `fire_whoosh`, `fire_explode`, `void_rumble`, `time_stop`, `time_tick`, `stone_heave`.
  - **UI:** `ui_click`, `ui_hit`, `ui_locked`.
  - **Fighter-specific:** `brawler_*`, `chronos_*`, `gravity_*`, `lancer_*`, `phantom_*`, `priest_*`, `titan_*`, `vesper_*`.
- **SoundType enum names:** `"Hurt"`, `"Block"`, `"BlockBreak"`, `"Skill"`, `"OnCounter"`, `"Death"`, `"RoundStart"`, `"CustomOnHit"`.
- **Audio buses:** `"bgm"`, `"sfx_world"`, `"sfx_character"`.

---

## 9. Camera, PostFX & Scene Layers

All presentation calls below automatically become no-ops during headless simulation/training so they never break determinism.

| System | Functions |
| :--- | :--- |
| **Screen Effects** | `TriggerScreenShake(xPx, yPx, frames)`, `TriggerImpactFrame(frames, mode)` (`1` = monochrome, `2` = inverted void), `TriggerPaletteShift(r, g, b, intensity, holdFrames, fadeSec)`, `TriggerGravityPinch(amount, holdFrames, fadeSec, centerX, centerY)` |
| **PostFX Shaders** | `EnablePostFX(shaderId, priority)`, `DisablePostFX(shaderId)`, `SetPostFXFloat(shaderId, uniform, val)`, `SetPostFXVec2(shaderId, uniform, x, y)`, `SetPostFXColor(shaderId, uniform, r, g, b)` |
| **Camera** | `TriggerCameraFocus(x, y, zoom, durationSec)`, `ClearCameraFocus()`, `SetCameraZoomLimits(minZoom, maxZoom)`, `GetCameraZoom()` |
| **Scene Layers** | `AddSceneLayer(name, texPath?, shaderId?, isForeground?)`, `GetSceneLayer(name)`, `SetSceneLayerTexture(name, path)`, `SetSceneLayerShader(name, shaderId)`, `SetSceneLayerFloat(name, u, v)`, `SetSceneLayerVec2(name, u, x, y)`, `SetSceneLayerColor(name, u, r, g, b)`, `SetSceneLayerTint(name, r, g, b, a)` |

---

## 10. Practical Recipes

### Clean Teleport (No Lerp Smear)
Whenever you jump a player directly to a new position, clamp inside the arena and call `player:SavePreviousState()` immediately afterward:

```lua
on_customlogic = function(player, character, dt)
    if character.CurrentActionFrame == 8 then
        local target = player.TargetOpponent
        if not target then return end

        local behindDir = target.FacingRight and -1 or 1
        local destX = math.max(PhysicsEngine.LeftBoundary,
                      math.min(PhysicsEngine.RightBoundary - character.Width,
                      target.PosX + behindDir * 140))

        player.Position = NewVec2(destX, target.PosY)
        player:SavePreviousState() -- Snap visual cleanly with no smeared trail
        player:SetVelocity(0, 0)
    end
end
```

### Boomerang Projectile With Return Hit
```lua
on_customlogic = function(player, character, dt)
    if character.CurrentActionFrame == 10 then
        CreateProjectile(player, {
            x_offset_pct = 0.05,
            speed_x_pct  = 0.55,
            lifetime     = 2.2,
            damage       = 16,
            destroy_on_hit = false,
            trajectory   = Trajectories.Boomerang(0.65, 900),
        })
    end
end
```

### Rollback-Safe Stance Timer via `character.CustomData`
```lua
on_passive = function(player, character, dt)
    local charge = character.CustomData["charge"] or 0
    if player.IsCrouching and player.IsGrounded then
        charge = math.min(3.0, charge + dt)
    else
        charge = math.max(0.0, charge - dt * 0.5)
    end
    character.CustomData["charge"] = charge
    character:SetShaderFloat("u_ChargeGlow", charge / 3.0)
end
```
