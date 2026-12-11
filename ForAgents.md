# Agent Handbook: Creating Lua Characters

This document is strictly for authoring playable character scripts in **2DFighting** (`Scripts/characters/<name>.lua` or mod character folders). Use only the documented Lua APIs and follow every gotcha below so generated characters work cleanly in local matches, 2v2 tag-team, AI training, and online rollback netcode.

---

## 1. Common Catches & Gotchas (Read First)

1. **Always call `player:SavePreviousState()` after teleporting**
   - Setting `player.Position = NewVec2(x, y)` without calling `player:SavePreviousState()` causes render interpolation to smear the character across the screen on the teleport frame.
   - Same for projectiles: call `proj:SavePreviousState()` if you warp `proj.Position`.
   - The exact method name is `SavePreviousState()` (not `SavePosition`).

2. **`Vector2` properties are value types—never mutate `.X` or `.Y` directly**
   - `player.Position.X = 500` modifies a temporary copy and **does nothing**.
   - **DO:** `player.Position = NewVec2(x, y)`, `player:Translate(dx, dy)`, `player:TranslatePct(dxPct, dyPct)`, `player:SetVelocity(vx, vy)`, `player:SetVelocityPct(vxPct, vyPct)`.

3. **Never store mutable match state in module-level `local` variables**
   - Online rollback rewinds game state, **not** Lua module locals, and mirror matches share script environments.
   - **DO:** Store all mutable timers, stacks, stance flags, or phase counters as numbers in `character.CustomData["key"]` (automatically snapshotted, rolled back, and cleared each round).
   - Pure constants (`local DASH_SPEED = 0.65`) and pure helper functions are safe as locals.
   - Never mutate closed-over Lua variables (`baseY = baseY + dy * dt`) inside projectile `trajectory` callbacks; compute positions from immutable spawn values and `proj.ElapsedTime` (`anchorY + driftY * proj.ElapsedTime`) so rollback stays bit-exact.

4. **Properties use `.` — Methods use `:`**
   - Calling `player.SetVelocityPct(0.4, 0)` throws a MoonSharp error (`self` missing).
   - **DO:** `player:SetVelocityPct(0.4, 0)`, `character:SetPartVisible("blade", true)`, `proj:ResetHit()`.

5. **Two different percentage bases**
   - **Screen-relative (`1920 x 1080`):** `physics` fields (`width_pct`, `walk_speed_pct`, `jump_force_pct`, etc.), `player:TranslatePct`, `player:SetVelocityPct`, `CreateProjectile` (`x_offset_pct`, `speed_x_pct`, `width_pct`, `height_pct`, `knockback_pct`), `SpawnVFX` (`x_offset_pct`, `y_offset_pct`).
   - **Character-relative (`character.Width x character.Height`):** skill `hitbox` (`x_offset_pct`, `y_offset_pct`, `width_pct`, `height_pct`), `SetHitbox(...)`, `rendering.draw_offset_*_pct`, and `rendering.parts.*` (`x_offset_pct`, `y_offset_pct`, `width_pct`, `height_pct`).

6. **Coordinate axes & facing-flip asymmetry**
   - Logical screen is always `1920 x 1080`; origin `(0, 0)` is top-left; **`-Y` is UP** (`jump_force_pct = -0.65`); `GroundY = 918`.
   - **Auto-flipped by `FacingRight`:** skill `hitbox.x_offset_pct`, `CreateProjectile` (`x_offset_pct`, `speed_x_pct`), `SpawnVFX` (`x_offset_pct`, `rotation`), `character:SetPartOffset` (`offsetXPct`, `rotationDeg`).
   - **NOT auto-flipped (multiply X by `local dir = player.FacingRight and 1 or -1`):** `player:SetVelocity`, `player:SetVelocityPct`, `player:Translate`, `player:TranslatePct`, `player.Position`.

7. **Clamp teleports & dashes inside arena bounds**
   - Always clamp X between `PhysicsEngine.LeftBoundary` and `PhysicsEngine.RightBoundary - character.Width` (or keep inside stage bounds) and keep `Y <= PhysicsEngine.GroundY` before calling `player:SavePreviousState()`.

8. **`on_customlogic` runs EVERY tick of the skill**
   - `character.CurrentActionFrame` starts at `0` on the skill's first update tick and increments once per 60 Hz frame.
   - Gate one-shot actions (teleports, projectile spawns, SFX, VFX) with `if character.CurrentActionFrame == 8 then ... end`—never spawn projectiles unconditionally every frame.

