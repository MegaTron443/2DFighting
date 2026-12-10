local SFX = {
    -- Chrono Lunge (KeyRight)
    lunge_thrust       = { sound = "chronos_rapier_thrust",    pitch = 1.02, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },
    lunge_hit          = { sound = "chronos_rapier_hit",       pitch = 1.02, volume = 0.82, pitch_jitter = 0.06, volume_jitter = 0.05 },
    echo_strike        = { sound = "chronos_echo_strike",      pitch = 1.04, volume = 0.60, pitch_jitter = 0.06, volume_jitter = 0.05 },
    echo_hit           = { sound = "chronos_rapier_hit",       pitch = 1.04, volume = 0.65, pitch_jitter = 0.06, volume_jitter = 0.05 },

    -- Temporal Shift (KeyTop)
    overclock_on       = { sound = "chronos_overclock_on",     pitch = 1.02, volume = 0.85, pitch_jitter = 0.03, volume_jitter = 0.04 },
    overclock_off      = { sound = "chronos_overclock_off",    pitch = 0.94, volume = 0.78, pitch_jitter = 0.03, volume_jitter = 0.04 },
    shift_locked       = { sound = "ui_locked",                pitch = 0.95, volume = 0.65, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Stasis Riposte (KeyLeft)
    parry_stance       = { sound = "chronos_stasis_stance",    pitch = 1.00, volume = 0.78, pitch_jitter = 0.03, volume_jitter = 0.04 },
    timestop_trigger   = { sound = "time_stop",                pitch = 0.96, volume = 0.96, pitch_jitter = 0.02, volume_jitter = 0.03, duck_world = 0.05, duck_frames = 14, duck_recovery = 0.65 },
    timestop_chime     = { sound = "time_tick",                pitch = 0.92, volume = 0.88, pitch_jitter = 0.03, volume_jitter = 0.04 },
    timestop_resume    = { sound = "chronos_time_resume",      pitch = 1.00, volume = 0.82, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Phase Cross (KeyBottom)
    phase_dash         = { sound = "chronos_phase_dash",       pitch = 1.02, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    phase_hit          = { sound = "chronos_rapier_hit",       pitch = 0.96, volume = 0.78, pitch_jitter = 0.05, volume_jitter = 0.05 },
    fracture_pop       = { sound = "time_tick",                pitch = 0.98, volume = 0.70, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Rift Rewind (KeyTop + KeyRight)
    rift_slash         = { sound = "chronos_rift_slash",       pitch = 0.98, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    rift_tear          = { sound = "chronos_rift_tear",        pitch = 0.96, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.04 },
    rift_recall        = { sound = "cosmic_recall",            pitch = 1.04, volume = 0.92, pitch_jitter = 0.02, volume_jitter = 0.04 },

    -- Maximum Overclock (KeyTop + KeyBottom + KeyRight)
    max_charge         = { sound = "chronos_overclock_charge", pitch = 0.98, volume = 0.85, pitch_jitter = 0.02, volume_jitter = 0.04 },
    max_burst          = { sound = "time_stop",                pitch = 1.02, volume = 0.94, pitch_jitter = 0.02, volume_jitter = 0.04, duck_world = 0.08, duck_frames = 12, duck_recovery = 0.55 },
    max_chime          = { sound = "prism_chime",              pitch = 1.04, volume = 0.84, pitch_jitter = 0.02, volume_jitter = 0.04 },
    tired_crash        = { sound = "chronos_burnout",          pitch = 0.92, volume = 0.86, pitch_jitter = 0.03, volume_jitter = 0.04 },
    tired_recover      = { sound = "combat_heal",              pitch = 1.02, volume = 0.75, pitch_jitter = 0.02, volume_jitter = 0.04 },
}

local function PlaySkillSfx(player, entry, overrides)
    if entry == nil then return end
    local payload = {
        sound         = entry.sound,
        pitch         = entry.pitch         or 1.0,
        volume        = entry.volume        or 0.85,
        pitch_jitter  = entry.pitch_jitter  or 0.04,
        volume_jitter = entry.volume_jitter or 0.05,
    }
    if entry.duck_world ~= nil then
        payload.duck_world    = entry.duck_world
        payload.duck_frames   = entry.duck_frames
        payload.duck_recovery = entry.duck_recovery
    end
    if overrides ~= nil then
        for k, v in pairs(overrides) do
            payload[k] = v
        end
    end
    PlaySound(player, payload)
end

local ARMOR_WHITE = { 245, 247, 250 }
local NEON_PINK   = { 255, 59, 154 }
local HOT_PINK    = { 255, 102, 184 }
local TIRED_ROSE  = { 175, 150, 165 }
local STASIS_TINT = { 195, 165, 205 }

local STATE_NORMAL        = 0
local STATE_OVERCLOCK     = 1
local STATE_MAX_OVERCLOCK = 2
local STATE_TIRED         = 3

local OVERCLOCK_HP_DRAIN_PER_SEC = 4.5
local OVERCLOCK_VULN_MULT        = 0.45
local MAX_OVERCLOCK_DURATION     = 6.0
local MAX_OVERCLOCK_VULN_MULT    = 0.35
local TIRED_DURATION             = 4.5
local TIRED_VULN_MULT            = 0.55

local TIMESTOP_DURATION          = 3.0

local RIFT_DURATION              = 6.5
local RIFT_RECAST_READY_CD       = 0.35
local RIFT_WHIFF_CD_NORMAL       = 4.5
local RIFT_WHIFF_CD_OC           = 2.8
local RIFT_WHIFF_CD_TIRED        = 6.0
local RIFT_RECAST_CD_NORMAL      = 15.0
local RIFT_RECAST_CD_OC          = 11.5
local RIFT_RECAST_CD_TIRED       = 18.0

local ECHO_DELAY_1               = 0.14
local ECHO_DELAY_2               = 0.28

local FRACTURE_TICKS             = 3
local FRACTURE_FIRST_DELAY       = 0.34
local FRACTURE_INTERVAL          = 0.24
local FRACTURE_TICK_DMG          = 5
local FRACTURE_TICK_STUN         = 0.22

local function Clamp(v, lo, hi)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
end

local function Lerp(a, b, t)
    return a + (b - a) * Clamp(t, 0.0, 1.0)
end

local function SmoothStep(t)
    t = Clamp(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)
end

local function LerpPart(character, name, x0, y0, r0, x1, y1, r1, t)
    local s = SmoothStep(t)
    character:SetPartOffset(name, Lerp(x0, x1, s), Lerp(y0, y1, s), Lerp(r0, r1, s))
end

local function AnchorRapier(character)
    character:SetPartOffset("rapier", 0.88, 0.28, -56.0)
end

local function FacingDir(player)
    return player.FacingRight and 1 or -1
end

local function SyncStateStats(character, state)
    local isFast = (state == STATE_OVERCLOCK or state == STATE_MAX_OVERCLOCK)
    local isTired = (state == STATE_TIRED)

    if state == STATE_MAX_OVERCLOCK then
        character.WalkSpeedPct = 0.50
        character.JumpForcePct = -0.70
    elseif isFast then
        character.WalkSpeedPct = 0.50
        character.JumpForcePct = -0.68
    elseif isTired then
        character.WalkSpeedPct = 0.13
        character.JumpForcePct = -0.48
    else
        character.WalkSpeedPct = 0.25
        character.JumpForcePct = -0.68
    end

    local skills = character.Skills
    if skills == nil then return end

    local sLunge = skills["chrono_lunge"]
    if sLunge ~= nil then
        if isFast then
            sLunge.StartupFrames  = 3
            sLunge.ActiveFrames   = 4
            sLunge.RecoveryFrames = 5
            sLunge.CooldownTime   = 0.28
        elseif isTired then
            sLunge.StartupFrames  = 9
            sLunge.ActiveFrames   = 4
            sLunge.RecoveryFrames = 15
            sLunge.CooldownTime   = 0.80
        else
            sLunge.StartupFrames  = 6
            sLunge.ActiveFrames   = 4
            sLunge.RecoveryFrames = 10
            sLunge.CooldownTime   = 0.56
        end
    end

    local sCounter = skills["stasis_riposte"]
    if sCounter ~= nil then
        if isFast then
            sCounter.StartupFrames  = 1
            sCounter.ActiveFrames   = 14
            sCounter.RecoveryFrames = 8
            sCounter.CooldownTime   = 2.6
        elseif isTired then
            sCounter.StartupFrames  = 4
            sCounter.ActiveFrames   = 10
            sCounter.RecoveryFrames = 20
            sCounter.CooldownTime   = 5.5
        else
            sCounter.StartupFrames  = 2
            sCounter.ActiveFrames   = 14
            sCounter.RecoveryFrames = 14
            sCounter.CooldownTime   = 4.2
        end
    end

    local sCross = skills["phase_cross"]
    if sCross ~= nil then
        if isFast then
            sCross.StartupFrames  = 3
            sCross.ActiveFrames   = 6
            sCross.RecoveryFrames = 6
            sCross.CooldownTime   = 1.2
        elseif isTired then
            sCross.StartupFrames  = 9
            sCross.ActiveFrames   = 6
            sCross.RecoveryFrames = 16
            sCross.CooldownTime   = 3.2
        else
            sCross.StartupFrames  = 6
            sCross.ActiveFrames   = 6
            sCross.RecoveryFrames = 11
            sCross.CooldownTime   = 2.4
        end
    end

    local sRift = skills["rift_rewind"]
    if sRift ~= nil then
        if isFast then
            sRift.StartupFrames  = 4
            sRift.ActiveFrames   = 5
            sRift.RecoveryFrames = 7
            sRift.CooldownTime   = RIFT_RECAST_CD_OC
        elseif isTired then
            sRift.StartupFrames  = 12
            sRift.ActiveFrames   = 5
            sRift.RecoveryFrames = 18
            sRift.CooldownTime   = RIFT_RECAST_CD_TIRED
        else
            sRift.StartupFrames  = 8
            sRift.ActiveFrames   = 5
            sRift.RecoveryFrames = 13
            sRift.CooldownTime   = RIFT_RECAST_CD_NORMAL
        end
    end
end

local function PushEchoSlot(player, character, echoType, delay)
    local cursor = math.floor(character.CustomData["echo_cursor"] or 0) % 4
    local prefix = "echo_" .. cursor .. "_"
    character.CustomData[prefix .. "active"] = 1.0
    character.CustomData[prefix .. "timer"]  = delay
    character.CustomData[prefix .. "type"]   = echoType
    character.CustomData[prefix .. "x"]      = player.PosX
    character.CustomData[prefix .. "y"]      = player.PosY
    character.CustomData[prefix .. "dir"]    = FacingDir(player)
    character.CustomData["echo_cursor"]     = (cursor + 1) % 4
end

local function QueueEchoes(player, character, echoType)
    if (character.CustomData["state"] or STATE_NORMAL) ~= STATE_MAX_OVERCLOCK then
        return
    end
    PushEchoSlot(player, character, echoType, ECHO_DELAY_1)
    PushEchoSlot(player, character, echoType, ECHO_DELAY_2)
end

local function TriggerEchoStrike(player, character, echoType, ex, ey, dir)
    local sw = PhysicsEngine.LogicalWidth
    local sh = PhysicsEngine.LogicalHeight
    local curDir = FacingDir(player)

    local cx = ex
    local cy = ey
    local wp = 0.10
    local hp = 0.08
    local dmg = 5
    local stun = 0.24
    local kb = 0.08
    local vfxShader = "chronos_lunge_cone"
    local customOnHit = nil

    if echoType == 1 then
        cx = ex + dir * 116.5
        cy = ey - 4.0
        wp = 0.108
        hp = 0.070
        dmg = 5
        stun = 0.24
        kb = 0.09
        vfxShader = "chronos_lunge_cone"
    elseif echoType == 2 then
        cx = ex - dir * 4.0
        cy = ey
        wp = 0.115
        hp = 0.133
        dmg = 4
        stun = 0.24
        kb = 0.05
        vfxShader = "chronos_phase_dash"
        customOnHit = function(owner, target, proj)
            ApplyHitForce(owner, target, 4, 0.24, 0.05)
            PlaySkillSfx(owner, SFX.echo_hit)
            local ch = owner.CurrentCharacter
            if ch ~= nil then
                local existing = ch.CustomData["fracture_ticks"] or 0
                if existing > 0 then
                    ch.CustomData["fracture_ticks"] = math.min(4, existing + 1)
                else
                    ch.CustomData["fracture_ticks"] = 1
                    ch.CustomData["fracture_timer"] = 0.28
                end
            end
            SpawnVFX(owner, {
                preset          = "SlashArc",
                spawn_at_target = true,
                scale           = 0.72,
                rotation        = -32,
                color           = HOT_PINK
            })
        end
    elseif echoType == 3 then
        cx = ex + dir * 78.0
        cy = ey - 22.0
        wp = 0.095
        hp = 0.224
        dmg = 8
        stun = 0.36
        kb = 0.12
        vfxShader = nil
    end

    local offXPct = ((cx - player.PosX) / sw) * curDir
    local offYPct = (cy - player.PosY) / sh

    local proj = CreateProjectile(player, {
        x_offset_pct   = offXPct,
        y_offset_pct   = offYPct,
        speed_x_pct    = 0.0,
        speed_y_pct    = 0.0,
        width_pct      = wp,
        height_pct     = hp,
        damage         = dmg,
        hitStun        = stun,
        knockback_pct  = kb,
        attack_height  = "mid",
        lifetime       = 0.06,
        destroy_on_hit = true,
        color          = HOT_PINK,
        on_hit         = customOnHit
    })
    if proj ~= nil then
        proj.FacingRight = (dir > 0)
    end

    PlaySkillSfx(player, SFX.echo_strike)

    -- Converging temporal rays pulling inward into the exact echo hitbox center
    local convergeScale = (echoType == 3) and 0.86 or ((echoType == 2) and 0.80 or 0.72)
    SpawnVFX(player, {
        preset       = "Shockwave",
        shader       = "chronos_delayed_converge",
        x_offset_pct = offXPct,
        y_offset_pct = offYPct,
        scale        = convergeScale,
        lifetime     = 0.24,
        color        = HOT_PINK
    })

    if echoType == 1 and dir == curDir then
        SpawnVFX(player, {
            preset       = "Shockwave",
            shader       = vfxShader,
            x_offset_pct = offXPct,
            y_offset_pct = offYPct,
            scale        = 0.62,
            lifetime     = 0.18,
            color        = HOT_PINK
        })
    elseif echoType == 2 then
        SpawnVFX(player, {
            preset       = "Shockwave",
            shader       = vfxShader,
            x_offset_pct = offXPct,
            y_offset_pct = offYPct,
            scale        = 0.72,
            lifetime     = 0.18,
            rotation     = -20,
            color        = HOT_PINK
        })
    elseif echoType == 3 and dir == curDir then
        SpawnVFX(player, {
            preset       = "SlashArc",
            x_offset_pct = offXPct,
            y_offset_pct = offYPct,
            scale        = 0.64,
            lifetime     = 0.20,
            color        = HOT_PINK
        })
    end
end

local Character = {
    name = "Chronos",
    description = [[
THE TEMPORAL RAPIER DUELIST
High-risk, high-reward glass-cannon fencer who bends her personal timeline across four states.

TEMPORAL STATES:
- Normal: Baseline speed, defense, and standard skill frame data.
- Overclocked (Top): 2x walk speed & halved startup/recovery/cooldowns, but drains HP and increases damage taken.
- Maximum Overclock (Top+Bottom+Right): Retains Overclock speed & echoes every skill 2 extra times as ghost hits before crashing into Tired.
- Tired: Heavy debuff crash after Maximum Overclock expires (slow, weakened defense, sluggish frames).

MOVE LIST:
- Chrono Lunge (Right): Long-range horizontal rapier poke.
- Temporal Shift (Top): Low-cooldown toggle between Normal and Overclocked.
- Stasis Riposte (Left): Parry stance that freezes attackers in a 3.0s unbreakable Time-Stop.
- Phase Cross (Bottom): High-speed pass-through dash inflicting delayed Temporal Fracture ticks.
- Rift Rewind (Top+Right): Spatial slash opening a pink Rift; recast to rewind HP, position, and state to the saved Timestamp.
- Maximum Overclock (Top+Bottom+Right): Overdrive state granting 2x phantom echoes on every skill before burnout.
]],

    physics = {
        width_pct      = 0.044,
        height_pct     = 0.195,
        walk_speed_pct = 0.25,
        jump_force_pct = -0.68,
        gravity_pct    = 1.44,
        friction       = 0.84
    },

    rendering = {
        body_color = ARMOR_WHITE,
        shader     = "chronos_armor",

        parts = {
            left_leg = {
                sprite_sheet = "Assets/Characters/chronos/Left_leg.png",
                shader       = "chronos_armor",
                z_order      = 1,
                x_offset_pct = -0.21,
                y_offset_pct = 0.33,
                width_pct    = 0.44,
                height_pct   = 0.34,
                rotation     = 7
            },
            right_leg = {
                sprite_sheet = "Assets/Characters/chronos/Right_leg.png",
                shader       = "chronos_armor",
                z_order      = 1,
                x_offset_pct = 0.21,
                y_offset_pct = 0.33,
                width_pct    = 0.44,
                height_pct   = 0.34,
                rotation     = -7
            },
            body = {
                sprite_sheet = "Assets/Characters/chronos/Body.png",
                shader       = "chronos_armor",
                z_order      = 2,
                x_offset_pct = 0.0,
                y_offset_pct = 0.04,
                width_pct    = 0.90,
                height_pct   = 0.50,
                rotation     = 3
            },
            head = {
                sprite_sheet = "Assets/Characters/chronos/Head.png",
                shader       = "chronos_armor",
                z_order      = 3,
                x_offset_pct = 0.02,
                y_offset_pct = -0.29,
                width_pct    = 0.60,
                height_pct   = 0.25,
                rotation     = 0
            },
            rapier = {
                sprite_sheet = "Assets/Characters/chronos/Rapier.png",
                shader       = "chronos_armor",
                z_order      = 4,
                is_socket    = true,
                x_offset_pct = 0.88,
                y_offset_pct = 0.28,
                width_pct    = 1.58,
                height_pct   = 0.62,
                rotation     = -56
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Chrono Lunge (rapier motion driven dynamically in on_customlogic for Overclock/Tired sync)
        Chronos_Lunge = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 10, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        },

        -- Temporal Shift
        Chronos_Shift = {
            keyframes = {
                { frame = 0, duration = 2, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 2, afterimage = true,  weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 4, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        },

        -- Stasis Riposte
        Chronos_Parry = {
            keyframes = {
                { frame = 0, duration = 2,  afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        },

        -- Phase Cross
        Chronos_Phase = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 6,  afterimage = true,  weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 11, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        },

        -- Rift Rewind
        Chronos_Rift = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 5,  afterimage = true,  weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 13, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        },

        -- Maximum Overclock
        Chronos_Overclock = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 6,  afterimage = true,  weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 },
                { frame = 0, duration = 10, afterimage = false, weapon_x = 0.0, weapon_y = 0.0, weapon_angle = 0 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["init"] == nil then
            character.CustomData["init"]                = 1.0
            character.CustomData["state"]               = STATE_NORMAL
            character.CustomData["prev_hp"]             = player.Health
            character.CustomData["drain_acc"]           = 0.0
            character.CustomData["vfx_acc"]             = 0.0
            character.CustomData["anim_t"]              = 0.0
            character.CustomData["oc_mix"]              = 0.0
            character.CustomData["max_oc_mix"]          = 0.0
            character.CustomData["tired_mix"]           = 0.0
            character.CustomData["flare"]               = 0.0
            character.CustomData["ts_glow"]             = 0.0
            character.CustomData["max_overclock_timer"] = 0.0
            character.CustomData["tired_timer"]         = 0.0
            character.CustomData["timestop_timer"]      = 0.0
            character.CustomData["ts_lock_x"]           = 0.0
            character.CustomData["ts_lock_y"]           = 0.0
            character.CustomData["ts_origin_x"]         = 0.5
            character.CustomData["ts_origin_y"]         = 0.5
            character.CustomData["ts_vfx_acc"]          = 0.0
            character.CustomData["fracture_ticks"]      = 0.0
            character.CustomData["fracture_timer"]      = 0.0
            character.CustomData["rift_active"]         = 0.0
            character.CustomData["rift_timer"]          = 0.0
            character.CustomData["rift_x"]              = player.PosX
            character.CustomData["rift_y"]              = player.PosY
            character.CustomData["rift_hp"]             = player.Health
            character.CustomData["rift_state"]          = STATE_NORMAL
            character.CustomData["rift_max_timer"]      = 0.0
            character.CustomData["rift_tired_timer"]    = 0.0
            character.CustomData["rift_recasting"]      = 0.0
            character.CustomData["max_oc_rejected"]     = 0.0
            character.CustomData["phase_crossed"]       = 0.0
            character.CustomData["echo_cursor"]         = 0.0
            for i = 0, 3 do
                character.CustomData["echo_" .. i .. "_active"] = 0.0
            end

            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("rapier",    "u_PartMode", 3.0)

            character:SetShaderFloat("u_OverclockMix",    0.0)
            character:SetShaderFloat("u_MaxOverclockMix", 0.0)
            character:SetShaderFloat("u_TiredMix",        0.0)
            character:SetShaderFloat("u_AttackIntensity", 0.0)
            character:SetShaderFloat("u_TimeStopGlow",    0.0)

            DisablePostFX("postfx_chronos_timestop")
        end

        local state = math.floor(character.CustomData["state"] or STATE_NORMAL)

        -- 1. Glass-cannon defense modifier (applied BEFORE Overclock HP drain)
        local prevHp = character.CustomData["prev_hp"] or player.Health
        if player.Health < prevHp then
            local delta = prevHp - player.Health
            local vuln = 0.0
            if state == STATE_OVERCLOCK then
                vuln = OVERCLOCK_VULN_MULT
            elseif state == STATE_MAX_OVERCLOCK then
                vuln = MAX_OVERCLOCK_VULN_MULT
            elseif state == STATE_TIRED then
                vuln = TIRED_VULN_MULT
            end

            if vuln > 0.0 then
                local extra = math.floor(delta * vuln + 0.5)
                if extra > 0 then
                    -- Respect non-lethal 1 HP chip damage floor
                    local minHp = (player.Health == 1 and delta <= 4) and 1 or 0
                    player.Health = math.max(minHp, player.Health - extra)
                end
            end
        end
        character.CustomData["prev_hp"] = player.Health

        -- 2. State timers, HP drain, and state visual feedback
        local vfxAcc = (character.CustomData["vfx_acc"] or 0.0) + dt

        if state == STATE_OVERCLOCK then
            local drainAcc = (character.CustomData["drain_acc"] or 0.0) + (OVERCLOCK_HP_DRAIN_PER_SEC * dt)
            if drainAcc >= 1.0 then
                local whole = math.floor(drainAcc)
                drainAcc = drainAcc - whole
                if player.IsAlive and player.Health > 1 then
                    player.Health = math.max(1, player.Health - whole)
                    character.CustomData["prev_hp"] = player.Health
                end
            end
            character.CustomData["drain_acc"] = drainAcc

            if vfxAcc >= 0.09 then
                vfxAcc = 0.0
                if math.abs(player.Velocity.X) > 15.0 or character.ActiveSkill ~= nil then
                    character:SpawnAfterimage(NEON_PINK[1], NEON_PINK[2], NEON_PINK[3])
                end
            end
        elseif state == STATE_MAX_OVERCLOCK then
            local maxT = (character.CustomData["max_overclock_timer"] or 0.0) - dt
            if vfxAcc >= 0.06 then
                vfxAcc = 0.0
                local parity = math.floor((maxT * 20.0)) % 2
                if parity == 0 then
                    character:SpawnAfterimage(HOT_PINK[1], HOT_PINK[2], HOT_PINK[3])
                else
                    character:SpawnAfterimage(ARMOR_WHITE[1], ARMOR_WHITE[2], ARMOR_WHITE[3])
                end
            end

            if maxT <= 0.0 then
                state = STATE_TIRED
                character.CustomData["state"] = STATE_TIRED
                character.CustomData["max_overclock_timer"] = 0.0
                character.CustomData["tired_timer"] = TIRED_DURATION
                PlaySkillSfx(player, SFX.tired_crash)
                SpawnVFX(player, { preset = "Dust", scale = 1.15, color = TIRED_ROSE })
                SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 1.05, lifetime = 0.28, color = TIRED_ROSE })
            else
                character.CustomData["max_overclock_timer"] = maxT
            end
        elseif state == STATE_TIRED then
            local tiredT = (character.CustomData["tired_timer"] or 0.0) - dt
            if vfxAcc >= 0.45 then
                vfxAcc = 0.0
                SpawnVFX(player, { preset = "Dust", scale = 0.72, lifetime = 0.22, color = TIRED_ROSE })
            end

            if tiredT <= 0.0 then
                state = STATE_NORMAL
                character.CustomData["state"] = STATE_NORMAL
                character.CustomData["tired_timer"] = 0.0
                PlaySkillSfx(player, SFX.tired_recover)
                SpawnVFX(player, { preset = "HealGlow", scale = 0.90, lifetime = 0.28, color = HOT_PINK })
            else
                character.CustomData["tired_timer"] = tiredT
            end
        else
            if vfxAcc > 0.5 then
                vfxAcc = 0.0
            end
        end
        character.CustomData["vfx_acc"] = vfxAcc

        -- 3. Always sync state modifiers deterministically (guarantees clean rollback)
        SyncStateStats(character, state)

        -- 4. Persistent 3.0s Time-Stop freeze enforcement + PostFX driver
        local opp = player.TargetOpponent
        local tsTimer = character.CustomData["timestop_timer"] or 0.0
        if tsTimer > 0.0 then
            tsTimer = math.max(0.0, tsTimer - dt)
            character.CustomData["timestop_timer"] = tsTimer

            if opp ~= nil and opp.IsAlive then
                if tsTimer > 0.0 then
                    if opp.HitstunTimer < tsTimer then
                        opp.HitstunTimer = tsTimer
                    end
                    local lockX = character.CustomData["ts_lock_x"] or opp.PosX
                    local lockY = character.CustomData["ts_lock_y"] or opp.PosY
                    opp.Position = NewVec2(lockX, lockY)
                    opp:SavePreviousState()
                    opp:SetVelocity(0, 0)
                    opp.IsAirStalled = true
                    if opp.CurrentCharacter ~= nil then
                        opp.CurrentCharacter.ActiveSkill = nil
                    end

                    local elapsedTs = TIMESTOP_DURATION - tsTimer
                    local waveRadius = Clamp(elapsedTs / 0.45, 0.05, 1.0) * 1.85
                    local fadeOut = (tsTimer < 0.35) and Clamp(tsTimer / 0.35, 0.0, 1.0) or 1.0
                    local origX = character.CustomData["ts_origin_x"] or 0.5
                    local origY = character.CustomData["ts_origin_y"] or 0.5
                    SetPostFXVec2("postfx_chronos_timestop", "u_Center", origX, origY)
                    SetPostFXFloat("postfx_chronos_timestop", "u_WaveRadius", waveRadius)
                    SetPostFXFloat("postfx_chronos_timestop", "u_Intensity", fadeOut)

                    local tsVfxAcc = (character.CustomData["ts_vfx_acc"] or 0.0) + dt
                    if tsVfxAcc >= 0.50 then
                        tsVfxAcc = 0.0
                        SpawnVFX(player, {
                            preset          = "Shockwave",
                            shader          = "chronos_stasis_wave",
                            spawn_at_target = true,
                            scale           = 0.72,
                            lifetime        = 0.24,
                            color           = STASIS_TINT
                        })
                    end
                    character.CustomData["ts_vfx_acc"] = tsVfxAcc
                else
                    opp.IsAirStalled = false
                    DisablePostFX("postfx_chronos_timestop")
                    PlaySkillSfx(player, SFX.timestop_resume)
                    TriggerGravityPinch(0.25, 4, 0.20, 0.5, 0.5)
                end
            else
                character.CustomData["timestop_timer"] = 0.0
                DisablePostFX("postfx_chronos_timestop")
            end
        end

        -- 5. Temporal Fracture delayed DoT ticks (Phase Cross)
        local fracTicks = math.floor(character.CustomData["fracture_ticks"] or 0)
        if fracTicks > 0 then
            if opp == nil or not opp.IsAlive then
                character.CustomData["fracture_ticks"] = 0.0
                character.CustomData["fracture_timer"] = 0.0
            else
                local fracTimer = (character.CustomData["fracture_timer"] or 0.0) - dt
                if fracTimer <= 0.0 then
                    fracTicks = fracTicks - 1
                    character.CustomData["fracture_ticks"] = fracTicks
                    character.CustomData["fracture_timer"] = (fracTicks > 0) and FRACTURE_INTERVAL or 0.0

                    ApplyHitForce(player, opp, FRACTURE_TICK_DMG, FRACTURE_TICK_STUN, 0.02)
                    PlaySkillSfx(player, SFX.fracture_pop, { pitch = 0.95 + (FRACTURE_TICKS - fracTicks) * 0.04 })
                    SpawnVFX(player, {
                        preset          = "Shockwave",
                        shader          = "chronos_delayed_converge",
                        spawn_at_target = true,
                        scale           = 0.78,
                        lifetime        = 0.24,
                        color           = NEON_PINK
                    })
                    SpawnVFX(player, {
                        preset          = "SlashArc",
                        spawn_at_target = true,
                        scale           = 0.62,
                        rotation        = -28 + (FRACTURE_TICKS - fracTicks) * 28,
                        lifetime        = 0.18,
                        color           = HOT_PINK
                    })
                else
                    character.CustomData["fracture_timer"] = fracTimer
                end
            end
        end

        -- 6. Rift Rewind anchor window expiry
        if (character.CustomData["rift_active"] or 0.0) > 0.5 then
            local riftTimer = (character.CustomData["rift_timer"] or 0.0) - dt
            if riftTimer <= 0.0 then
                character.CustomData["rift_active"] = 0.0
                character.CustomData["rift_timer"]  = 0.0
                local sRift = character.Skills["rift_rewind"]
                if sRift ~= nil and sRift.CurrentCooldown < 5.0 then
                    sRift.CurrentCooldown = 5.0
                end
            else
                character.CustomData["rift_timer"] = riftTimer
            end
        end

        -- 7. Maximum Overclock delayed echo strike queue
        for i = 0, 3 do
            local prefix = "echo_" .. i .. "_"
            if (character.CustomData[prefix .. "active"] or 0.0) > 0.5 then
                local eTimer = (character.CustomData[prefix .. "timer"] or 0.0) - dt
                if eTimer <= 0.0 then
                    character.CustomData[prefix .. "active"] = 0.0
                    character.CustomData[prefix .. "timer"]  = 0.0
                    local eType = math.floor(character.CustomData[prefix .. "type"] or 1)
                    local ex    = character.CustomData[prefix .. "x"] or player.PosX
                    local ey    = character.CustomData[prefix .. "y"] or player.PosY
                    local edir  = character.CustomData[prefix .. "dir"] or FacingDir(player)
                    TriggerEchoStrike(player, character, eType, ex, ey, edir)
                else
                    character.CustomData[prefix .. "timer"] = eTimer
                end
            end
        end

        -- 8. Smooth state shader uniform driving (chronos_armor.fs)
        local targetOc = (state == STATE_OVERCLOCK or state == STATE_MAX_OVERCLOCK) and 1.0 or 0.0
        local targetMax = (state == STATE_MAX_OVERCLOCK) and 1.0 or 0.0
        local targetTired = (state == STATE_TIRED) and 1.0 or 0.0
        local targetFlare = (character.ActiveSkill ~= nil) and ((state == STATE_MAX_OVERCLOCK) and 1.85 or 1.25) or 0.0
        local targetTsGlow = (tsTimer > 0.0) and 1.0 or 0.0

        local rate = math.min(1.0, dt * 12.0)
        local ocMix = Lerp(character.CustomData["oc_mix"] or 0.0, targetOc, rate)
        local maxMix = Lerp(character.CustomData["max_oc_mix"] or 0.0, targetMax, rate)
        local tiredMix = Lerp(character.CustomData["tired_mix"] or 0.0, targetTired, rate)
        local flareMix = Lerp(character.CustomData["flare"] or 0.0, targetFlare, rate)
        local tsGlowMix = Lerp(character.CustomData["ts_glow"] or 0.0, targetTsGlow, rate)

        character.CustomData["oc_mix"]     = ocMix
        character.CustomData["max_oc_mix"] = maxMix
        character.CustomData["tired_mix"]  = tiredMix
        character.CustomData["flare"]      = flareMix
        character.CustomData["ts_glow"]    = tsGlowMix

        character:SetShaderFloat("u_OverclockMix",    ocMix)
        character:SetShaderFloat("u_MaxOverclockMix", maxMix)
        character:SetShaderFloat("u_TiredMix",        tiredMix)
        character:SetShaderFloat("u_AttackIntensity", flareMix)
        character:SetShaderFloat("u_TimeStopGlow",    tsGlowMix)

        -- 9. Procedural fencer idle / walk / crouch / airborne / tired locomotion
        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        if character.ActiveSkill == nil then
            local isFast = (state == STATE_OVERCLOCK or state == STATE_MAX_OVERCLOCK)
            local isTired = (state == STATE_TIRED)
            local speedX = math.abs(player.Velocity.X)
            local isWalking = player.IsGrounded and speedX > 15.0

            if player.IsCrouching then
                character:SetPartOffset("body",      0.03,  0.09,  15.0)
                character:SetPartOffset("head",      0.06, -0.22,   4.0)
                character:SetPartOffset("left_leg", -0.25,  0.34,  22.0)
                character:SetPartOffset("right_leg", 0.25,  0.34, -22.0)
                character:SetPartOffset("rapier",    0.86,  0.33, -46.0)
            elseif not player.IsGrounded then
                local up = player.Velocity.Y < 0
                character:SetPartOffset("body",      up and -0.02 or 0.04, 0.02, up and -6.0 or 12.0)
                character:SetPartOffset("head",      0.03, -0.30, up and -4.0 or 6.0)
                character:SetPartOffset("left_leg", -0.22,  0.29,  24.0)
                character:SetPartOffset("right_leg", 0.20,  0.31, -18.0)
                character:SetPartOffset("rapier",    0.86,  0.26, up and -62.0 or -40.0)
            elseif isTired then
                local slumpBob = math.sin(animT * 2.2) * 0.010
                character:SetPartOffset("body",      0.04,  0.11 + slumpBob, 18.0)
                character:SetPartOffset("head",      0.08, -0.22 + slumpBob,  8.0)
                if isWalking then
                    local stride = math.sin(animT * 7.5)
                    character:SetPartOffset("left_leg", -0.19 - stride * 0.12, 0.34,  stride * 16.0)
                    character:SetPartOffset("right_leg", 0.19 + stride * 0.12, 0.34, -stride * 16.0)
                else
                    character:SetPartOffset("left_leg", -0.22, 0.34,  10.0)
                    character:SetPartOffset("right_leg", 0.22, 0.34, -10.0)
                end
                character:SetPartOffset("rapier", 0.76, 0.38 + slumpBob, 8.0)
            elseif isWalking then
                local freq = isFast and 18.5 or 13.0
                local stride = math.sin(animT * freq)
                local bob = math.abs(math.cos(animT * freq)) * 0.015
                local lean = isFast and 15.0 or 8.0
                character:SetPartOffset("body",      0.02,  0.04 - bob, lean)
                character:SetPartOffset("head",      0.05, -0.28 - bob, lean * 0.35)
                character:SetPartOffset("left_leg", -0.19 - stride * 0.19, 0.33,  stride * (isFast and 30.0 or 22.0))
                character:SetPartOffset("right_leg", 0.19 + stride * 0.19, 0.33, -stride * (isFast and 30.0 or 22.0))
                character:SetPartOffset("rapier",    0.89,  0.28 - bob * 0.6, (isFast and -47.0 or -54.0) + stride * 4.0)
            else
                local breathe = math.sin(animT * (isFast and 5.2 or 3.2)) * 0.010
                local lean = isFast and 9.0 or 3.0
                character:SetPartOffset("body",      0.00,  0.04 + breathe, lean)
                character:SetPartOffset("head",      0.02, -0.29 + breathe, 0.0)
                character:SetPartOffset("left_leg", -0.21,  0.33,  7.0)
                character:SetPartOffset("right_leg", 0.21,  0.33, -7.0)
                character:SetPartOffset("rapier",    0.88,  0.28 + breathe * 0.8, (isFast and -48.0 or -56.0) + math.sin(animT * 2.4) * 2.2)
            end
        end
    end,

    skills = {
        chrono_lunge = {
            input_trigger   = Keys.KeyRight,
            animation       = "Chronos_Lunge",
            damage          = 9,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 4,
            recovery_frames = 10,
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = 0.30, width_pct = 2.45, height_pct = 0.36 },
            hitStun         = 0.28,
            cooldown_time   = 0.56,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local skill = character.ActiveSkill
                if skill == nil then return end

                local su = skill.StartupFrames
                local actEnd = su + skill.ActiveFrames
                local rc = skill.RecoveryFrames

                if f <= su then
                    local t = f / math.max(1.0, su)
                    LerpPart(character, "body",       0.00,  0.04,   3.0, -0.05,  0.05, -10.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0, -0.02, -0.28,  -5.0, t)
                    LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.28,  0.34,  20.0, t)
                    LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.22,  0.34, -14.0, t)
                    LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.58,  0.27, -45.0, t)
                elseif f <= actEnd then
                    local t = (f - su) / math.max(1.0, skill.ActiveFrames)
                    LerpPart(character, "body",      -0.05,  0.05, -10.0,  0.09,  0.06,  20.0, t)
                    LerpPart(character, "head",      -0.02, -0.28,  -5.0,  0.12, -0.26,   8.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  20.0, -0.34,  0.34,  34.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.34, -14.0,  0.32,  0.34, -26.0, t)
                    LerpPart(character, "rapier",     0.58,  0.27, -45.0,  1.26,  0.24, -45.0, t)
                else
                    local t = (f - actEnd) / math.max(1.0, rc)
                    LerpPart(character, "body",       0.09,  0.06,  20.0,  0.00,  0.04,   3.0, t)
                    LerpPart(character, "head",       0.12, -0.26,   8.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.34,  0.34,  34.0, -0.21,  0.33,   7.0, t)
                    LerpPart(character, "right_leg",  0.32,  0.34, -26.0,  0.21,  0.33,  -7.0, t)
                    LerpPart(character, "rapier",     1.26,  0.24, -45.0,  0.88,  0.28, -56.0, t)
                end

                if f < su and player.IsGrounded then
                    player:Translate(FacingDir(player) * character.WalkSpeed * 0.45 * dt, 0)
                end

                if f == su then
                    PlaySkillSfx(player, SFX.lunge_thrust)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "chronos_lunge_cone",
                        x_offset_pct = 0.062,
                        y_offset_pct = -0.004,
                        scale        = 0.68,
                        lifetime     = 0.18,
                        color        = NEON_PINK
                    })
                    QueueEchoes(player, character, 1)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.13)
                PlaySkillSfx(attacker, SFX.lunge_hit)
                SpawnVFX(attacker, {
                    preset          = "HitSpark",
                    spawn_at_target = true,
                    scale           = 0.85,
                    color           = NEON_PINK
                })
                SetHitstop(2)
            end
        },

        temporal_shift = {
            input_trigger   = Keys.KeyTop,
            animation       = "Chronos_Shift",
            damage          = 0,
            attack_height   = "mid",
            startup_frames  = 2,
            active_frames   = 2,
            recovery_frames = 4,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.0,
            cooldown_time   = 0.65,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame

                if f <= 4 then
                    local t = f / 4.0
                    LerpPart(character, "body",       0.00,  0.04,   3.0, -0.02,  0.02,  -4.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.01, -0.31,  -2.0, t)
                    LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.23,  0.33,  12.0, t)
                    LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.23,  0.33, -12.0, t)
                    LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.76,  0.20, -88.0, t)
                else
                    local t = (f - 4) / 4.0
                    LerpPart(character, "body",      -0.02,  0.02,  -4.0,  0.00,  0.04,   3.0, t)
                    LerpPart(character, "head",       0.01, -0.31,  -2.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.23,  0.33,  12.0, -0.21,  0.33,   7.0, t)
                    LerpPart(character, "right_leg",  0.23,  0.33, -12.0,  0.21,  0.33,  -7.0, t)
                    LerpPart(character, "rapier",     0.76,  0.20, -88.0,  0.88,  0.28, -56.0, t)
                end

                if f ~= 2 then return end

                local st = math.floor(character.CustomData["state"] or STATE_NORMAL)
                if st == STATE_MAX_OVERCLOCK or st == STATE_TIRED then
                    PlaySkillSfx(player, SFX.shift_locked)
                    if character.ActiveSkill ~= nil then
                        character.ActiveSkill.CurrentCooldown = 0.15
                    end
                    return
                end

                if st == STATE_NORMAL then
                    character.CustomData["state"] = STATE_OVERCLOCK
                    SyncStateStats(character, STATE_OVERCLOCK)
                    PlaySkillSfx(player, SFX.overclock_on)
                    SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 0.92, lifetime = 0.24, color = NEON_PINK })
                    character:SpawnAfterimage(NEON_PINK[1], NEON_PINK[2], NEON_PINK[3])
                else
                    character.CustomData["state"] = STATE_NORMAL
                    character.CustomData["drain_acc"] = 0.0
                    SyncStateStats(character, STATE_NORMAL)
                    PlaySkillSfx(player, SFX.overclock_off)
                    SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 0.72, lifetime = 0.20, color = ARMOR_WHITE })
                end
            end
        },

        stasis_riposte = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Chronos_Parry",
            damage          = 0,
            attack_height   = "mid",
            startup_frames  = 2,
            active_frames   = 14,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = TIMESTOP_DURATION,
            cooldown_time   = 4.2,
            is_counter      = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local skill = character.ActiveSkill

                if skill ~= nil then
                    local su = skill.StartupFrames
                    local actEnd = su + skill.ActiveFrames
                    if f <= su then
                        local t = f / math.max(1.0, su)
                        LerpPart(character, "body",       0.00,  0.04,   3.0, -0.04,  0.04,   -8.0, t)
                        LerpPart(character, "head",       0.02, -0.29,   0.0, -0.01, -0.29,   -4.0, t)
                        LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.25,  0.34,   15.0, t)
                        LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.25,  0.34,  -15.0, t)
                        LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.72,  0.24, -104.0, t)
                    elseif f <= actEnd then
                        local pulse = math.sin(f * 0.4) * 0.004
                        character:SetPartOffset("body",      -0.04,  0.04 + pulse, -8.0)
                        character:SetPartOffset("head",      -0.01, -0.29 + pulse, -4.0)
                        character:SetPartOffset("left_leg",  -0.25,  0.34, 15.0)
                        character:SetPartOffset("right_leg",  0.25,  0.34,-15.0)
                        character:SetPartOffset("rapier",     0.72,  0.24 + pulse, -104.0)
                    else
                        local t = (f - actEnd) / math.max(1.0, skill.RecoveryFrames)
                        LerpPart(character, "body",      -0.04,  0.04,   -8.0,  0.00,  0.04,   3.0, t)
                        LerpPart(character, "head",      -0.01, -0.29,   -4.0,  0.02, -0.29,   0.0, t)
                        LerpPart(character, "left_leg",  -0.25,  0.34,   15.0, -0.21,  0.33,   7.0, t)
                        LerpPart(character, "right_leg",  0.25,  0.34,  -15.0,  0.21,  0.33,  -7.0, t)
                        LerpPart(character, "rapier",     0.72,  0.24, -104.0,  0.88,  0.28, -56.0, t)
                    end
                end

                if f == 1 then
                    PlaySkillSfx(player, SFX.parry_stance)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "chronos_stasis_wave",
                        x_offset_pct = 0.027,
                        y_offset_pct = -0.055,
                        scale        = 0.68,
                        lifetime     = 0.24,
                        color        = NEON_PINK
                    })
                end
            end,
            on_counter = function(defender, attacker)
                local cx = Clamp(defender.PosX / PhysicsEngine.LogicalWidth, 0.1, 0.9)
                local cy = Clamp(defender.PosY / PhysicsEngine.LogicalHeight, 0.1, 0.9)

                local ch = defender.CurrentCharacter
                if ch ~= nil then
                    ch.CustomData["timestop_timer"] = TIMESTOP_DURATION
                    ch.CustomData["ts_lock_x"]      = attacker.PosX
                    ch.CustomData["ts_lock_y"]      = attacker.PosY
                    ch.CustomData["ts_origin_x"]    = cx
                    ch.CustomData["ts_origin_y"]    = cy
                    ch.CustomData["ts_vfx_acc"]     = 0.0
                end

                attacker.HitstunTimer = TIMESTOP_DURATION
                attacker:SetVelocity(0, 0)
                attacker.IsAirStalled = true
                if attacker.CurrentCharacter ~= nil then
                    attacker.CurrentCharacter.ActiveSkill = nil
                end

                EnablePostFX("postfx_chronos_timestop", 10)
                SetPostFXVec2("postfx_chronos_timestop", "u_Center", cx, cy)
                SetPostFXFloat("postfx_chronos_timestop", "u_WaveRadius", 0.05)
                SetPostFXFloat("postfx_chronos_timestop", "u_Intensity", 1.0)

                PlaySkillSfx(defender, SFX.timestop_trigger)
                PlaySkillSfx(defender, SFX.timestop_chime)
                SetHitstop(8)
                TriggerScreenShake(10, 10, 12)
                TriggerImpactFrame(10, 2)
                TriggerGravityPinch(-0.55, 10, 0.40, cx, cy)
                TriggerPaletteShift(STASIS_TINT[1], STASIS_TINT[2], STASIS_TINT[3], 0.62, 170, 0.35)

                SpawnVFX(defender, {
                    preset          = "CounterFlash",
                    spawn_at_target = true,
                    scale           = 1.35,
                    color           = NEON_PINK
                })
                SpawnVFX(defender, {
                    preset       = "Shockwave",
                    shader       = "chronos_stasis_wave",
                    x_offset_pct = 0.0,
                    y_offset_pct = -0.02,
                    scale        = 1.65,
                    lifetime     = 0.40,
                    color        = NEON_PINK
                })
            end
        },

        phase_cross = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Chronos_Phase",
            damage          = 6,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 6,
            recovery_frames = 11,
            hitbox          = { x_offset_pct = -0.85, y_offset_pct = 0.16, width_pct = 2.60, height_pct = 0.68 },
            hitStun         = 0.28,
            cooldown_time   = 2.4,
            is_blockbreak   = false,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local skill = character.ActiveSkill
                if skill == nil then return end

                local f = character.CurrentActionFrame
                local dir = FacingDir(player)
                local su = skill.StartupFrames
                local actEnd = su + skill.ActiveFrames
                local rc = skill.RecoveryFrames

                if f <= su then
                    local t = f / math.max(1.0, su)
                    LerpPart(character, "body",       0.00,  0.04,   3.0, -0.05,  0.09, -10.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0, -0.02, -0.22,  -4.0, t)
                    LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.28,  0.34,  24.0, t)
                    LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.24,  0.34, -18.0, t)
                    LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.52,  0.30, -32.0, t)
                elseif f <= actEnd then
                    local t = (f - su) / math.max(1.0, skill.ActiveFrames)
                    LerpPart(character, "body",      -0.05,  0.09, -10.0,  0.11,  0.07,  26.0, t)
                    LerpPart(character, "head",      -0.02, -0.22,  -4.0,  0.14, -0.24,  10.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  24.0, -0.35,  0.34,  38.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34, -18.0,  0.32,  0.34, -30.0, t)
                    LerpPart(character, "rapier",     0.52,  0.30, -32.0,  1.12,  0.26, -45.0, t)
                else
                    local t = (f - actEnd) / math.max(1.0, rc)
                    LerpPart(character, "body",       0.11,  0.07,  26.0,  0.00,  0.04,   3.0, t)
                    LerpPart(character, "head",       0.14, -0.24,  10.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.35,  0.34,  38.0, -0.21,  0.33,   7.0, t)
                    LerpPart(character, "right_leg",  0.32,  0.34, -30.0,  0.21,  0.33,  -7.0, t)
                    LerpPart(character, "rapier",     1.12,  0.26, -45.0,  0.88,  0.28, -56.0, t)
                end

                if f == 0 then
                    character.CustomData["phase_crossed"] = 0.0
                end

                if f == su then
                    PlaySkillSfx(player, SFX.phase_dash)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "chronos_phase_dash",
                        x_offset_pct = -0.002,
                        y_offset_pct = 0.0,
                        scale        = 0.78,
                        lifetime     = 0.22,
                        color        = NEON_PINK
                    })
                    QueueEchoes(player, character, 2)
                end

                if f >= su and f < actEnd then
                    player:Translate(dir * PhysicsEngine.LogicalWidth * 0.90 * dt, 0)
                    if f % 2 == 0 then
                        character:SpawnAfterimage(NEON_PINK[1], NEON_PINK[2], NEON_PINK[3])
                    end

                    if (character.CustomData["phase_crossed"] or 0.0) < 0.5 then
                        local opp = player.TargetOpponent
                        if opp ~= nil and opp.CurrentCharacter ~= nil then
                            local maxDistX = (character.Width + opp.CurrentCharacter.Width) * 0.65
                            local ahead = (opp.PosX - player.PosX) * dir
                            if math.abs(player.PosX - opp.PosX) < maxDistX and ahead >= -15.0 and math.abs(player.PosY - opp.PosY) < character.Height * 0.90 then
                                character.CustomData["phase_crossed"] = 1.0
                                local margin = character.Width * 0.65 + opp.CurrentCharacter.Width * 0.65
                                local minX = PhysicsEngine.LeftBoundary + character.Width * 0.5
                                local maxX = PhysicsEngine.RightBoundary - character.Width * 0.5
                                local destX = Clamp(opp.PosX + dir * margin, minX, maxX)
                                player.Position = NewVec2(destX, player.PosY)
                                character:SpawnAfterimage(HOT_PINK[1], HOT_PINK[2], HOT_PINK[3])
                                SpawnVFX(player, { preset = "Shockwave", shader = "chronos_phase_dash", scale = 0.76, lifetime = 0.20, color = HOT_PINK })
                            end
                        end
                    end
                elseif f == actEnd then
                    player:SetVelocity(0, 0)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.05)
                PlaySkillSfx(attacker, SFX.phase_hit)

                local ch = attacker.CurrentCharacter
                if ch ~= nil then
                    ch.CustomData["fracture_ticks"] = FRACTURE_TICKS
                    ch.CustomData["fracture_timer"] = FRACTURE_FIRST_DELAY
                end

                SpawnVFX(attacker, {
                    preset          = "HitSpark",
                    spawn_at_target = true,
                    scale           = 0.95,
                    color           = NEON_PINK
                })
                SetHitstop(3)
            end
        },

        rift_rewind = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Chronos_Rift",
            damage          = 14,
            attack_height   = "mid",
            startup_frames  = 8,
            active_frames   = 5,
            recovery_frames = 13,
            hitbox          = { x_offset_pct = 0.35, y_offset_pct = -0.18, width_pct = 2.15, height_pct = 1.15 },
            hitStun         = 0.44,
            cooldown_time   = RIFT_RECAST_CD_NORMAL,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local skill = character.ActiveSkill
                if skill == nil then return end

                local f = character.CurrentActionFrame
                local st = math.floor(character.CustomData["state"] or STATE_NORMAL)
                local isFast = (st == STATE_OVERCLOCK or st == STATE_MAX_OVERCLOCK)
                local isTired = (st == STATE_TIRED)

                if f == 0 then
                    if (character.CustomData["rift_active"] or 0.0) > 0.5 then
                        character.CustomData["rift_recasting"] = 1.0
                        SetHitbox(skill, 0.0, 0.0, 0.0, 0.0)

                        SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 1.15, lifetime = 0.25, color = NEON_PINK })

                        local minX = PhysicsEngine.LeftBoundary + character.Width * 0.5
                        local maxX = PhysicsEngine.RightBoundary - character.Width * 0.5
                        local targetX = Clamp(character.CustomData["rift_x"] or player.PosX, minX, maxX)
                        local targetY = math.min(character.CustomData["rift_y"] or player.PosY, PhysicsEngine.GroundY)

                        player.Position = NewVec2(targetX, targetY)
                        player:SavePreviousState()
                        player:SetVelocity(0, 0)

                        local savedHp = math.floor(character.CustomData["rift_hp"] or player.Health)
                        player.Health = Clamp(savedHp, 1, player.MAX_HEALTH)
                        character.CustomData["prev_hp"] = player.Health

                        local savedState = math.floor(character.CustomData["rift_state"] or STATE_NORMAL)
                        character.CustomData["state"]               = savedState
                        character.CustomData["max_overclock_timer"] = character.CustomData["rift_max_timer"] or 0.0
                        character.CustomData["tired_timer"]         = character.CustomData["rift_tired_timer"] or 0.0
                        SyncStateStats(character, savedState)

                        player.InvulnerableTimer = math.max(player.InvulnerableTimer, 0.12)
                        character.CustomData["rift_active"] = 0.0
                        character.CustomData["rift_timer"]  = 0.0

                        local newFast = (savedState == STATE_OVERCLOCK or savedState == STATE_MAX_OVERCLOCK)
                        if savedState == STATE_TIRED then
                            skill.CurrentCooldown = RIFT_RECAST_CD_TIRED
                        elseif newFast then
                            skill.CurrentCooldown = RIFT_RECAST_CD_OC
                        else
                            skill.CurrentCooldown = RIFT_RECAST_CD_NORMAL
                        end

                        local rx = Clamp(targetX / PhysicsEngine.LogicalWidth, 0.1, 0.9)
                        local ry = Clamp(targetY / PhysicsEngine.LogicalHeight, 0.1, 0.9)
                        TriggerGravityPinch(0.38, 6, 0.25, rx, ry)
                        PlaySkillSfx(player, SFX.rift_recall)
                        SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 1.35, lifetime = 0.30, color = HOT_PINK })
                        SpawnVFX(player, { preset = "HealGlow", scale = 1.15, lifetime = 0.32, color = NEON_PINK })
                        character:SpawnAfterimage(HOT_PINK[1], HOT_PINK[2], HOT_PINK[3])
                    else
                        character.CustomData["rift_recasting"] = 0.0
                        SetHitbox(skill, 0.35, -0.18, 2.15, 1.15)
                    end
                end

                if (character.CustomData["rift_recasting"] or 0.0) > 0.5 then
                    character:SetPartOffset("body",      0.00,  0.02, -4.0)
                    character:SetPartOffset("head",      0.02, -0.31,  0.0)
                    character:SetPartOffset("left_leg", -0.22,  0.33, 12.0)
                    character:SetPartOffset("right_leg", 0.22,  0.33,-12.0)
                    character:SetPartOffset("rapier",    0.84,  0.26,-68.0)
                    if f >= 3 then
                        character.CustomData["rift_recasting"] = 0.0
                        skill.StartupFrames  = 0
                        skill.ActiveFrames   = 0
                        skill.RecoveryFrames = 4
                    end
                    return
                end

                local su = skill.StartupFrames
                local actEnd = su + skill.ActiveFrames
                local rc = skill.RecoveryFrames

                if f <= su then
                    local t = f / math.max(1.0, su)
                    LerpPart(character, "body",       0.00,  0.04,   3.0, -0.06,  0.01,  -14.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0, -0.03, -0.31,   -8.0, t)
                    LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.28,  0.34,   18.0, t)
                    LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.24,  0.34,  -14.0, t)
                    LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.58,  0.14, -120.0, t)
                elseif f <= actEnd then
                    local t = (f - su) / math.max(1.0, skill.ActiveFrames)
                    LerpPart(character, "body",      -0.06,  0.01,  -14.0, 0.09,  0.07,   22.0, t)
                    LerpPart(character, "head",      -0.03, -0.31,   -8.0, 0.12, -0.24,   10.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,   18.0,-0.34,  0.34,   30.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -14.0, 0.30,  0.34,  -26.0, t)
                    LerpPart(character, "rapier",     0.58,  0.14, -120.0, 1.02,  0.32,    6.0, t)
                else
                    local t = (f - actEnd) / math.max(1.0, rc)
                    LerpPart(character, "body",       0.09,  0.07,  22.0,  0.00,  0.04,   3.0, t)
                    LerpPart(character, "head",       0.12, -0.24,  10.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.34,  0.34,  30.0, -0.21,  0.33,   7.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.34, -26.0,  0.21,  0.33,  -7.0, t)
                    LerpPart(character, "rapier",     1.02,  0.32,   6.0,  0.88,  0.28, -56.0, t)
                end

                if f == su then
                    PlaySkillSfx(player, SFX.rift_slash)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        x_offset_pct = 0.041,
                        y_offset_pct = -0.020,
                        scale        = 0.68,
                        lifetime     = 0.24,
                        color        = NEON_PINK
                    })
                    QueueEchoes(player, character, 3)
                end

                local lastFrame = su + skill.ActiveFrames + skill.RecoveryFrames - 1
                if f == lastFrame and not character.HasHit and (character.CustomData["rift_active"] or 0.0) < 0.5 then
                    if isFast then
                        skill.CurrentCooldown = RIFT_WHIFF_CD_OC
                    elseif isTired then
                        skill.CurrentCooldown = RIFT_WHIFF_CD_TIRED
                    else
                        skill.CurrentCooldown = RIFT_WHIFF_CD_NORMAL
                    end
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.18)
                SetHitstop(5)
                TriggerScreenShake(7, 6, 8)
                PlaySkillSfx(attacker, SFX.rift_tear)
                SpawnVFX(attacker, {
                    preset          = "HeavyHitSpark",
                    spawn_at_target = true,
                    scale           = 1.15,
                    color           = NEON_PINK
                })

                local ch = attacker.CurrentCharacter
                if ch == nil then return end

                ch.CustomData["rift_active"]      = 1.0
                ch.CustomData["rift_timer"]       = RIFT_DURATION
                ch.CustomData["rift_x"]           = attacker.PosX
                ch.CustomData["rift_y"]           = attacker.PosY
                ch.CustomData["rift_hp"]          = attacker.Health
                ch.CustomData["rift_state"]       = ch.CustomData["state"] or STATE_NORMAL
                ch.CustomData["rift_max_timer"]   = ch.CustomData["max_overclock_timer"] or 0.0
                ch.CustomData["rift_tired_timer"] = ch.CustomData["tired_timer"] or 0.0

                skill.CurrentCooldown = RIFT_RECAST_READY_CD

                local riftProj = CreateProjectile(attacker, {
                    sprite_sheet       = "Assets/Characters/chronos/Rift.png",
                    shader             = "chronos_rift",
                    x_offset_pct       = 0.0,
                    y_offset_pct       = 0.0,
                    speed_x_pct        = 0.0,
                    speed_y_pct        = 0.0,
                    width_pct          = 0.075,
                    height_pct         = 0.175,
                    damage             = 0,
                    hitStun            = 0.0,
                    lifetime           = RIFT_DURATION,
                    destroy_on_hit     = false,
                    rotate_to_velocity = false,
                    color              = NEON_PINK,
                    trajectory         = function(proj, pDt)
                        local ownerCh = attacker.CurrentCharacter
                        if ownerCh == nil or (ownerCh.CustomData["rift_active"] or 0.0) < 0.5 then
                            proj:Destroy()
                        end
                    end
                })
                if riftProj ~= nil then
                    riftProj.HasHit = true
                end
            end
        },

        maximum_overclock = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation         = "Chronos_Overclock",
            damage            = 0,
            attack_height     = "mid",
            startup_frames    = 6,
            active_frames     = 6,
            recovery_frames   = 10,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 10,
            hitbox            = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun           = 0.0,
            cooldown_time     = 13.0,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                local st = math.floor(character.CustomData["state"] or STATE_NORMAL)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.04,   3.0, -0.02,  0.07,  -10.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.01, -0.26,   -8.0, t)
                    LerpPart(character, "left_leg",  -0.21,  0.33,   7.0, -0.26,  0.34,   16.0, t)
                    LerpPart(character, "right_leg",  0.21,  0.33,  -7.0,  0.26,  0.34,  -16.0, t)
                    LerpPart(character, "rapier",     0.88,  0.28, -56.0,  0.74,  0.22, -100.0, t)
                elseif f <= 12 then
                    local t = (f - 6) / 6.0
                    LerpPart(character, "body",      -0.02,  0.07,  -10.0, 0.02, -0.02,   10.0, t)
                    LerpPart(character, "head",       0.01, -0.26,   -8.0, 0.03, -0.32,   -4.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.34,   16.0,-0.28,  0.34,   22.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.34,  -16.0, 0.28,  0.34,  -22.0, t)
                    LerpPart(character, "rapier",     0.74,  0.22, -100.0, 0.78,  0.13, -135.0, t)
                else
                    local t = (f - 12) / 10.0
                    LerpPart(character, "body",       0.02, -0.02,   10.0, 0.00,  0.04,   3.0, t)
                    LerpPart(character, "head",       0.03, -0.32,   -4.0, 0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,   22.0,-0.21,  0.33,   7.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34,  -22.0, 0.21,  0.33,  -7.0, t)
                    LerpPart(character, "rapier",     0.78,  0.13, -135.0, 0.88,  0.28, -56.0, t)
                end

                if f == 1 then
                    if st == STATE_MAX_OVERCLOCK or st == STATE_TIRED then
                        character.CustomData["max_oc_rejected"] = 1.0
                        PlaySkillSfx(player, SFX.shift_locked)
                        if character.ActiveSkill ~= nil then
                            character.ActiveSkill.CurrentCooldown = 0.2
                        end
                    else
                        character.CustomData["max_oc_rejected"] = 0.0
                        PlaySkillSfx(player, SFX.max_charge)
                        SpawnVFX(player, { preset = "HealGlow", scale = 1.25, lifetime = 0.24, color = HOT_PINK })
                    end
                    return
                end

                if f == 6 and (character.CustomData["max_oc_rejected"] or 0.0) < 0.5 then
                    character.CustomData["state"]               = STATE_MAX_OVERCLOCK
                    character.CustomData["max_overclock_timer"] = MAX_OVERCLOCK_DURATION
                    character.CustomData["drain_acc"]           = 0.0
                    SyncStateStats(character, STATE_MAX_OVERCLOCK)

                    PlaySkillSfx(player, SFX.max_burst)
                    PlaySkillSfx(player, SFX.max_chime)
                    TriggerScreenShake(10, 10, 12)
                    TriggerImpactFrame(4, 1)
                    TriggerPaletteShift(NEON_PINK[1], NEON_PINK[2], NEON_PINK[3], 0.48, 12, 0.35)

                    SpawnVFX(player, { preset = "Shockwave", shader = "chronos_stasis_wave", scale = 1.65, lifetime = 0.34, color = NEON_PINK })
                    SpawnVFX(player, { preset = "CounterFlash", scale = 1.25, lifetime = 0.28, color = ARMOR_WHITE })
                    character:SpawnAfterimage(HOT_PINK[1], HOT_PINK[2], HOT_PINK[3])
                end
            end
        }
    }
}

return Character
