local SFX = {
    -- Quick Jab (KeyTop)
    jab_swing          = { sound = "cosmic_light_slash", pitch = 1.55, volume = 0.70 },
    jab_hit            = { sound = "cosmic_heavy_slash", pitch = 1.45, volume = 0.75 },

    -- Low Sweep (KeyBottom)
    sweep_swing        = { sound = "cosmic_light_slash", pitch = 1.15, volume = 0.75 },
    sweep_hit          = { sound = "cosmic_heavy_slash", pitch = 1.05, volume = 0.85 },

    -- Iron Parry (KeyLeft)
    parry_stance       = { sound = "prism_chime",        pitch = 1.10, volume = 0.65 },
    parry_counter      = { sound = "cosmic_heavy_slash", pitch = 0.90, volume = 0.95 },
    parry_heal         = { sound = "prism_chime",        pitch = 1.50, volume = 0.75 },

    -- Kinetic Blast (KeyRight)
    blast_fire         = { sound = "cosmic_heavy_slash", pitch = 1.25, volume = 0.85 },
    blast_overdrive    = { sound = "cosmic_sub_drop",    pitch = 1.55, volume = 0.90 },
    blast_hit          = { sound = "cosmic_sub_drop",    pitch = 1.35, volume = 0.75 },

    -- Guard Crush Slam (KeyTop + KeyBottom)
    crush_charge       = { sound = "cosmic_recall",      pitch = 0.85, volume = 0.80 },
    crush_impact       = { sound = "cosmic_sub_drop",    pitch = 0.75, volume = 1.00 },

    -- Rising Uppercut (KeyTop + KeyRight)
    uppercut_launch    = { sound = "cosmic_heavy_slash", pitch = 1.35, volume = 0.90 },
    uppercut_hit       = { sound = "cosmic_heavy_slash", pitch = 1.15, volume = 0.95 },

    -- Meteor Dive (KeyTop + KeyBottom + KeyRight)
    meteor_leap        = { sound = "cosmic_light_slash", pitch = 1.30, volume = 0.85 },
    meteor_slam        = { sound = "cosmic_sub_drop",    pitch = 0.68, volume = 1.00 },
}