9. **Standardized callback signatures `(player, target, ...)` — `on_hit` / `on_counter` / `on_blockbreak` replace default damage handling**
   - Always name the acting fighter `player` and the opponent `target`:
     - `on_hit = function(player, target, skill) ... end`
     - `on_counter = function(player, target) ... end`
     - `on_blockbreak = function(player, target) ... end`
     - `CreateProjectile.on_hit = function(player, target, proj) ... end`
   - Defining `on_hit` skips the engine's built-in damage and knockback. You **must** call `ApplyHitForce(...)` or `ApplyLaunchForce(...)` inside `on_hit` (and inside `projectile.on_hit`) or the attack deals 0 damage.

10. **Piercing & returning projectiles need `proj:ResetHit()`**
    - Setting `destroy_on_hit = false` keeps the projectile alive, but `proj.HasHit` stays `true` so it won't hit again until you call `proj:ResetHit()` (e.g., on turnaround or every N frames). `Trajectories.Boomerang` calls `ResetHit()` once automatically at `turnAroundTime`.

11. **Color value ranges differ between tables and shader setters**
    - Lua config tables (`body_color`, `parts.*.color`, `secondary_color`, `glow_color`, `CreateProjectile.color`, `SpawnVFX.color`) expect `{ R, G, B }` in **`0..255`**.
    - Shader/PostFX/SceneLayer color methods (`SetShaderColor`, `SetPartShaderColor`, `SetPostFXColor`, `SetSceneLayerColor`, `TriggerPaletteShift`) accept either `0..1` or `0..255`.

