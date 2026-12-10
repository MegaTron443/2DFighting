local SFX = {
    -- Quick Jab (KeyTop)
    jab_swing          = { sound = "brawler_jab_whoosh",      pitch = 1.03, volume = 0.72, pitch_jitter = 0.06, volume_jitter = 0.05 },
    jab_hit            = { sound = "brawler_jab_hit",         pitch = 1.02, volume = 0.82, pitch_jitter = 0.06, volume_jitter = 0.05 },

    -- Low Sweep (KeyBottom)
    sweep_swing        = { sound = "brawler_sweep_whoosh",    pitch = 0.96, volume = 0.78, pitch_jitter = 0.05, volume_jitter = 0.05 },
    sweep_hit          = { sound = "brawler_medium_hit",      pitch = 0.95, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Iron Parry (KeyLeft)
    parry_stance       = { sound = "parry_stance",            pitch = 0.94, volume = 0.75, pitch_jitter = 0.03, volume_jitter = 0.05 },
    parry_counter      = { sound = "combat_counter",          pitch = 0.92, volume = 0.94, pitch_jitter = 0.03, volume_jitter = 0.04 },
    parry_heal         = { sound = "combat_heal",             pitch = 1.02, volume = 0.72, pitch_jitter = 0.02, volume_jitter = 0.04 },

    -- Kinetic Blast (KeyRight)
    blast_fire         = { sound = "brawler_kinetic_blast",   pitch = 1.00, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    blast_overdrive    = { sound = "brawler_overdrive_blast", pitch = 0.95, volume = 0.92, pitch_jitter = 0.06, volume_jitter = 0.06 },
    blast_hit          = { sound = "brawler_thermal_burst",   pitch = 0.98, volume = 0.82, pitch_jitter = 0.06, volume_jitter = 0.06 },

    -- Guard Crush Slam (KeyTop + KeyBottom)
    crush_charge       = { sound = "brawler_gauntlet_charge", pitch = 0.94, volume = 0.82, pitch_jitter = 0.03, volume_jitter = 0.05 },
    crush_impact       = { sound = "heavy_slam",              pitch = 0.92, volume = 0.96, pitch_jitter = 0.06, volume_jitter = 0.06 },
    crush_hit          = { sound = "brawler_heavy_hit",       pitch = 0.93, volume = 0.94, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Rising Uppercut (KeyTop + KeyRight)
    uppercut_launch    = { sound = "brawler_uppercut_whoosh", pitch = 1.00, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    uppercut_hit       = { sound = "brawler_heavy_hit",       pitch = 0.96, volume = 0.92, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Meteor Dive (KeyTop + KeyBottom + KeyRight)
    meteor_leap        = { sound = "brawler_meteor_leap",     pitch = 0.98, volume = 0.85, pitch_jitter = 0.04, volume_jitter = 0.05 },
    meteor_slam        = { sound = "brawler_meteor_impact",   pitch = 0.90, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06 },
    meteor_hit         = { sound = "brawler_heavy_hit",       pitch = 0.88, volume = 0.96, pitch_jitter = 0.03, volume_jitter = 0.04 },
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
    if overrides ~= nil then
        for k, v in pairs(overrides) do
            payload[k] = v
        end
    end
    PlaySound(player, payload)
end

local MAX_GAUNTLET_HEAT          = 100.0
local HEAT_DECAY_PER_SEC         = 5.5
local OVERDRIVE_THRESHOLD        = 50.0

local JAB_LUNGE_SPEED_MULT       = 0.90
local JAB_KNOCKBACK_PCT          = 0.11

local SWEEP_KNOCKBACK_PCT        = 0.22

local PARRY_HEAL_AMOUNT          = 10
local PARRY_COUNTER_DAMAGE       = 26
local PARRY_COUNTER_STUN         = 0.95
local PARRY_KNOCKBACK_PCT        = 0.30

local GUARD_CRUSH_LUNGE_MULT     = 1.40
local GUARD_CRUSH_BASE_DAMAGE    = 24
local GUARD_CRUSH_BREAK_DAMAGE   = 34
local GUARD_CRUSH_BREAK_STUN     = 1.15
local GUARD_CRUSH_KNOCKBACK_PCT  = 0.32

local UPPERCUT_LAUNCH_FRAME      = 4
local UPPERCUT_SELF_SPEED_X_MULT = 0.65
local UPPERCUT_SELF_JUMP_Y_MULT  = 1.05
local UPPERCUT_TARGET_LAUNCH_X   = 0.08
local UPPERCUT_TARGET_LAUNCH_Y   = -0.78

local METEOR_LEAP_VEL_Y_PCT      = -0.68
local METEOR_DIVE_VEL_X_PCT      = 0.74
local METEOR_DIVE_VEL_Y_PCT      = 1.28
local METEOR_IMPACT_DAMAGE       = 34
local METEOR_BREAK_DAMAGE        = 44
local METEOR_BREAK_STUN          = 1.25
local METEOR_BREAK_KNOCKBACK_PCT = 0.36

local function Clamp(v, lo, hi)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
end

local function Lerp(a, b, t)
    return a + (b - a) * Clamp(t, 0.0, 1.0)
end

local function SmoothStep(t)
    local c = Clamp(t, 0.0, 1.0)
    return c * c * (3.0 - 2.0 * c)
end

local function LerpPart(character, partName, x0, y0, r0, x1, y1, r1, t)
    local u = SmoothStep(t)
    character:SetPartOffset(partName, Lerp(x0, x1, u), Lerp(y0, y1, u), Lerp(r0, r1, u))
end

local function AddGauntletHeat(character, amount)
    local heat = Clamp((character.CustomData["heat"] or 0.0) + amount, 0.0, MAX_GAUNTLET_HEAT)
    character.CustomData["heat"] = heat
    return heat
end

local function GetHeatBonusDamage(character, baseDamage)
    local heat = character.CustomData["heat"] or 0.0
    local bonusMult = 1.0 + (heat / MAX_GAUNTLET_HEAT) * 0.25
    return math.floor(baseDamage * bonusMult), heat
end

local function ComputeTargetLiquidColor(t)
    if t < 0.5 then
        local u = t / 0.5
        return 255.0, 185.0 - (75.0 * u), 65.0 - (40.0 * u)
    else
        local u = (t - 0.5) / 0.5
        return 255.0, 110.0 - (84.0 * u), 25.0 - (9.0 * u)
    end
end

local function UpdateGauntletVisuals(character, dt)
    local heat = character.CustomData["heat"] or 0.0
    local targetRatio = Clamp(heat / MAX_GAUNTLET_HEAT, 0.0, 1.0)

    local lerpT = math.min(1.0, (dt or 0.016) * 6.5)
    local curRatio = character.CustomData["vis_heat"] or 0.0
    curRatio = curRatio + (targetRatio - curRatio) * lerpT
    character.CustomData["vis_heat"] = curRatio

    local tr, tg, tb = ComputeTargetLiquidColor(curRatio)
    local lr = character.CustomData["liq_r"] or 255.0
    local lg = character.CustomData["liq_g"] or 185.0
    local lb = character.CustomData["liq_b"] or 65.0

    lr = lr + (tr - lr) * lerpT
    lg = lg + (tg - lg) * lerpT
    lb = lb + (tb - lb) * lerpT

    character.CustomData["liq_r"] = lr
    character.CustomData["liq_g"] = lg
    character.CustomData["liq_b"] = lb

    local gr = math.floor(lr)
    local gg = math.floor(lg)
    local gb = math.floor(lb)

    character:SetShaderFloat("u_HeatRatio", curRatio)
    character:SetPartShaderColor("head",           "u_GlowColor", gr, gg, gb)
    character:SetPartShaderColor("body",           "u_GlowColor", gr, gg, gb)
    character:SetPartShaderColor("left_gauntlet",  "u_GlowColor", gr, gg, gb)
    character:SetPartShaderColor("right_gauntlet", "u_GlowColor", gr, gg, gb)
end

local Character = {
    name = "Brawler",
    description = [[
GAUNTLET RUSHDOWN / OVERDRIVE PUGILIST
Relentless close-quarters brawler wielding twin kinetic gauntlets that superheat as he lands blows.

PASSIVE (Kinetic Overdrive):
Landing strikes builds Gauntlet Heat (up to 100), boosting heavy-move damage by up to +25%, empowering Kinetic Blast at 50+ Heat, and igniting his gauntlets.

MOVE LIST:
- Quick Jab (Top): Fast 3-frame close-range straight with micro-step pressure.
- Low Sweep (Bottom): Sweeping low kick that trips standing opponents.
- Iron Parry (Left): Gauntlet guard stance that deflects incoming hits, heals 10 HP, and counters hard.
- Kinetic Blast (Right): Fires a compressed mid-range gauntlet shock-orb (Overcharged at 50+ Heat).
- Guard Crush Slam (Top+Bottom): Armored two-handed overhead smash that shatters blocks.
- Rising Uppercut (Top+Right): Rising gauntlet uppercut launching both fighters skyward (cancellable into Meteor Dive on hit).
- Meteor Dive (Top+Bottom+Right): Armored skyward leap and steep downward gauntlet meteor plunge.
]],

    physics = {
        width_pct      = 0.052,
        height_pct     = 0.20,
        walk_speed_pct = 0.27,
        jump_force_pct = -0.68,
        gravity_pct    = 1.45,
        friction       = 0.85
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 185, 52, 48 },
        shader       = "brawler_overdrive",

        parts = {
            left_gauntlet = {
                sprite_sheet    = "Assets/Characters/brawler/Left_gauntlet.png",
                shader          = "brawler_overdrive",
                z_order         = 1,
                x_offset_pct    = -0.34,
                y_offset_pct    = 0.02,
                width_pct       = 0.60,
                height_pct      = 0.28,
                rotation        = -52,
                color           = { 150, 158, 172 },
                secondary_color = { 54, 58, 68 },
                glow_color      = { 255, 165, 45 }
            },
            left_leg = {
                sprite_sheet    = "Assets/Characters/brawler/Left_leg.png",
                shader          = "brawler_overdrive",
                z_order         = 2,
                x_offset_pct    = -0.22,
                y_offset_pct    = 0.34,
                width_pct       = 0.34,
                height_pct      = 0.32,
                rotation        = 12,
                color           = { 48, 52, 66 },
                secondary_color = { 22, 24, 32 },
                glow_color      = { 210, 65, 55 }
            },
            right_leg = {
                sprite_sheet    = "Assets/Characters/brawler/Right_leg.png",
                shader          = "brawler_overdrive",
                z_order         = 3,
                x_offset_pct    = 0.22,
                y_offset_pct    = 0.34,
                width_pct       = 0.34,
                height_pct      = 0.32,
                rotation        = -12,
                color           = { 48, 52, 66 },
                secondary_color = { 22, 24, 32 },
                glow_color      = { 210, 65, 55 }
            },
            body = {
                sprite_sheet    = "Assets/Characters/brawler/Body.png",
                shader          = "brawler_overdrive",
                z_order         = 4,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.02,
                width_pct       = 0.82,
                height_pct      = 0.44,
                rotation        = 6,
                color           = { 185, 52, 48 },
                secondary_color = { 75, 22, 26 },
                glow_color      = { 255, 185, 70 }
            },
            head = {
                sprite_sheet    = "Assets/Characters/brawler/Head.png",
                shader          = "brawler_overdrive",
                z_order         = 5,
                x_offset_pct    = 0.04,
                y_offset_pct    = -0.27,
                width_pct       = 0.56,
                height_pct      = 0.21,
                rotation        = 0,
                color           = { 228, 174, 134 },
                secondary_color = { 168, 114, 82 },
                glow_color      = { 220, 48, 48 }
            },
            right_gauntlet = {
                sprite_sheet    = "Assets/Characters/brawler/Right_gauntlet.png",
                shader          = "brawler_overdrive",
                z_order         = 6,
                is_socket       = true,
                visible         = true,
                x_offset_pct    = 0.34,
                y_offset_pct    = 0.06,
                width_pct       = 0.64,
                height_pct      = 0.30,
                rotation        = -45,
                color           = { 165, 174, 188 },
                secondary_color = { 58, 62, 74 },
                glow_color      = { 255, 165, 45 }
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 8.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 12.0 },

        -- Fast straight punch (additive to right_gauntlet -45 deg horizontal punch axis)
        Brawler_Jab = {
            keyframes = {
                { frame = 0, duration = 3, afterimage = false, weapon_x = -0.20, weapon_y =  0.03, weapon_angle = -14 },
                { frame = 0, duration = 3, afterimage = true,  weapon_x =  0.66, weapon_y = -0.02, weapon_angle =   2 },
                { frame = 0, duration = 6, afterimage = false, weapon_x =  0.14, weapon_y =  0.02, weapon_angle = -10 }
            }
        },

        -- Concussive palm/fist thrust for Kinetic Blast
        Brawler_Blast = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.28, weapon_y =  0.02, weapon_angle = -22 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.54, weapon_y = -0.02, weapon_angle =   0 },
                { frame = 0, duration = 11, afterimage = false, weapon_x =  0.16, weapon_y =  0.02, weapon_angle = -12 }
            }
        },

        -- Low crouching leg sweep (gauntlets brace low while lead leg sweeps)
        Brawler_Sweep = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.14, weapon_y = 0.12, weapon_angle = -18 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = -0.24, weapon_y = 0.16, weapon_angle = -28 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.06, weapon_y = 0.10, weapon_angle = -14 }
            }
        },

        -- Defensive cross-gauntlet guard
        Brawler_Parry = {
            keyframes = {
                { frame = 0, duration = 2,  afterimage = false, weapon_x = -0.12, weapon_y = -0.08, weapon_angle = -42 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = -0.04, weapon_y = -0.12, weapon_angle = -54 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.02, weapon_y = -0.02, weapon_angle = -22 }
            }
        },

        -- Two-handed overhead gauntlet slam
        Brawler_Crush = {
            keyframes = {
                { frame = 0, duration = 11, afterimage = false, weapon_x = -0.22, weapon_y = -0.36, weapon_angle = -68 },
                { frame = 0, duration = 5,  afterimage = true,  weapon_x =  0.54, weapon_y =  0.16, weapon_angle =  58 },
                { frame = 0, duration = 14, afterimage = false, weapon_x =  0.22, weapon_y =  0.12, weapon_angle =  28 }
            }
        },

        -- Shoryuken rising uppercut
        Brawler_Uppercut = {
            keyframes = {
                { frame = 0, duration = 5,  afterimage = false, weapon_x = -0.04, weapon_y =  0.20, weapon_angle =  26 },
                { frame = 0, duration = 8,  afterimage = true,  weapon_x =  0.28, weapon_y = -0.38, weapon_angle = -88 },
                { frame = 0, duration = 14, afterimage = false, weapon_x =  0.14, weapon_y = -0.14, weapon_angle = -42 }
            }
        },

        -- Aerial meteor plunge
        Brawler_Meteor = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.04, weapon_y = -0.34, weapon_angle = -72 },
                { frame = 0, duration = 10, afterimage = true,  weapon_x =  0.44, weapon_y =  0.28, weapon_angle =  62 },
                { frame = 0, duration = 18, afterimage = false, weapon_x =  0.18, weapon_y =  0.10, weapon_angle =  18 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0
            character:SetPartShaderFloat("left_gauntlet",  "u_PartMode", 2.0)
            character:SetPartShaderFloat("right_gauntlet", "u_PartMode", 2.0)
            character:SetPartShaderFloat("left_leg",       "u_PartMode", 3.0)
            character:SetPartShaderFloat("right_leg",      "u_PartMode", 3.0)
            character:SetPartShaderFloat("body",           "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",           "u_PartMode", 1.0)
        end

        -- Drive hyper-armor flash uniform directly from engine state
        local targetArmor = character.IsHyperArmorActive and 1.0 or 0.0
        local curArmor = character.CustomData["armor_flash"] or 0.0
        curArmor = curArmor + (targetArmor - curArmor) * math.min(1.0, dt * 24.0)
        character.CustomData["armor_flash"] = curArmor
        character:SetShaderFloat("u_ArmorFlash", curArmor)

        -- Drive attack flare uniform
        local targetFlare = (character.ActiveSkill ~= nil) and 1.45 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 14.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        -- Decay Gauntlet Heat gradually out of combat
        local heat = character.CustomData["heat"] or 0.0
        if heat > 0.0 then
            heat = math.max(0.0, heat - HEAT_DECAY_PER_SEC * dt)
            character.CustomData["heat"] = heat
        end
        UpdateGauntletVisuals(character, dt)

        -- Procedural idle / walk / crouch / airborne boxer locomotion
        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        local bob = math.sin(animT * 5.6)
        local bounce = math.abs(bob) * 0.016
        local swayX = math.cos(animT * 2.8) * 0.012
        local speedX = math.abs(player.Velocity.X)
        local isWalking = player.IsGrounded and speedX > 15.0

        if character.ActiveSkill == nil then
            if player.IsCrouching then
                character:SetPartOffset("body",           0.03,  0.07,  17.0)
                character:SetPartOffset("head",           0.07, -0.22,   3.0)
                character:SetPartOffset("left_leg",      -0.27,  0.34,  24.0)
                character:SetPartOffset("right_leg",      0.27,  0.34, -24.0)
                character:SetPartOffset("left_gauntlet", -0.24,  0.07, -46.0)
                character:SetPartOffset("right_gauntlet", 0.30,  0.09, -62.0)
            elseif not player.IsGrounded then
                local airU = SmoothStep((player.Velocity.Y + 420.0) / 840.0)
                LerpPart(character, "body",          0.02,  0.00,  4.0,  0.03,  0.03,  16.0, airU)
                LerpPart(character, "head",          0.04, -0.28, -4.0,  0.06, -0.25,   6.0, airU)
                LerpPart(character, "left_leg",     -0.22,  0.29, 32.0, -0.26,  0.33,  18.0, airU)
                LerpPart(character, "right_leg",     0.14,  0.26,-36.0,  0.22,  0.32, -16.0, airU)
                LerpPart(character, "left_gauntlet",-0.30, -0.02,-58.0, -0.34,  0.02, -40.0, airU)
                LerpPart(character, "right_gauntlet",0.32,  0.02,-72.0,  0.34,  0.07, -52.0, airU)
            elseif isWalking then
                local stride = math.sin(animT * 15.0)
                local walkBob = math.abs(math.cos(animT * 15.0)) * 0.018
                character:SetPartOffset("body",           0.02,  0.02 - walkBob, 12.0 + stride * 3.0)
                character:SetPartOffset("head",           0.06, -0.26 - walkBob,  2.0)
                character:SetPartOffset("left_leg",      -0.18 - stride * 0.20, 0.33 - math.max(0.0, -stride) * 0.04,  stride * 28.0)
                character:SetPartOffset("right_leg",      0.18 + stride * 0.20, 0.33 - math.max(0.0,  stride) * 0.04, -stride * 28.0)
                character:SetPartOffset("left_gauntlet", -0.30 + stride * 0.14, 0.02 - walkBob, -48.0 - stride * 20.0)
                character:SetPartOffset("right_gauntlet", 0.34 - stride * 0.14, 0.05 - walkBob, -62.0 + stride * 20.0)
            else
                local guardPump = math.sin(animT * 5.6) * 0.022
                character:SetPartOffset("body",           swayX,        0.02 - bounce,        6.0 + bob * 2.2)
                character:SetPartOffset("head",           0.04 + swayX, -0.27 - bounce * 1.1, -bob * 1.5)
                character:SetPartOffset("left_leg",      -0.22,         0.34,                 12.0)
                character:SetPartOffset("right_leg",      0.22,         0.34,                -12.0)
                character:SetPartOffset("left_gauntlet", -0.34 + swayX, 0.01 + guardPump,   -52.0 + bob * 6.0)
                character:SetPartOffset("right_gauntlet", 0.34 + swayX, 0.04 - guardPump,   -64.0 - bob * 6.0)
            end
        end
    end,

    skills = {
        quick_jab = {
            input_trigger   = Keys.KeyTop,
            animation       = "Brawler_Jab",
            damage          = 10,
            attack_height   = "mid",
            startup_frames  = 3,
            active_frames   = 3,
            recovery_frames = 6,
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = 0.34, width_pct = 1.05, height_pct = 0.34 },
            hitStun         = 0.24,
            cooldown_time   = 0.34,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)

                -- Smooth twist torso & left guard pullback into snapping right straight
                if f <= 2 then
                    local t = f / 2.0
                    LerpPart(character, "body",          0.00,  0.02,   6.0, -0.03,  0.02,  -4.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.02, -0.27,  -4.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.28,  0.00, -36.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.34,  12.0, -0.25,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",     0.22,  0.34, -12.0,  0.24,  0.34, -14.0, t)
                elseif f <= 5 then
                    local t = (f - 2) / 3.0
                    LerpPart(character, "body",         -0.03,  0.02,  -4.0,  0.06,  0.02,  16.0, t)
                    LerpPart(character, "head",          0.02, -0.27,  -4.0,  0.09, -0.26,   4.0, t)
                    LerpPart(character, "left_gauntlet",-0.28,  0.00, -36.0, -0.46,  0.06, -12.0, t)
                    LerpPart(character, "left_leg",     -0.25,  0.34,  18.0, -0.30,  0.34,  24.0, t)
                    LerpPart(character, "right_leg",     0.24,  0.34, -14.0,  0.28,  0.34, -20.0, t)
                else
                    local t = (f - 5) / 7.0
                    LerpPart(character, "body",          0.06,  0.02,  16.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.09, -0.26,   4.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet",-0.46,  0.06, -12.0, -0.34,  0.02, -52.0, t)
                    LerpPart(character, "left_leg",     -0.30,  0.34,  24.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",     0.28,  0.34, -20.0,  0.22,  0.34, -12.0, t)
                end

                if f >= 2 and f <= 4 and player.IsGrounded then
                    player:Translate(dir * character.WalkSpeed * JAB_LUNGE_SPEED_MULT * dt, 0)
                end
                if f == 3 then
                    PlaySkillSfx(player, SFX.jab_swing)
                    SpawnVFX(player, { preset = "HitSpark", shader = "brawler_punch_burst", x_offset_pct = 0.055, y_offset_pct = 0.0, scale = 0.78, lifetime = 0.16, color = { 255, 175, 55 } })
                end
            end,
            on_hit = function(attacker, defender, skill)
                AddGauntletHeat(attacker.CurrentCharacter, 12.0)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, JAB_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.jab_hit)
                SpawnVFX(attacker, { preset = "HitSpark", spawn_at_target = true, scale = 0.80, color = { 255, 175, 55 } })
                SetHitstop(2)
                TriggerScreenShake(3, 2, 4)
            end
        },

        low_sweep = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Brawler_Sweep",
            damage          = 18,
            attack_height   = "low",
            startup_frames  = 7,
            active_frames   = 4,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.70, y_offset_pct = 0.62, width_pct = 1.20, height_pct = 0.32 },
            hitStun         = 0.45,
            cooldown_time   = 1.1,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",           0.00,  0.02,   6.0, -0.03,  0.08,  10.0, t)
                    LerpPart(character, "head",           0.04, -0.27,   0.0,  0.01, -0.21,  -2.0, t)
                    LerpPart(character, "left_leg",      -0.22,  0.34,  12.0, -0.26,  0.34,  22.0, t)
                    LerpPart(character, "right_leg",      0.22,  0.34, -12.0,  0.14,  0.33,  12.0, t)
                    LerpPart(character, "left_gauntlet", -0.34,  0.02, -52.0, -0.34,  0.09, -22.0, t)
                elseif f <= 10 then
                    local t = (f - 6) / 4.0
                    LerpPart(character, "body",          -0.03,  0.08,  10.0, -0.05,  0.10, -14.0, t)
                    LerpPart(character, "head",           0.01, -0.21,  -2.0, -0.03, -0.19,  -8.0, t)
                    LerpPart(character, "left_leg",      -0.26,  0.34,  22.0, -0.30,  0.34,  28.0, t)
                    LerpPart(character, "right_leg",      0.14,  0.33,  12.0,  0.58,  0.35, -76.0, t)
                    LerpPart(character, "left_gauntlet", -0.34,  0.09, -22.0, -0.44,  0.07, -10.0, t)
                else
                    local t = (f - 10) / 13.0
                    LerpPart(character, "body",          -0.05,  0.10, -14.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          -0.03, -0.19,  -8.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_leg",      -0.30,  0.34,  28.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",      0.58,  0.35, -76.0,  0.22,  0.34, -12.0, t)
                    LerpPart(character, "left_gauntlet", -0.44,  0.07, -10.0, -0.34,  0.02, -52.0, t)
                end

                if f == 7 then
                    PlaySkillSfx(player, SFX.sweep_swing)
                    SpawnVFX(player, { preset = "Dust", x_offset_pct = 0.06, scale = 0.90 })
                    SpawnVFX(player, { preset = "Shockwave", shader = "brawler_sweep_arc", x_offset_pct = 0.045, y_offset_pct = 0.055, scale = 0.88, lifetime = 0.22, color = { 255, 165, 50 } })
                end
            end,
            on_hit = function(attacker, defender, skill)
                AddGauntletHeat(attacker.CurrentCharacter, 16.0)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, SWEEP_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.sweep_hit)
                SpawnVFX(attacker, { preset = "HitSpark", spawn_at_target = true, scale = 0.95, color = { 255, 165, 50 } })
                SetHitstop(3)
                TriggerScreenShake(5, 3, 6)
            end
        },

        iron_parry = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Brawler_Parry",
            damage          = 0,
            startup_frames  = 2,
            active_frames   = 12,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.75,
            cooldown_time   = 2.4,
            is_counter      = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                if f <= 13 then
                    local t = SmoothStep(f / 3.0)
                    LerpPart(character, "body",          0.00,  0.02,   6.0, -0.02,  0.04,  -6.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.01, -0.25,  -2.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.08, -0.08, -82.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.34,  12.0, -0.25,  0.34,  16.0, t)
                    LerpPart(character, "right_leg",     0.22,  0.34, -12.0,  0.25,  0.34, -16.0, t)
                else
                    local t = (f - 13) / 13.0
                    LerpPart(character, "body",         -0.02,  0.04,  -6.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.01, -0.25,  -2.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet",-0.08, -0.08, -82.0, -0.34,  0.02, -52.0, t)
                    LerpPart(character, "left_leg",     -0.25,  0.34,  16.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",     0.25,  0.34, -16.0,  0.22,  0.34, -12.0, t)
                end
                if f == 2 then
                    PlaySkillSfx(player, SFX.parry_stance)
                    SpawnVFX(player, { preset = "BlockSpark", shader = "brawler_parry_shield", x_offset_pct = 0.03, scale = 1.15, lifetime = 0.26, color = { 255, 185, 65 } })
                end
            end,
            on_counter = function(defender, attacker)
                AddGauntletHeat(defender.CurrentCharacter, 30.0)
                defender.Health = math.min(defender.MAX_HEALTH, defender.Health + PARRY_HEAL_AMOUNT)

                ApplyHitForce(defender, attacker, PARRY_COUNTER_DAMAGE, PARRY_COUNTER_STUN, PARRY_KNOCKBACK_PCT)
                PlaySkillSfx(defender, SFX.parry_counter)
                PlaySkillSfx(defender, SFX.parry_heal)

                SpawnVFX(defender, { preset = "Shockwave", shader = "brawler_punch_burst", x_offset_pct = 0.05, scale = 1.25, lifetime = 0.24, color = { 255, 200, 75 } })
                SpawnVFX(defender, { preset = "CounterFlash", spawn_at_target = true, scale = 1.2, color = { 255, 195, 70 } })
                SpawnVFX(defender, { preset = "HealGlow", scale = 1.0, color = { 255, 210, 80 } })
                SetHitstop(7)
                TriggerImpactFrame(4, 1)
                TriggerScreenShake(10, 8, 12)
            end
        },

        plasma_shot = {
            input_trigger   = Keys.KeyRight,
            animation       = "Brawler_Blast",
            damage          = 0,
            attack_height   = "mid",
            startup_frames  = 7,
            active_frames   = 4,
            recovery_frames = 11,
            hitStun         = 0.35,
            cooldown_time   = 1.4,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",          0.00,  0.02,   6.0, -0.04,  0.03,  -8.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.02, -0.27,  -4.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.26, -0.02, -62.0, t)
                elseif f <= 10 then
                    local t = (f - 6) / 4.0
                    LerpPart(character, "body",         -0.04,  0.03,  -8.0,  0.06,  0.03,  18.0, t)
                    LerpPart(character, "head",          0.02, -0.27,  -4.0,  0.09, -0.26,   4.0, t)
                    LerpPart(character, "left_gauntlet",-0.26, -0.02, -62.0,  0.26,  0.02, -45.0, t)
                else
                    local t = (f - 10) / 12.0
                    LerpPart(character, "body",          0.06,  0.03,  18.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.09, -0.26,   4.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet", 0.26,  0.02, -45.0, -0.34,  0.02, -52.0, t)
                end

                if f == 7 then
                    local heat = character.CustomData["heat"] or 0.0
                    local isOverdrive = heat >= OVERDRIVE_THRESHOLD

                    if isOverdrive then
                        PlaySkillSfx(player, SFX.blast_overdrive)
                        SpawnVFX(player, { preset = "Shockwave", shader = "brawler_punch_burst", x_offset_pct = 0.06, scale = 1.05, lifetime = 0.22, color = { 255, 130, 35 } })
                        TriggerScreenShake(5, 3, 6)
                    else
                        PlaySkillSfx(player, SFX.blast_fire)
                        SpawnVFX(player, { preset = "HitSpark", shader = "brawler_punch_burst", x_offset_pct = 0.06, scale = 0.90, lifetime = 0.18, color = { 255, 155, 45 } })
                    end

                    local projDmg = isOverdrive and 18 or 14
                    local projKb  = isOverdrive and 0.22 or 0.16

                    CreateProjectile(player, {
                        shader        = "brawler_kinetic_orb",
                        scroll_speed  = isOverdrive and 2.2 or 1.4,
                        x_offset_pct  = 0.06,
                        y_offset_pct  = -0.01,
                        speed_x_pct   = isOverdrive and 0.62 or 0.52,
                        width_pct     = isOverdrive and 0.062 or 0.048,
                        height_pct    = isOverdrive and 0.078 or 0.062,
                        damage        = projDmg,
                        hitStun       = isOverdrive and 0.40 or 0.34,
                        knockback_pct = projKb,
                        lifetime      = 2.0,
                        color         = isOverdrive and { 255, 105, 30 } or { 255, 140, 40 },
                        on_hit        = function(owner, hit_player, proj)
                            AddGauntletHeat(owner.CurrentCharacter, 15.0)
                            ApplyHitForce(owner, hit_player, projDmg, isOverdrive and 0.40 or 0.34, projKb)
                            PlaySkillSfx(owner, SFX.blast_hit, { pitch = isOverdrive and 0.92 or 1.00 })
                            SpawnVFX(owner, {
                                preset          = "Explosion",
                                spawn_at_target = true,
                                scale           = isOverdrive and 1.05 or 0.85,
                                color           = isOverdrive and { 255, 110, 30 } or { 255, 145, 40 }
                            })
                            SetHitstop(isOverdrive and 4 or 3)
                        end
                    })
                end
            end
        },

        guard_crush = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom,
            animation         = "Brawler_Crush",
            damage            = GUARD_CRUSH_BASE_DAMAGE,
            attack_height     = "overhead",
            startup_frames    = 12,
            active_frames     = 5,
            recovery_frames   = 15,
            is_hyperframes    = true,
            hyper_start_frame = 3,
            hyper_frames      = 13,
            hitbox            = { x_offset_pct = 0.65, y_offset_pct = 0.16, width_pct = 1.45, height_pct = 0.78 },
            hitStun           = 0.70,
            cooldown_time     = 3.8,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)

                if f <= 11 then
                    local t = f / 11.0
                    LerpPart(character, "body",          0.00,  0.02,   6.0, -0.03, -0.02, -14.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.00, -0.30,  -8.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.18, -0.36,-112.0, t)
                elseif f <= 16 then
                    local t = (f - 11) / 5.0
                    LerpPart(character, "body",         -0.03, -0.02, -14.0,  0.07,  0.07,  24.0, t)
                    LerpPart(character, "head",          0.00, -0.30,  -8.0,  0.10, -0.22,  10.0, t)
                    LerpPart(character, "left_gauntlet",-0.18, -0.36,-112.0,  0.48,  0.16,  14.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.34,  12.0, -0.28,  0.34,  26.0, t)
                    LerpPart(character, "right_leg",     0.22,  0.34, -12.0,  0.28,  0.34, -22.0, t)
                else
                    local t = (f - 16) / 16.0
                    LerpPart(character, "body",          0.07,  0.07,  24.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.10, -0.22,  10.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet", 0.48,  0.16,  14.0, -0.34,  0.02, -52.0, t)
                    LerpPart(character, "left_leg",     -0.28,  0.34,  26.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",     0.28,  0.34, -22.0,  0.22,  0.34, -12.0, t)
                end

                if f == 1 then
                    PlaySkillSfx(player, SFX.crush_charge)
                elseif f >= 9 and f <= 13 and player.IsGrounded then
                    player:Translate(dir * character.WalkSpeed * GUARD_CRUSH_LUNGE_MULT * dt, 0)
                    character:SpawnAfterimage(255, 150, 45)
                elseif f == 12 then
                    PlaySkillSfx(player, SFX.crush_impact)
                    SpawnVFX(player, { preset = "Shockwave", shader = "brawler_ground_slam", x_offset_pct = 0.055, y_offset_pct = 0.045, scale = 1.05, lifetime = 0.28, color = { 255, 155, 45 } })
                end
            end,
            on_hit = function(attacker, defender, skill)
                local ch = attacker.CurrentCharacter
                AddGauntletHeat(ch, 25.0)
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                local hot = heat >= OVERDRIVE_THRESHOLD

                ApplyHitForce(attacker, defender, dmg, skill.HitStun, GUARD_CRUSH_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.crush_hit, {
                    pitch  = hot and 0.88 or 0.96,
                    volume = hot and 0.98 or 0.90
                })
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = hot and 1.30 or 1.15, color = { 255, 165, 45 } })
                SetHitstop(hot and 7 or 6)
                TriggerScreenShake(hot and 12 or 10, 8, 10)
            end,
            on_blockbreak = function(attacker, defender)
                AddGauntletHeat(attacker.CurrentCharacter, 35.0)
                ApplyHitForce(attacker, defender, GUARD_CRUSH_BREAK_DAMAGE, GUARD_CRUSH_BREAK_STUN, GUARD_CRUSH_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.crush_impact, { pitch = 0.85 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.25, color = { 255, 120, 35 } })
                SetHitstop(8)
                TriggerScreenShake(14, 10, 14)
            end
        },

                rising_uppercut = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Brawler_Uppercut",
            damage          = 21,
            attack_height   = "overhead",
            startup_frames  = 5,
            active_frames   = 8,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.60, y_offset_pct = -0.35, width_pct = 1.00, height_pct = 1.05 },
            hitStun         = 0.85,
            cooldown_time   = 2.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local frame = character.CurrentActionFrame
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)

                if frame <= 4 then
                    local t = frame / 4.0
                    LerpPart(character, "body",          0.00,  0.02,   6.0,  0.02,  0.07,  16.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.05, -0.22,   2.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.24,  0.12, -26.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.34,  12.0, -0.26,  0.34,  22.0, t)
                    LerpPart(character, "right_leg",     0.22,  0.34, -12.0,  0.26,  0.34, -22.0, t)
                elseif frame <= 13 then
                    local t = (frame - 4) / 9.0
                    LerpPart(character, "body",          0.02,  0.07,  16.0,  0.03, -0.04, -10.0, t)
                    LerpPart(character, "head",          0.05, -0.22,   2.0,  0.05, -0.32,  -8.0, t)
                    LerpPart(character, "left_gauntlet",-0.24,  0.12, -26.0, -0.36,  0.14,  10.0, t)
                    LerpPart(character, "left_leg",     -0.26,  0.34,  22.0, -0.20,  0.31,  26.0, t)
                    LerpPart(character, "right_leg",     0.26,  0.34, -22.0,  0.16,  0.22, -48.0, t)
                    if frame % 2 == 0 then
                        character:SpawnAfterimage(255, 145, 42)
                    end
                else
                    local t = (frame - 13) / 14.0
                    LerpPart(character, "body",          0.03, -0.04, -10.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.05, -0.32,  -8.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet",-0.36,  0.14,  10.0, -0.34,  0.02, -52.0, t)
                    LerpPart(character, "left_leg",     -0.20,  0.31,  26.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",     0.16,  0.22, -48.0,  0.22,  0.34, -12.0, t)
                end

                if frame == UPPERCUT_LAUNCH_FRAME then
                    player.IsGrounded = false
                    player:SetVelocity(dir * character.WalkSpeed * UPPERCUT_SELF_SPEED_X_MULT, character.JumpForce * UPPERCUT_SELF_JUMP_Y_MULT)
                    character:SpawnAfterimage(255, 140, 40)
                    PlaySkillSfx(player, SFX.uppercut_launch)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        shader       = "brawler_uppercut_arc",
                        x_offset_pct = 0.04,
                        y_offset_pct = -0.06,
                        scale        = 0.95,
                        lifetime     = 0.26,
                        color        = { 255, 165, 45 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                local ch = attacker.CurrentCharacter
                AddGauntletHeat(ch, 20.0)
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                local hot = heat >= OVERDRIVE_THRESHOLD

                ApplyLaunchForce(attacker, defender, dmg, skill.HitStun, UPPERCUT_TARGET_LAUNCH_X, UPPERCUT_TARGET_LAUNCH_Y)
                PlaySkillSfx(attacker, SFX.uppercut_hit, { pitch = hot and 0.92 or 1.02 })
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = hot and 1.30 or 1.15, color = { 255, 175, 50 } })
                SetHitstop(hot and 7 or 6)
                TriggerScreenShake(8, 12, 10)
            end
        },


        meteor_dive = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation         = "Brawler_Meteor",
            damage            = METEOR_IMPACT_DAMAGE,
            attack_height     = "overhead",
            startup_frames    = 8,
            active_frames     = 10,
            recovery_frames   = 18,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 16,
            hitbox            = { x_offset_pct = 0.55, y_offset_pct = 0.12, width_pct = 1.45, height_pct = 0.85 },
            hitStun           = 0.90,
            cooldown_time     = 7.5,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)

                if f <= 7 then
                    local t = f / 7.0
                    LerpPart(character, "body",          0.00,  0.02,   6.0, -0.03, -0.02, -14.0, t)
                    LerpPart(character, "head",          0.04, -0.27,   0.0,  0.00, -0.30,  -8.0, t)
                    LerpPart(character, "left_gauntlet",-0.34,  0.02, -52.0, -0.14, -0.34,-116.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.34,  12.0, -0.22,  0.29,  28.0, t)
                    LerpPart(character, "right_leg",     0.22,  0.34, -12.0,  0.18,  0.25, -36.0, t)
                elseif f <= 17 then
                    local t = (f - 7) / 10.0
                    LerpPart(character, "body",         -0.03, -0.02, -14.0,  0.07,  0.07,  28.0, t)
                    LerpPart(character, "head",          0.00, -0.30,  -8.0,  0.10, -0.22,  12.0, t)
                    LerpPart(character, "left_gauntlet",-0.14, -0.34,-116.0,  0.44,  0.26,  16.0, t)
                    LerpPart(character, "left_leg",     -0.22,  0.29,  28.0, -0.30,  0.32,  34.0, t)
                    LerpPart(character, "right_leg",     0.18,  0.25, -36.0,  0.24,  0.32, -26.0, t)
                else
                    local t = (f - 17) / 19.0
                    LerpPart(character, "body",          0.07,  0.07,  28.0,  0.00,  0.02,   6.0, t)
                    LerpPart(character, "head",          0.10, -0.22,  12.0,  0.04, -0.27,   0.0, t)
                    LerpPart(character, "left_gauntlet", 0.44,  0.26,  16.0, -0.34,  0.02, -52.0, t)
                    LerpPart(character, "left_leg",     -0.30,  0.32,  34.0, -0.22,  0.34,  12.0, t)
                    LerpPart(character, "right_leg",     0.24,  0.32, -26.0,  0.22,  0.34, -12.0, t)
                end

                if f == 1 then
                    character.CustomData["meteor_landed"] = 0
                    player.IsGrounded = false
                    player:SetVelocityPct(dir * 0.28, METEOR_LEAP_VEL_Y_PCT)
                    PlaySkillSfx(player, SFX.meteor_leap)
                    SpawnVFX(player, { preset = "Dust", scale = 1.1 })
                elseif f == 8 then
                    player:SetVelocityPct(dir * METEOR_DIVE_VEL_X_PCT, METEOR_DIVE_VEL_Y_PCT)
                    character:SpawnAfterimage(255, 110, 35)
                    SpawnVFX(player, { preset = "Shockwave", shader = "brawler_punch_burst", x_offset_pct = 0.04, y_offset_pct = 0.02, rotation = 55, scale = 1.15, lifetime = 0.20, color = { 255, 145, 40 } })
                elseif f >= 9 and f <= 18 and (character.CustomData["meteor_landed"] or 0) == 0 then
                    character:SpawnAfterimage(255, 130, 40)
                    if player.IsGrounded or f == 17 then
                        character.CustomData["meteor_landed"] = 1
                        player:SetVelocityPct(0, 0)

                        PlaySkillSfx(player, SFX.meteor_slam, {
                            duck_world    = 0.05,
                            duck_frames   = 14,
                            duck_recovery = 0.60
                        })
                        TriggerScreenShake(14, 18, 16)
                        SpawnVFX(player, { preset = "Explosion", x_offset_pct = 0.04, y_offset_pct = 0.06, scale = 1.35, color = { 255, 135, 35 } })
                        SpawnVFX(player, { preset = "Shockwave", shader = "brawler_meteor_impact", x_offset_pct = 0.045, y_offset_pct = 0.05, scale = 1.25, lifetime = 0.34, color = { 255, 160, 45 } })
                        SpawnVFX(player, { preset = "Dust", scale = 1.4 })
                    end
                end
            end,
            on_hit = function(attacker, defender, skill)
                local ch = attacker.CurrentCharacter
                AddGauntletHeat(ch, 30.0)
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                local hot = heat >= OVERDRIVE_THRESHOLD

                ApplyHitForce(attacker, defender, dmg, skill.HitStun, METEOR_BREAK_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.meteor_hit, {
                    pitch  = hot and 0.80 or 0.86,
                    volume = hot and 1.00 or 0.94
                })
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = hot and 1.45 or 1.35, color = { 255, 145, 35 } })
                SetHitstop(hot and 9 or 8)
                TriggerImpactFrame(5, 1)
                TriggerScreenShake(14, 18, 16)
            end,
            on_blockbreak = function(attacker, defender)
                AddGauntletHeat(attacker.CurrentCharacter, 40.0)
                ApplyHitForce(attacker, defender, METEOR_BREAK_DAMAGE, METEOR_BREAK_STUN, METEOR_BREAK_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.meteor_slam, { pitch = 0.82 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.40, color = { 255, 110, 30 } })
                SetHitstop(10)
                TriggerImpactFrame(6, 2)
                TriggerScreenShake(16, 20, 18)
            end
        }
    }
}

return Character