local function PlaySkillSfx(player, entry, overrides)
    if entry == nil then return end
    local payload = {
        sound  = entry.sound,
        pitch  = entry.pitch  or 1.0,
        volume = entry.volume or 0.85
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
local GUARD_CRUSH_BASE_DAMAGE    = 28
local GUARD_CRUSH_BREAK_DAMAGE   = 38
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
local METEOR_IMPACT_DAMAGE       = 36
local METEOR_BREAK_DAMAGE        = 48
local METEOR_BREAK_STUN          = 1.25
local METEOR_BREAK_KNOCKBACK_PCT = 0.36

local function Clamp(v, lo, hi)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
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
                x_offset_pct    = -0.42,
                y_offset_pct    = 0.04,
                width_pct       = 0.44,
                height_pct      = 0.30,
                rotation        = -30,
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
                width_pct       = 0.30,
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
                width_pct       = 0.30,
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
                x_offset_pct    = 0.44,
                y_offset_pct    = 0.06,
                width_pct       = 0.48,
                height_pct      = 0.32,
                rotation        = -52,
                color           = { 165, 174, 188 },
                secondary_color = { 58, 62, 74 },
                glow_color      = { 255, 165, 45 }
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 8.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 12.0 },

        -- Fast straight punch
        Brawler_Jab = {
            keyframes = {
                { frame = 0, duration = 3, afterimage = false, weapon_x = -0.18, weapon_y =  0.04, weapon_angle = -12 },
                { frame = 0, duration = 3, afterimage = true,  weapon_x =  0.66, weapon_y = -0.02, weapon_angle =   6 },
                { frame = 0, duration = 6, afterimage = false, weapon_x =  0.22, weapon_y =  0.04, weapon_angle =  -6 }
            }
        },

        -- Concussive palm/fist thrust for Kinetic Blast
        Brawler_Blast = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.26, weapon_y =  0.02, weapon_angle = -24 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.54, weapon_y = -0.02, weapon_angle =   2 },
                { frame = 0, duration = 11, afterimage = false, weapon_x =  0.24, weapon_y =  0.04, weapon_angle = -10 }
            }
        },

        -- Low crouching leg sweep (gauntlets brace low while lead leg sweeps)
        Brawler_Sweep = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.16, weapon_y = 0.12, weapon_angle = -18 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = -0.24, weapon_y = 0.16, weapon_angle = -32 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.10, weapon_y = 0.12, weapon_angle = -12 }
            }
        },

        -- Defensive cross-gauntlet guard
        Brawler_Parry = {
            keyframes = {
                { frame = 0, duration = 2,  afterimage = false, weapon_x = 0.15, weapon_y = -0.08, weapon_angle = -55 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.28, weapon_y = -0.12, weapon_angle = -72 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.18, weapon_y =  0.02, weapon_angle = -25 }
            }
        },

        -- Two-handed overhead gauntlet slam
        Brawler_Crush = {
            keyframes = {
                { frame = 0, duration = 11, afterimage = false, weapon_x = -0.25, weapon_y = -0.44, weapon_angle = -75 },
                { frame = 0, duration = 5,  afterimage = true,  weapon_x =  0.65, weapon_y =  0.18, weapon_angle =  42 },
                { frame = 0, duration = 14, afterimage = false, weapon_x =  0.32, weapon_y =  0.16, weapon_angle =  22 }
            }
        },

        -- Shoryuken rising uppercut
        Brawler_Uppercut = {
            keyframes = {
                { frame = 0, duration = 4,  afterimage = false, weapon_x = 0.12, weapon_y =  0.22, weapon_angle =  35 },
                { frame = 0, duration = 8,  afterimage = true,  weapon_x = 0.36, weapon_y = -0.46, weapon_angle = -78 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.24, weapon_y = -0.18, weapon_angle = -35 }
            }
        },

        -- Aerial meteor plunge
        Brawler_Meteor = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = 0.05, weapon_y = -0.38, weapon_angle = -80 },
                { frame = 0, duration = 10, afterimage = true,  weapon_x = 0.52, weapon_y =  0.34, weapon_angle =  55 },
                { frame = 0, duration = 16, afterimage = false, weapon_x = 0.28, weapon_y =  0.14, weapon_angle =  15 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0
            character:SetPartShaderFloat("left_gauntlet",  "u_PartMode", 2.0)
            character:SetPartShaderFloat("right_gauntlet", "u_PartMode", 2.0)
            character:SetPartShaderFloat("left_leg",       "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg",      "u_PartMode", 0.0)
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

        -- Procedural idle / walk / crouch / airborne body & limb animation
        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        local bounce = math.abs(math.sin(animT * 5.2)) * 0.015
        local speedX = math.abs(player.Velocity.X)
        local isWalking = player.IsGrounded and speedX > 15.0

        if character.ActiveSkill == nil then
            local lean = isWalking and 12.0 or 6.0
            character:SetPartOffset("body", 0.0,  0.02 - bounce, lean)
            character:SetPartOffset("head", 0.04, -0.27 - bounce * 1.1, 0.0)

            if player.IsCrouching then
                character:SetPartOffset("body",           0.04,  0.06,  16.0)
                character:SetPartOffset("head",           0.08, -0.23,   0.0)
                character:SetPartOffset("left_leg",      -0.28,  0.34,  24.0)
                character:SetPartOffset("right_leg",      0.28,  0.34, -24.0)
                character:SetPartOffset("left_gauntlet", -0.30,  0.08, -25.0)
                character:SetPartOffset("right_gauntlet", 0.38,  0.10, -28.0)
            elseif not player.IsGrounded then
                local airTilt = Clamp(player.Velocity.Y * 0.02, -14.0, 14.0)
                character:SetPartOffset("body",           0.02,  0.01,  8.0 + airTilt * 0.4)
                character:SetPartOffset("head",           0.05, -0.28,  airTilt * 0.25)
                character:SetPartOffset("left_leg",      -0.24,  0.31,  22.0)
                character:SetPartOffset("right_leg",      0.16,  0.29, -28.0)
                character:SetPartOffset("left_gauntlet", -0.36, -0.02,  18.0)
                character:SetPartOffset("right_gauntlet", 0.42,  0.00, -20.0)
            elseif isWalking then
                local stride = math.sin(animT * 15.0)
                character:SetPartOffset("left_leg",      -0.18 - stride * 0.18, 0.34,  stride * 24.0)
                character:SetPartOffset("right_leg",      0.18 + stride * 0.18, 0.34, -stride * 24.0)
                character:SetPartOffset("left_gauntlet", -0.38 + stride * 0.10, 0.02,  10.0 - stride * 18.0)
                character:SetPartOffset("right_gauntlet", 0.42 - stride * 0.10, 0.04, -14.0 + stride * 18.0)
            else
                local guardPump = math.sin(animT * 5.2) * 0.02
                character:SetPartOffset("left_leg",      -0.22, 0.34,  12.0)
                character:SetPartOffset("right_leg",      0.22, 0.34, -12.0)
                character:SetPartOffset("left_gauntlet", -0.38, 0.02 + guardPump,  12.0)
                character:SetPartOffset("right_gauntlet", 0.44, 0.04 - guardPump, -14.0)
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
            hitbox          = { x_offset_pct = 0.75, y_offset_pct = 0.04, width_pct = 0.85, height_pct = 0.26 },
            hitStun         = 0.24,
            cooldown_time   = 0.28,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1

                -- Twist torso forward and pull left guard back as right straight extends
                if f <= 2 then
                    character:SetPartOffset("body",          -0.02,  0.02,  2.0)
                    character:SetPartOffset("left_gauntlet", -0.34,  0.00,  16.0)
                elseif f <= 5 then
                    character:SetPartOffset("body",           0.05,  0.02,  15.0)
                    character:SetPartOffset("head",           0.08, -0.26,   3.0)
                    character:SetPartOffset("left_gauntlet", -0.48,  0.06,  28.0)
                    character:SetPartOffset("left_leg",      -0.28,  0.34,  22.0)
                    character:SetPartOffset("right_leg",      0.26,  0.34, -18.0)
                else
                    character:SetPartOffset("body",           0.02,  0.02,  8.0)
                    character:SetPartOffset("left_gauntlet", -0.40,  0.03,  15.0)
                end

                if f >= 2 and f <= 4 and player.IsGrounded then
                    player:Translate(dir * character.WalkSpeed * JAB_LUNGE_SPEED_MULT * dt, 0)
                end
                if f == 3 then
                    PlaySkillSfx(player, SFX.jab_swing)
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
                if f <= 6 then
                    character:SetPartOffset("body",          -0.02,  0.08,  10.0)
                    character:SetPartOffset("head",           0.01, -0.21,   0.0)
                    character:SetPartOffset("left_leg",      -0.26,  0.34,  22.0)
                    character:SetPartOffset("right_leg",      0.14,  0.33,  10.0)
                    character:SetPartOffset("left_gauntlet", -0.34,  0.10, -18.0)
                elseif f <= 10 then
                    character:SetPartOffset("body",          -0.04,  0.10, -12.0)
                    character:SetPartOffset("head",          -0.02, -0.19,  -6.0)
                    character:SetPartOffset("left_leg",      -0.30,  0.34,  28.0)
                    character:SetPartOffset("right_leg",      0.56,  0.35, -72.0)
                    character:SetPartOffset("left_gauntlet", -0.44,  0.08,  20.0)
                else
                    character:SetPartOffset("body",           0.02,  0.06,  12.0)
                    character:SetPartOffset("head",           0.04, -0.23,   0.0)
                    character:SetPartOffset("left_leg",      -0.25,  0.34,  18.0)
                    character:SetPartOffset("right_leg",      0.26,  0.34, -22.0)
                    character:SetPartOffset("left_gauntlet", -0.34,  0.06,  -8.0)
                end

                if f == 7 then
                    PlaySkillSfx(player, SFX.sweep_swing)
                    SpawnVFX(player, { preset = "Dust", x_offset_pct = 0.06, scale = 0.90 })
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
                if f >= 2 and f <= 13 then
                    character:SetPartOffset("body",          -0.02,  0.04,  -4.0)
                    character:SetPartOffset("head",           0.01, -0.25,   0.0)
                    character:SetPartOffset("left_gauntlet", -0.06, -0.10, -68.0)
                    character:SetPartOffset("left_leg",      -0.25,  0.34,  16.0)
                    character:SetPartOffset("right_leg",      0.25,  0.34, -16.0)
                end
                if f == 2 then
                    PlaySkillSfx(player, SFX.parry_stance)
                    SpawnVFX(player, { preset = "BlockSpark", scale = 1.05, lifetime = 0.22, color = { 255, 185, 65 } })
                end
            end,
            on_counter = function(defender, attacker)
                AddGauntletHeat(defender.CurrentCharacter, 30.0)
                defender.Health = math.min(defender.MAX_HEALTH, defender.Health + PARRY_HEAL_AMOUNT)

                ApplyHitForce(defender, attacker, PARRY_COUNTER_DAMAGE, PARRY_COUNTER_STUN, PARRY_KNOCKBACK_PCT)
                PlaySkillSfx(defender, SFX.parry_counter)
                PlaySkillSfx(defender, SFX.parry_heal)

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
                if f <= 6 then
                    character:SetPartOffset("body",          -0.03,  0.03,  -4.0)
                    character:SetPartOffset("left_gauntlet", -0.28, -0.02, -18.0)
                elseif f <= 10 then
                    character:SetPartOffset("body",           0.05,  0.03,  16.0)
                    character:SetPartOffset("head",           0.08, -0.26,   2.0)
                    character:SetPartOffset("left_gauntlet",  0.34,  0.02, -14.0)
                else
                    character:SetPartOffset("body",           0.02,  0.02,   8.0)
                    character:SetPartOffset("left_gauntlet", -0.34,  0.03,   8.0)
                end

                if f == 7 then
                    local heat = character.CustomData["heat"] or 0.0
                    local isOverdrive = heat >= OVERDRIVE_THRESHOLD

                    if isOverdrive then
                        PlaySkillSfx(player, SFX.blast_overdrive)
                        SpawnVFX(player, { preset = "Shockwave", x_offset_pct = 0.06, scale = 0.95, color = { 255, 130, 35 } })
                        TriggerScreenShake(5, 3, 6)
                    else
                        PlaySkillSfx(player, SFX.blast_fire)
                        SpawnVFX(player, { preset = "HitSpark", x_offset_pct = 0.06, scale = 0.85, color = { 255, 155, 45 } })
                    end

                    local projDmg = isOverdrive and 18 or 14
                    local projKb  = isOverdrive and 0.22 or 0.16

                    CreateProjectile(player, {
                        shader        = "fireball",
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
                            PlaySkillSfx(owner, SFX.blast_hit, { pitch = isOverdrive and 1.15 or 1.35 })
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
            hitbox            = { x_offset_pct = 0.80, y_offset_pct = 0.10, width_pct = 1.35, height_pct = 0.65 },
            hitStun           = 0.70,
            cooldown_time     = 3.6,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1

                if f <= 11 then
                    character:SetPartOffset("body",          -0.02, -0.02, -10.0)
                    character:SetPartOffset("head",           0.00, -0.30,  -6.0)
                    character:SetPartOffset("left_gauntlet", -0.20, -0.42, -72.0)
                elseif f <= 16 then
                    character:SetPartOffset("body",           0.06,  0.06,  22.0)
                    character:SetPartOffset("head",           0.10, -0.22,   8.0)
                    character:SetPartOffset("left_gauntlet",  0.55,  0.16,  40.0)
                    character:SetPartOffset("left_leg",      -0.28,  0.34,  24.0)
                    character:SetPartOffset("right_leg",      0.28,  0.34, -22.0)
                else
                    character:SetPartOffset("body",           0.03,  0.04,  12.0)
                    character:SetPartOffset("left_gauntlet",  0.22,  0.12,  18.0)
                end

                if f == 1 then
                    PlaySkillSfx(player, SFX.crush_charge)
                elseif f >= 9 and f <= 13 and player.IsGrounded then
                    player:Translate(dir * character.WalkSpeed * GUARD_CRUSH_LUNGE_MULT * dt, 0)
                    character:SpawnAfterimage(255, 150, 45)
                elseif f == 12 then
                    PlaySkillSfx(player, SFX.crush_impact)
                    SpawnVFX(player, { preset = "Shockwave", x_offset_pct = 0.06, scale = 1.15, color = { 255, 155, 45 } })
                end
            end,
            on_hit = function(attacker, defender, skill)
                local ch = attacker.CurrentCharacter
                AddGauntletHeat(ch, 25.0)
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                local hot = heat >= OVERDRIVE_THRESHOLD

                ApplyHitForce(attacker, defender, dmg, skill.HitStun, GUARD_CRUSH_KNOCKBACK_PCT)
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = hot and 1.30 or 1.15, color = { 255, 165, 45 } })
                SetHitstop(hot and 7 or 6)
                TriggerScreenShake(hot and 12 or 10, 8, 10)
            end,
            on_blockbreak = function(attacker, defender)
                AddGauntletHeat(attacker.CurrentCharacter, 35.0)
                ApplyHitForce(attacker, defender, GUARD_CRUSH_BREAK_DAMAGE, GUARD_CRUSH_BREAK_STUN, GUARD_CRUSH_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.crush_impact, { pitch = 0.65 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.25, color = { 255, 120, 35 } })
                SetHitstop(8)
                TriggerScreenShake(14, 10, 14)
            end
        },

                rising_uppercut = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Brawler_Uppercut",
            damage          = 24,
            attack_height   = "overhead",
            startup_frames  = 5,
            active_frames   = 8,
            recovery_frames = 8,
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = -0.35, width_pct = 0.95, height_pct = 1.05 },
            hitStun         = 0.85,
            cooldown_time   = 2.6,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local frame = character.CurrentActionFrame

                if frame <= 3 then
                    character:SetPartOffset("body",           0.02,  0.07,  14.0)
                    character:SetPartOffset("head",           0.04, -0.22,   0.0)
                    character:SetPartOffset("left_gauntlet", -0.26,  0.12, -20.0)
                    character:SetPartOffset("left_leg",      -0.26,  0.34,  20.0)
                    character:SetPartOffset("right_leg",      0.26,  0.34, -20.0)
                elseif frame <= 11 then
                    character:SetPartOffset("body",           0.03, -0.03,  -8.0)
                    character:SetPartOffset("head",           0.05, -0.32,  -6.0)
                    character:SetPartOffset("left_gauntlet", -0.36,  0.14,  34.0)
                    character:SetPartOffset("left_leg",      -0.22,  0.32,  24.0)
                    character:SetPartOffset("right_leg",      0.16,  0.24, -46.0)
                    if frame % 2 == 0 then
                        character:SpawnAfterimage(255, 145, 42)
                    end
                else
                    character:SetPartOffset("body",           0.01,  0.01,   2.0)
                    character:SetPartOffset("left_gauntlet", -0.34,  0.04,  12.0)
                end

                if frame == UPPERCUT_LAUNCH_FRAME then
                    player.IsGrounded = false
                    player:SetVelocity(dir * character.WalkSpeed * UPPERCUT_SELF_SPEED_X_MULT, character.JumpForce * UPPERCUT_SELF_JUMP_Y_MULT)
                    character:SpawnAfterimage(255, 140, 40)
                    PlaySkillSfx(player, SFX.uppercut_launch)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        x_offset_pct = 0.04,
                        y_offset_pct = -0.04,
                        scale        = 1.25,
                        lifetime     = 0.24,
                        flip_y       = true,
                        rotation     = -14,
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
                PlaySkillSfx(attacker, SFX.uppercut_hit)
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
            cooldown_time     = 6.5,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame

                if f <= 7 then
                    character:SetPartOffset("body",          -0.02, -0.02, -12.0)
                    character:SetPartOffset("head",           0.00, -0.30,  -6.0)
                    character:SetPartOffset("left_gauntlet", -0.14, -0.36, -76.0)
                    character:SetPartOffset("left_leg",      -0.22,  0.30,  26.0)
                    character:SetPartOffset("right_leg",      0.18,  0.26, -34.0)
                elseif f <= 17 then
                    character:SetPartOffset("body",           0.06,  0.06,  26.0)
                    character:SetPartOffset("head",           0.10, -0.22,  10.0)
                    character:SetPartOffset("left_gauntlet",  0.46,  0.28,  50.0)
                    character:SetPartOffset("left_leg",      -0.30,  0.32,  32.0)
                    character:SetPartOffset("right_leg",      0.24,  0.32, -26.0)
                else
                    character:SetPartOffset("body",           0.03,  0.05,  14.0)
                    character:SetPartOffset("left_gauntlet",  0.18,  0.12,  14.0)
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
                        SpawnVFX(player, { preset = "Shockwave", x_offset_pct = 0.04, y_offset_pct = 0.06, scale = 1.50, color = { 255, 195, 65 } })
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
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = hot and 1.45 or 1.35, color = { 255, 145, 35 } })
                SetHitstop(hot and 9 or 8)
                TriggerImpactFrame(5, 1)
                TriggerScreenShake(14, 18, 16)
            end,
            on_blockbreak = function(attacker, defender)
                AddGauntletHeat(attacker.CurrentCharacter, 40.0)
                ApplyHitForce(attacker, defender, METEOR_BREAK_DAMAGE, METEOR_BREAK_STUN, METEOR_BREAK_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.meteor_slam, { pitch = 0.60 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.40, color = { 255, 110, 30 } })
                SetHitstop(10)
                TriggerImpactFrame(6, 2)
                TriggerScreenShake(16, 20, 18)
            end
        }
    }
}

return Character