12. **Sandbox limits & forbidden modules/paths**
    - Allowed MoonSharp modules only: `Basic`, `Table`, `TableIterators`, `String`, `Math`, `Bit32`, `Metatables`, `ErrorHandling`.
    - No `os`, `io`, `debug`, `require`, `dofile`, `loadfile`, `loadstring`, `coroutine`.
    - Instruction caps: `500,000` on load; `50,000` per tick callback (`on_passive`, `on_customlogic`, `on_hit`, etc.)—avoid heavy nested loops or dynamic allocations per frame.
    - `math.random` / `math.randomseed` route deterministically through **PCG32** (`PhysicsEngine.NextRandomFloat()` / `NextRandomRange()`) and are snapshotted & restored across rollback. Safe to use inside skills!
    - Asset paths cannot contain `..`, `:`, or leading `/` / `\`.

13. **2v2 Tag-Team & Assist compatibility**
    - Include a clean `skills.assist = { input_trigger = 0, ... }` if you want a dedicated assist move when this character is a 2v2 partner.
    - Always operate on the `player` and `character` parameters passed into callbacks rather than assuming single-character globals.

---

## 2. Complete Lua API Reference

### `Character` Table Schema
```lua
local Character = {
    name = "string",
    description = "string",
    physics = {
        width_pct = 0.05, height_pct = 0.20,
        walk_speed_pct = 0.25, jump_force_pct = -0.65,
        gravity_pct = 1.40, friction = 0.85,
    },
    rendering = {
        sprite_sheet = "Assets/Characters/...", -- optional
        frame_width = 128, frame_height = 128,
        draw_offset_x_pct = 0.0, draw_offset_y_pct = 0.0,
        body_color = { 30, 80, 180 },
        shader = "sprite_lut", -- optional
        parts = {
            part_name = {
                sprite_sheet = "...", shader = "...",
                z_order = 0, visible = true,
                x_offset_pct = 0.0, y_offset_pct = 0.0,
                width_pct = 1.0, height_pct = 1.0, rotation = 0.0,
                is_socket = false, is_atlas = false,
                additive = false, portal_mode = false,
                color = { 255, 255, 255 },
                secondary_color = { 35, 30, 55 },
                glow_color = { 185, 65, 255 },
            },
        },
    },
    animations = {
        clip_name = {
            start_frame = 0, frame_count = 1, speed = 8.0,
            keyframes = {
                { frame = 0, duration = 4, afterimage = false, weapon_x = 0, weapon_y = 0, weapon_angle = 0 },
            },
        },
    },
    on_passive = function(player, character, dt) end,
    skills = {
        skill_name = {
            input_trigger = Keys.KeyLeft, -- 0 for assist/non-input skill
            animation = "clip_name",
            damage = 10,
            attack_height = "mid", -- "mid" | "low" | "overhead"
            startup_frames = 6, active_frames = 4, recovery_frames = 10,
            hitStun = 0.25, cooldown_time = 0.0,
            hitbox = { x_offset_pct = 0.5, y_offset_pct = 0.1, width_pct = 1.0, height_pct = 0.4 },
            is_blockbreak = false, is_counter = false,
            is_hyperframes = false, hyper_start_frame = 0, hyper_frames = 0,
            is_customlogic = false,
            on_customlogic = function(player, character, dt) end,
            on_hit         = function(player, target, skill) end,
            on_counter     = function(player, target) end,
            on_blockbreak  = function(player, target) end,
        },
    },
}
return Character
```

### Globals & Shared Prelude Constants
- **Combat & Math:**
  - `NewVec2(x, y)`
  - `ApplyHitForce(player, target, damage, hitStunSec, groundKnockbackPct)`
  - `ApplyLaunchForce(player, target, damage, hitStunSec, launchXPct, launchYPct)`
  - `SetHitbox(skill, xOffPct, yOffPct, widthPct, heightPct)`
  - `SetHitstop(frames)`
  - `Log(value)`
- **Shared Prelude Helpers** *(provided globally by `LuaEngine`; do NOT redefine locally in character files)*:
  - `Clamp(v, lo, hi)`
  - `Lerp(a, b, t)`
  - `SmoothStep(t)`
  - `LerpPart(character, name, x0, y0, r0, x1, y1, r1, t)`
  - `FacingDir(player)`
  - `PlaySkillSfx(player, entry[, overrides])`
- **Keys:** `Keys.KeyTop` (1), `Keys.KeyBottom` (2), `Keys.KeyLeft` (4), `Keys.KeyRight` (8) — combine with `+`.
- **`PhysicsEngine` (static):**
  - Properties: `LogicalWidth` (1920), `LogicalHeight` (1080), `ViewportWidth`, `ViewportHeight`, `GroundY` (918.0), `LeftBoundary`, `RightBoundary`, `CurrentRound`, `RoundTimer`, `HitstopTimer`, `IsTrainingMode`
  - Methods: `GetEffectiveGroundY(posVec2)`, `NextRandomUInt()`, `NextRandomInt(max)`, `NextRandomRange(min, max)`, `NextRandomFloat()`, `NextRandomDouble()`, `SeedRng(seed)`

### `Player`
- **Properties:** `PlayerIndex`, `Name`, `IsAI`, `Health`, `MAX_HEALTH` (350), `IsAlive`, `IsTeamAlive`, `TotalTeamHealth`, `HitstunTimer`, `TimeSinceHitstun`, `InvulnerableTimer`, `TechPopupTimer`, `PlatformDropTimer`, `IsGrounded`, `IsOnPlatform`, `IsCrouching`, `IsAirStalled`, `HasUsedAirStall`, `IsHoldingBack`, `IsNeutralBlocking`, `IsInHitstun`, `IsInvulnerable`, `ComboCount`, `RoundsWon`, `LastExecutedSkillName`, `FacingRight`, `PosX`, `PosY`, `ScreenWidth`, `ScreenHeight`, `Position`, `Velocity`, `TargetOpponent`, `CurrentCharacter`, `PrimaryCharacter`, `PartnerCharacter`, `ActivePartnerCharacter`, `ActiveMemberIndex`, `HasPartner`, `IsTagTeam`, `TagCooldownTimer`, `AssistCooldownTimer`, `IsAssistActive`, `AssistFacingRight`, `AssistActionFrame`
- **Methods (`:`):** `Translate(dx, dy)`, `TranslatePct(dxPct, dyPct)`, `SetVelocity(vx, vy)`, `SetVelocityPct(vxPct, vyPct)`, `RequestPlatformDrop()`, `SavePreviousState()`, `TryTagSwitch(forced)`, `TryCallAssist()`

### `Character` & `SkillData`
- **`Character` Properties:** `CharacterId`, `WorkshopId`, `Name`, `Description`, `ScriptHash`, `BaseScriptHash`, `Width`, `Height`, `WalkSpeed`, `JumpForce`, `Gravity`, `WidthPct`, `HeightPct`, `WalkSpeedPct`, `JumpForcePct`, `GravityPct`, `Friction`, `HitStun`, `DrawOffsetXPct`, `DrawOffsetYPct`, `FrameWidth`, `FrameHeight`, `ActiveSkill`, `CurrentActionFrame`, `HasHit`, `IsHitboxActive`, `IsHyperArmorActive`, `Skills`, `SkillCooldowns["name"]`, `CustomData["key"]`, `BaseMaterial`, `Parts`, `EmitAfterimages`, `AfterimageTint`
- **`Character` Methods (`:`):** `Move(player, dir)`, `Jump(player)`, `ExecuteSkill(player, skillName)`, `SetPartVisible(part, visible)`, `IsPartVisible(part)`, `SetPartTexture(part, relPath)`, `SetPartScale(part, wPct, hPct)`, `SetPartOffset(part, xPct, yPct[, rotDeg])`, `SetPartShaderFloat(part, u, val)`, `SetPartShaderVec2(part, u, x, y)`, `SetPartShaderColor(part, u, r, g, b)`, `SetShaderFloat(u, val)`, `SetShaderVec2(u, x, y)`, `SetShaderColor(u, r, g, b)`, `SpawnAfterimage([r, g, b])`
- **`SkillData`:** Properties `Name`, `AnimationClipName`, `ShortLabel`, `TriggerMask`, `Damage`, `Height`, `StartupFrames`, `ActiveFrames`, `RecoveryFrames`, `HitStun`, `CooldownTime`, `CurrentCooldown`, `IsBlockBreak`, `IsCounter`, `IsHyperFrames`, `HyperStartFrame`, `HyperFrames`; method `skill:SetHitbox(xOffPct, yOffPct, wPct, hPct)`.

### `Projectile`, `Trajectories` & `RenderMaterial`
- **Spawn:** `CreateProjectile(player, config)` (keys: `x_offset_pct`, `y_offset_pct`, `speed_x_pct`, `speed_y_pct`, `width_pct`, `height_pct`, `damage`, `hitStun`, `knockback_pct`, `lifetime`, `attack_height`, `destroy_on_hit`, `is_blockbreak`, `sprite_sheet`/`sprite`, `spin_speed`, `color`, `shader`, `scroll_speed`, `rotate_to_velocity`, `trajectory = function(proj, dt)`, `on_hit = function(player, target, proj)`) or `create_projectile(player, offsetPctVec2, velPctVec2[, onHit, trajectory])`.
- **`Trajectories`:** `Linear()`, `SineWave(ampPx, freq)`, `Gravity(gravPxPerSec, bounceFactor)`, `Boomerang(turnAroundTime, accelPx)`, `Homing(turnRate)`.
- **`Projectile` Properties:** `PosX`, `PosY`, `VelX`, `VelY`, `Position`, `GroundY`, `Width`, `Height`, `WidthPct`, `HeightPct`, `Damage`, `HitStun`, `KnockbackPct`, `ElapsedTime`, `Lifetime`, `DestroyOnHit`, `IsActive`, `HasHit`, `FacingRight`, `IsBlockBreak`, `RotateToVelocity`, `Material`, `Owner`, `Target`.
- **`Projectile` Methods (`:`):** `SetVelocity(vx, vy)`, `Translate(dx, dy)`, `ResetHit()`, `Destroy()`, `SavePreviousState()`.
- **`RenderMaterial`:** Properties `ShaderId`, `BlendMode`, `HasShader`; methods `SetFloat(u, v)`, `SetVec2(u, x, y)`, `SetColor(u, r, g, b)`.

### `SpawnVFX`, Audio, Camera, PostFX & Scene Layers
- **`SpawnVFX(owner, config)`:**
  - `preset` / `type`: `"HitSpark"`, `"HeavyHitSpark"`, `"BlockSpark"`, `"BlockBreak"`, `"CounterFlash"`, `"Shockwave"`, `"Explosion"`, `"Dust"`, `"HealGlow"`, `"Afterimage"`, `"SlashArc"`
  - Keys: `spawn_at_target`, `x_offset_pct`, `y_offset_pct`, `scale`, `lifetime`, `color`, `rotation`, `flip_y`, `sprite`, `frame_width`, `frame_height`, `shader`
- **Audio:**
  - `PlaySound(playerOrNil, soundNameOrTable)` — table schema `{ sound = "...", bus = "sfx_character", pitch = 1.0, volume = 0.85, pitch_jitter = 0.04, volume_jitter = 0.05, duck_world = 0.05, duck_frames = 10, duck_recovery = 0.60 }` (`name`/`synth` also accepted as aliases for `sound`); `SFX` tables work directly with prelude `PlaySkillSfx(player, SFX.my_cue, overrides)`.
  - **Baked SFX library (`Assets/Sounds/SFX/`, 119 keys):** Core (`default`, `cosmic_sub_drop`, `cosmic_heavy_slash`, `cosmic_light_slash`, `cosmic_recall`, `prism_chime`), Combat (`combat_hurt_light`, `combat_hurt`, `combat_hurt_heavy`, `combat_block`, `combat_block_break`, `combat_counter`, `combat_ko`, `combat_tag_in`, `combat_heal`, `combat_tech`, `parry_stance`), Archetypes (`punch_whoosh`, `punch_impact`, `heavy_slam`, `blade_thrust`, `blade_cleave`, `wind_gale`, `cyber_bow_twang`, `cyber_shotgun`, `cyber_laser_charge`, `cyber_laser_fire`, `shadow_blink`, `chakram_spin`, `holy_bell`, `fire_whoosh`, `fire_explode`, `void_rumble`, `time_stop`, `time_tick`, `stone_heave`), UI (`ui_click`, `ui_hit`, `ui_locked`), and character prefixes (`brawler_*`, `chronos_*`, `gravity_*`, `lancer_*`, `phantom_*`, `priest_*`, `titan_*`, `vesper_*`).
  - `SoundType` cues: `"Hurt"`, `"Block"`, `"BlockBreak"`, `"Skill"`, `"OnCounter"`, `"Death"`, `"RoundStart"`, `"CustomOnHit"`.
  - `TriggerAudioDuck(targetGain, holdFrames, recoverySec)`, `SetAudioBusVolume(busName, vol)`, `SetAudioBusLowPass(busName, cutoffHz)` — buses: `"bgm"`, `"sfx_world"`, `"sfx_character"`.
- **PostFX & Screen:** `TriggerScreenShake(xPx, yPx, frames)`, `TriggerImpactFrame(frames, mode)` (`1`=mono, `2`=inverted), `TriggerPaletteShift(r, g, b, intensity, holdFrames, fadeSec)`, `TriggerGravityPinch(amount, holdFrames, fadeSec, cx, cy)`, `EnablePostFX(shaderId, priority)`, `DisablePostFX(shaderId)`, `SetPostFXFloat(shaderId, u, v)`, `SetPostFXVec2(shaderId, u, x, y)`, `SetPostFXColor(shaderId, u, r, g, b)`.
- **Camera:** `TriggerCameraFocus(x, y, zoom, durationSec)`, `ClearCameraFocus()`, `SetCameraZoomLimits(minZoom, maxZoom)`, `GetCameraZoom()`.
- **Scene Layers:** `AddSceneLayer(name, texPath?, shaderId?, isForeground?)`, `GetSceneLayer(name)`, `SetSceneLayerTexture(name, path)`, `SetSceneLayerShader(name, shaderId)`, `SetSceneLayerFloat(name, u, v)`, `SetSceneLayerVec2(name, u, x, y)`, `SetSceneLayerColor(name, u, r, g, b)`, `SetSceneLayerTint(name, r, g, b, a)`.
- **Built-in Shaders:** `"sprite_lut"`, `"cosmic_slash"`, `"postfx_cosmic"`, `"scene_default"`, `"scene_parallax"`, `"scene_foreground"`, `"ui_button"`, `"hud_bar"`, or custom `.fs` shaders in `Assets/Shaders/<id>.fs`.

---

## 3. Clean Lua Character Style Guide

Follow this clean top-to-bottom layout used by the built-in roster:

1. **Tuning Constants (`UPPER_SNAKE_CASE`)** at the top of the file (damage values, frame timings, speed ratios, arena padding) instead of magic numbers buried in callbacks.
2. **Centralized `SFX` Table** mapping skill keys to `{ sound, pitch, volume, pitch_jitter, volume_jitter, duck_* }` entries paired with the shared prelude `PlaySkillSfx(player, entry, overrides)` helper—never duplicate `PlaySkillSfx`, `Clamp`, `Lerp`, `SmoothStep`, `LerpPart`, or `FacingDir` locally in character scripts.
3. **Standardized Callback Signatures**: `on_customlogic = function(player, character, dt)`, `on_hit = function(player, target, skill)`, `on_counter = function(player, target)`, `on_blockbreak = function(player, target)`, and projectile `on_hit = function(player, target, proj)`.
4. **`local Character = { ... }` Table** with readable grouped sections: `name`, `description`, `physics`, `rendering`, `animations`, `on_passive`, `skills`.
5. **Pre-Delivery Checklist:**
   - Every teleport ends with `player:SavePreviousState()` (or `proj:SavePreviousState()`).
   - Zero mutable state in module-level `local`s—only `character.CustomData[...]`, and zero mutable closure upvalues in projectile `trajectory` callbacks.
   - Every `on_customlogic` gates spawns/SFX on `character.CurrentActionFrame`.
   - Every custom `on_hit` / `projectile.on_hit` calls `ApplyHitForce` or `ApplyLaunchForce`.
   - Uses global prelude helpers (`Clamp`, `Lerp`, `SmoothStep`, `LerpPart`, `FacingDir`, `PlaySkillSfx`) cleanly without redefining them.
   - Unique `input_trigger` combinations (`Keys.*`) for every playable move, plus optional `skills.assist` with `input_trigger = 0`.
   - No `os`, `io`, `debug`, `require`, `coroutine`, `..` paths, or unbounded loops.
   - Ends with `return Character`.
