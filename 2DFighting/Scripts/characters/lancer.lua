local SFX = {
    -- Spear Poke (KeyRight)
    poke_thrust        = { sound = "lancer_spear_whoosh",    pitch = 1.02, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },
    poke_hit           = { sound = "lancer_pierce_hit",      pitch = 1.02, volume = 0.78, pitch_jitter = 0.06, volume_jitter = 0.05 },

    -- Wind Vortex Slash (KeyBottom)
    vortex_slash       = { sound = "wind_gale",              pitch = 0.98, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    vortex_hit         = { sound = "lancer_wind_hit",        pitch = 0.98, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Royal Deflect (KeyLeft)
    deflect_stance     = { sound = "parry_stance",           pitch = 1.00, volume = 0.74, pitch_jitter = 0.03, volume_jitter = 0.04 },
    deflect_reflect    = { sound = "lancer_deflect_reflect", pitch = 1.02, volume = 0.90, pitch_jitter = 0.03, volume_jitter = 0.04 },
    deflect_counter    = { sound = "lancer_heavy_hit",       pitch = 0.96, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Gale Launcher (KeyTop)
    gale_cast_heavy    = { sound = "blade_cleave",           pitch = 1.00, volume = 0.80, pitch_jitter = 0.04, volume_jitter = 0.05 },
    gale_cast_wind     = { sound = "lancer_tornado_rise",    pitch = 0.98, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },
    gale_hit           = { sound = "lancer_wind_hit",        pitch = 0.95, volume = 0.86, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Sky Crescent (KeyTop + KeyRight)
    crescent_slash     = { sound = "blade_cleave",           pitch = 0.98, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    crescent_hit       = { sound = "lancer_heavy_hit",       pitch = 0.95, volume = 0.90, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Tempest Shot (KeyTop + KeyBottom)
    tempest_fire       = { sound = "wind_gale",              pitch = 0.94, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    tempest_break      = { sound = "combat_block_break",     pitch = 0.96, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Dragoon Dive (KeyTop + KeyBottom + KeyRight)
    dragoon_leap       = { sound = "lancer_tornado_rise",    pitch = 1.02, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },
    dragoon_slam       = { sound = "lancer_dragoon_slam",    pitch = 0.92, volume = 0.96, pitch_jitter = 0.06, volume_jitter = 0.06 },
    dragoon_break      = { sound = "lancer_heavy_hit",       pitch = 0.88, volume = 0.96, pitch_jitter = 0.03, volume_jitter = 0.04 },
    dragoon_vortex_dot = { sound = "lancer_vortex_tick",     pitch = 1.02, volume = 0.56, pitch_jitter = 0.07, volume_jitter = 0.05 },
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

local function AnchorLance(character)
    character:SetPartOffset("lance", 0.64, 0.46, -65.0)
end

local POKE_KNOCKBACK_PCT         = 0.16
local VORTEX_KNOCKBACK_X_PCT     = 0.42
local VORTEX_KNOCKBACK_Y_PCT     = -0.30

local DEFLECT_COUNTER_DAMAGE     = 20
local DEFLECT_COUNTER_STUN       = 0.95
local DEFLECT_KNOCKBACK_PCT      = 0.38
local DEFLECT_BACKSTEP_VEL_X_PCT = 0.32

local GALE_LAUNCH_X_PCT          = 0.08
local GALE_LAUNCH_Y_PCT          = -0.92
local SKY_CRESCENT_LAUNCH_X_PCT  = 0.12
local SKY_CRESCENT_LAUNCH_Y_PCT  = -0.78

local DRAGOON_LEAP_VEL_Y_PCT     = -0.72
local DRAGOON_DIVE_VEL_X_PCT     = 0.68
local DRAGOON_DIVE_VEL_Y_PCT     = 1.15
local DRAGOON_VORTEX_RADIUS_PX   = 220.0

local Character = {
    name = "Lancer",
    description = [[
FOOTSIES / LONG-REACH WIND ZONER
Disciplined polearm duelist who controls mid-screen spacing with disjointed thrusts, wind funnels, and projectile parries.

PASSIVE:
None — excels at range control, anti-airs, and whiff punishing.

MOVE LIST:
- Spear Poke (Right): Fast, long-range thrust with a short wind-gust tip extension.
- Wind Vortex Slash (Bottom): 360-degree swirling low sweep that blasts foes away on both sides.
- Royal Deflect (Left): Parry stance that reflects enemy projectiles and backstep-counters melee hits.
- Gale Launcher (Top): Vertical lance thrust summoning a rising tornado that launches for air combos.
- Sky Crescent (Top+Right): Sweeping overhead anti-air arc launching airborne opponents.
- Tempest Shot (Top+Bottom): Fires a traveling wind vortex that shatters guards.
- Dragoon Dive (Top+Bottom+Right): Armored skyward vault and steep plunge creating a pulling wind vortex.
]],

    physics = {
        width_pct      = 0.048,
        height_pct     = 0.205,
        walk_speed_pct = 0.28,
        jump_force_pct = -0.70,
        gravity_pct    = 1.42,
        friction       = 0.84
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 34, 145, 84 },
        shader       = "lancer_wind",

        parts = {
            cape = {
                sprite_sheet    = "Assets/Characters/lancer/Cape.png",
                shader          = "lancer_wind",
                z_order         = 1,
                x_offset_pct    = -0.06,
                y_offset_pct    = 0.06,
                width_pct       = 1.14,
                height_pct      = 0.52,
                rotation        = 5,
                color           = { 34, 145, 84 },
                secondary_color = { 15, 72, 42 },
                glow_color      = { 80, 225, 140 }
            },
            left_arm = {
                sprite_sheet    = "Assets/Characters/lancer/Left_arm.png",
                shader          = "lancer_wind",
                z_order         = 2,
                x_offset_pct    = -0.35,
                y_offset_pct    = 0.04,
                width_pct       = 0.26,
                height_pct      = 0.43,
                rotation        = 14,
                color           = { 176, 188, 204 },
                secondary_color = { 72, 82, 98 },
                glow_color      = { 80, 225, 140 }
            },
            left_leg = {
                sprite_sheet    = "Assets/Characters/lancer/Left_leg.png",
                shader          = "lancer_wind",
                z_order         = 3,
                x_offset_pct    = -0.18,
                y_offset_pct    = 0.33,
                width_pct       = 0.30,
                height_pct      = 0.34,
                rotation        = 8,
                color           = { 172, 184, 200 },
                secondary_color = { 68, 78, 94 },
                glow_color      = { 80, 225, 140 }
            },
            right_leg = {
                sprite_sheet    = "Assets/Characters/lancer/Right_leg.png",
                shader          = "lancer_wind",
                z_order         = 4,
                x_offset_pct    = 0.18,
                y_offset_pct    = 0.33,
                width_pct       = 0.30,
                height_pct      = 0.34,
                rotation        = -8,
                color           = { 64, 70, 82 },
                secondary_color = { 32, 36, 44 },
                glow_color      = { 80, 225, 140 }
            },
            body = {
                sprite_sheet    = "Assets/Characters/lancer/Body.png",
                shader          = "lancer_wind",
                z_order         = 5,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.02,
                width_pct       = 0.66,
                height_pct      = 0.44,
                rotation        = 3,
                color           = { 176, 188, 204 },
                secondary_color = { 54, 60, 72 },
                glow_color      = { 80, 225, 140 }
            },
            head = {
                sprite_sheet    = "Assets/Characters/lancer/Head.png",
                shader          = "lancer_wind",
                z_order         = 6,
                x_offset_pct    = 0.02,
                y_offset_pct    = -0.28,
                width_pct       = 0.68,
                height_pct      = 0.23,
                rotation        = 0,
                color           = { 34, 145, 84 },
                secondary_color = { 15, 72, 42 },
                glow_color      = { 80, 225, 140 }
            },
            hair = {
                sprite_sheet    = "Assets/Characters/lancer/Hair.png",
                shader          = "lancer_wind",
                z_order         = 7,
                x_offset_pct    = -0.01,
                y_offset_pct    = -0.39,
                width_pct       = 0.72,
                height_pct      = 0.16,
                rotation        = 0,
                color           = { 242, 246, 252 },
                secondary_color = { 195, 204, 218 },
                glow_color      = { 80, 225, 140 }
            },
            lance = {
                sprite_sheet    = "Assets/Characters/lancer/Lance.png",
                shader          = "lancer_wind",
                z_order         = 8,
                is_socket       = true,
                visible         = true,
                x_offset_pct    = 0.64,
                y_offset_pct    = 0.46,
                width_pct       = 1.72,
                height_pct      = 0.72,
                rotation        = -65,
                color           = { 188, 200, 216 },
                secondary_color = { 56, 62, 74 },
                glow_color      = { 80, 225, 140 }
            },
            right_arm = {
                sprite_sheet    = "Assets/Characters/lancer/Right_arm.png",
                shader          = "lancer_wind",
                z_order         = 9,
                x_offset_pct    = 0.32,
                y_offset_pct    = 0.04,
                width_pct       = 0.26,
                height_pct      = 0.43,
                rotation        = -16,
                color           = { 176, 188, 204 },
                secondary_color = { 72, 82, 98 },
                glow_color      = { 80, 225, 140 }
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Spear Poke (4 + 3 + 7 = 14)
        Lance_Poke = {
            keyframes = {
                { frame = 0, duration = 4, afterimage = false, weapon_x = -0.38, weapon_y = -0.16, weapon_angle = 20 },
                { frame = 0, duration = 3, afterimage = true,  weapon_x =  0.52, weapon_y = -0.18, weapon_angle = 20 },
                { frame = 0, duration = 7, afterimage = false, weapon_x =  0.12, weapon_y = -0.06, weapon_angle = 8  }
            }
        },

        -- Gale Launcher (6 + 5 + 11 = 22)
        Lance_Vertical_Poke = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.46, weapon_y =  0.06, weapon_angle = -48 },
                { frame = 0, duration = 5,  afterimage = true,  weapon_x = -0.42, weapon_y = -0.62, weapon_angle = -70 },
                { frame = 0, duration = 11, afterimage = false, weapon_x = -0.18, weapon_y = -0.20, weapon_angle = -40 }
            }
        },

        -- Wind Vortex Slash (7 + 6 + 13 = 26)
        Lance_Sweep = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.52, weapon_y = -0.04, weapon_angle = -40 },
                { frame = 0, duration = 6,  afterimage = true,  weapon_x =  0.22, weapon_y =  0.04, weapon_angle =  42 },
                { frame = 0, duration = 13, afterimage = false, weapon_x = -0.04, weapon_y = -0.02, weapon_angle =  12 }
            }
        },

        -- Royal Deflect (2 + 14 + 12 = 28)
        Lance_Deflect = {
            keyframes = {
                { frame = 0, duration = 2,  afterimage = false, weapon_x = -0.34, weapon_y = -0.04, weapon_angle = -35 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = -0.28, weapon_y = -0.08, weapon_angle = -55 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = -0.10, weapon_y = -0.02, weapon_angle = -20 }
            }
        },

        -- Sky Crescent (6 + 7 + 14 = 27)
        Lance_Sky = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.20, weapon_y =  0.08, weapon_angle =  35 },
                { frame = 0, duration = 7,  afterimage = true,  weapon_x = -0.18, weapon_y = -0.44, weapon_angle = -62 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = -0.06, weapon_y = -0.14, weapon_angle = -25 }
            }
        },

        -- Tempest Shot (9 + 4 + 12 = 25)
        Lance_Tempest = {
            keyframes = {
                { frame = 0, duration = 9,  afterimage = false, weapon_x = -0.46, weapon_y = -0.14, weapon_angle = 10 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.46, weapon_y = -0.18, weapon_angle = 20 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.12, weapon_y = -0.06, weapon_angle = 8  }
            }
        },

        -- Dragoon Dive (8 + 10 + 16 = 34)
        Lance_Dive = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.38, weapon_y = -0.32, weapon_angle = -55 },
                { frame = 0, duration = 10, afterimage = true,  weapon_x = -0.08, weapon_y = -0.22, weapon_angle =  75 },
                { frame = 0, duration = 16, afterimage = false, weapon_x =  0.04, weapon_y = -0.06, weapon_angle =  45 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0
            character:SetPartShaderFloat("cape",      "u_PartMode", 6.0)
            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("hair",      "u_PartMode", 3.0)
            character:SetPartShaderFloat("lance",     "u_PartMode", 4.0)
            character:SetPartShaderFloat("right_arm", "u_PartMode", 5.0)
            character:SetPartShaderFloat("left_arm",  "u_PartMode", 5.0)
        end

        -- Hyper-armor sheen during Dragoon Dive
        local targetArmor = character.IsHyperArmorActive and 1.0 or 0.0
        local curArmor = character.CustomData["armor_flash"] or 0.0
        curArmor = curArmor + (targetArmor - curArmor) * math.min(1.0, dt * 24.0)
        character.CustomData["armor_flash"] = curArmor
        character:SetShaderFloat("u_ArmorFlash", curArmor)

        -- Attack intensity glow
        local targetFlare = (character.ActiveSkill ~= nil) and 1.35 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 13.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        local speedX = math.abs(player.Velocity.X)
        local targetWind = Clamp(speedX / 260.0 + ((character.ActiveSkill ~= nil) and 0.9 or 0.0), 0.0, 2.0)
        local curWind = character.CustomData["wind_speed"] or 0.0
        curWind = curWind + (targetWind - curWind) * math.min(1.0, dt * 10.0)
        character.CustomData["wind_speed"] = curWind
        character:SetShaderFloat("u_WindSpeed", curWind)

        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        if character.ActiveSkill == nil then
            local breathe = math.sin(animT * 3.8) * 0.011
            local capeWave = math.sin(animT * 4.5) * 4.0
            local hairWave = math.sin(animT * 4.5 - 0.8) * 2.5
            local isWalking = player.IsGrounded and speedX > 15.0

            if not player.IsGrounded then
                local velY = player.Velocity.Y
                local airBlend = Clamp((velY + 320.0) / 640.0, 0.0, 1.0)
                local pitch = Lerp(-5.0, 9.0, airBlend)
                LerpPart(character, "body",       0.00,  0.01, -5.0,  0.02,  0.03,   9.0, airBlend)
                LerpPart(character, "head",       0.02, -0.29, -4.0,  0.04, -0.27,   5.0, airBlend)
                LerpPart(character, "hair",      -0.01, -0.41, -4.0 + hairWave, 0.00, -0.39, 10.0 + hairWave, airBlend)
                LerpPart(character, "cape",      -0.08,  0.07, 16.0 + capeWave, -0.10, 0.03, 28.0 + capeWave, airBlend)
                LerpPart(character, "left_leg",  -0.16,  0.30, 16.0, -0.22,  0.34,  24.0, airBlend)
                LerpPart(character, "right_leg",  0.18,  0.26, -24.0,  0.22,  0.32, -16.0, airBlend)
                LerpPart(character, "left_arm",  -0.36,  0.00, 22.0, -0.38, -0.02,  32.0, airBlend)
                LerpPart(character, "right_arm",  0.30,  0.02, -22.0, 0.30,  0.04, -14.0, airBlend)
                character:SetPartOffset("lance",  0.62,  0.44, -68.0 + pitch * 0.6)
            elseif player.IsCrouching then
                character:SetPartOffset("body",       0.02,  0.05,  12.0)
                character:SetPartOffset("head",       0.05, -0.25,   2.0)
                character:SetPartOffset("hair",       0.01, -0.37,   3.0 + hairWave * 0.4)
                character:SetPartOffset("cape",      -0.07,  0.09,  10.0 + capeWave * 0.5)
                character:SetPartOffset("left_leg",  -0.24,  0.34,  20.0)
                character:SetPartOffset("right_leg",  0.24,  0.34, -20.0)
                character:SetPartOffset("left_arm",  -0.33,  0.07,  20.0)
                character:SetPartOffset("right_arm",  0.30,  0.07, -24.0)
                character:SetPartOffset("lance",      0.62,  0.49, -58.0)
            elseif isWalking then
                local stride = math.sin(animT * 14.0)
                local bob = math.abs(stride) * 0.014
                local headY = -0.28 - bob * 0.6
                character:SetPartOffset("body",       0.02,  0.02 - bob, 8.0)
                character:SetPartOffset("head",       0.04,  headY,      2.0)
                character:SetPartOffset("hair",       0.00,  headY - 0.12, 5.0 + hairWave)
                character:SetPartOffset("cape",      -0.08,  0.06 - bob, 16.0 + capeWave)
                character:SetPartOffset("left_leg",  -0.16 - stride * 0.15, 0.33,  stride * 22.0)
                character:SetPartOffset("right_leg",  0.16 + stride * 0.15, 0.33, -stride * 22.0)
                character:SetPartOffset("left_arm",  -0.35 + stride * 0.05, 0.04,  14.0 - stride * 12.0)
                character:SetPartOffset("right_arm",  0.32 - stride * 0.04, 0.04, -16.0 + stride * 8.0)
                character:SetPartOffset("lance",      0.64,  0.46 - bob * 0.5, -62.0 + math.sin(animT * 7.0) * 1.5)
            else
                local headY = -0.28 + breathe * 1.05
                character:SetPartOffset("body",       0.00,  0.02 + breathe, 3.0)
                character:SetPartOffset("head",       0.02,  headY, 0.0)
                character:SetPartOffset("hair",      -0.01,  headY - 0.12, hairWave * 0.65)
                character:SetPartOffset("cape",      -0.06,  0.06 + breathe, 5.0 + capeWave)
                character:SetPartOffset("left_leg",  -0.18,  0.33,   8.0)
                character:SetPartOffset("right_leg",  0.18,  0.33,  -8.0)
                character:SetPartOffset("left_arm",  -0.35,  0.04 + breathe,  14.0 + capeWave * 0.4)
                character:SetPartOffset("right_arm",  0.32,  0.04 + breathe, -16.0 - capeWave * 0.4)
                local lanceBob = math.sin(animT * 3.2) * 0.011
                local lanceRot = -65.0 + math.sin(animT * 2.5) * 2.0
                character:SetPartOffset("lance", 0.64, 0.46 + lanceBob, lanceRot)
            end
        end
    end,

    skills = {
        spear_poke = {
            input_trigger   = Keys.KeyRight,
            animation       = "Lance_Poke",
            damage          = 11,
            attack_height   = "mid",
            startup_frames  = 4,
            active_frames   = 3,
            recovery_frames = 7,
            hitbox          = { x_offset_pct = 0.75, y_offset_pct = 0.37, width_pct = 1.75, height_pct = 0.28 },
            hitStun         = 0.28,
            cooldown_time   = 0.42,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1
                AnchorLance(character)

                if f <= 4 then
                    local t = f / 4.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0, -0.05,  0.03,  -8.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0, -0.02, -0.27,  -4.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.06, -0.39,  -6.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.10,  0.06,  14.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.39,  0.04,  28.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.14,  0.05,  22.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.24,  0.34,  16.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.20,  0.34, -12.0, t)
                elseif f <= 7 then
                    local t = (f - 4) / 3.0
                    LerpPart(character, "body",      -0.05,  0.03,  -8.0,  0.08,  0.04,  18.0, t)
                    LerpPart(character, "head",      -0.02, -0.27,  -4.0,  0.12, -0.25,   6.0, t)
                    LerpPart(character, "hair",      -0.06, -0.39,  -6.0,  0.07, -0.37,  12.0, t)
                    LerpPart(character, "cape",      -0.10,  0.06,  14.0, -0.12,  0.07,  32.0, t)
                    LerpPart(character, "left_arm",  -0.39,  0.04,  28.0, -0.42,  0.05,  38.0, t)
                    LerpPart(character, "right_arm",  0.14,  0.05,  22.0,  0.46,  0.00, -76.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,  16.0, -0.32,  0.34,  30.0, t)
                    LerpPart(character, "right_leg",  0.20,  0.34, -12.0,  0.30,  0.34, -24.0, t)
                else
                    local t = (f - 7) / 7.0
                    LerpPart(character, "body",       0.08,  0.04,  18.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.12, -0.25,   6.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",       0.07, -0.37,  12.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.12,  0.07,  32.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.42,  0.05,  38.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.46,  0.00, -76.0,  0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.32,  0.34,  30.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.34, -24.0,  0.18,  0.33,  -8.0, t)
                end

                if f >= 4 and f <= 6 then
                    player:Translate(dir * character.WalkSpeed * 0.85 * dt, 0)
                end

                if f == 5 then
                    PlaySkillSfx(player, SFX.poke_thrust)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "lancer_gale_burst",
                        x_offset_pct = 0.055,
                        y_offset_pct = -0.01,
                        scale        = 0.72,
                        lifetime     = 0.16,
                        color        = { 110, 248, 175 }
                    })
                    CreateProjectile(player, {
                        shader        = "lancer_thrust_gust",
                        x_offset_pct  = 0.065,
                        y_offset_pct  = 0.0,
                        speed_x_pct   = 0.45,
                        width_pct     = 0.045,
                        height_pct    = 0.040,
                        damage        = 4,
                        hitStun       = 0.22,
                        knockback_pct = 0.12,
                        lifetime      = 0.08,
                        color         = { 110, 240, 170 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, POKE_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.poke_hit)
                SetHitstop(2)
            end
        },

        wind_vortex_slash = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Lance_Sweep",
            damage          = 14,
            attack_height   = "low",
            startup_frames  = 7,
            active_frames   = 6,
            recovery_frames = 13,
            hitbox          = { x_offset_pct = -0.90, y_offset_pct = 0.42, width_pct = 2.80, height_pct = 0.52 },
            hitStun         = 0.48,
            cooldown_time   = 1.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f <= 7 then
                    local t = f / 7.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0, -0.04,  0.05, -14.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0, -0.02, -0.25,  -8.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.06, -0.37, -10.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.12,  0.08,  20.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.38,  0.02,  42.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.10,  0.02,  35.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.26,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.24,  0.35, -18.0, t)
                elseif f <= 13 then
                    local t = (f - 7) / 6.0
                    LerpPart(character, "body",      -0.04,  0.05, -14.0,  0.07,  0.08,  22.0, t)
                    LerpPart(character, "head",      -0.02, -0.25,  -8.0,  0.11, -0.22,   8.0, t)
                    LerpPart(character, "hair",      -0.06, -0.37, -10.0,  0.05, -0.34,  16.0, t)
                    LerpPart(character, "cape",      -0.12,  0.08,  20.0, -0.14,  0.10,  42.0, t)
                    LerpPart(character, "left_arm",  -0.38,  0.02,  42.0, -0.44,  0.08,  52.0, t)
                    LerpPart(character, "right_arm",  0.10,  0.02,  35.0,  0.42,  0.08, -56.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.35,  22.0, -0.34,  0.35,  32.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -18.0,  0.32,  0.34, -28.0, t)
                else
                    local t = (f - 13) / 13.0
                    LerpPart(character, "body",       0.07,  0.08,  22.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.11, -0.22,   8.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",       0.05, -0.34,  16.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.14,  0.10,  42.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.44,  0.08,  52.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.42,  0.08, -56.0,  0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.34,  0.35,  32.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.32,  0.34, -28.0,  0.18,  0.33,  -8.0, t)
                end

                if f == 7 then
                    PlaySkillSfx(player, SFX.vortex_slash)
                    TriggerScreenShake(6, 4, 8)
                    CreateProjectile(player, {
                        shader             = "wind_vortex",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.0,
                        y_offset_pct       = 0.035,
                        speed_x_pct        = 0.0,
                        speed_y_pct        = 0.0,
                        width_pct          = 0.145,
                        height_pct         = 0.135,
                        damage             = 0,
                        destroy_on_hit     = false,
                        lifetime           = 0.28,
                        scroll_speed       = 14.0,
                        color              = { 95, 235, 160 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, VORTEX_KNOCKBACK_X_PCT, VORTEX_KNOCKBACK_Y_PCT)
                PlaySkillSfx(attacker, SFX.vortex_hit)
                SetHitstop(4)
            end
        },

        royal_deflect = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Lance_Deflect",
            damage          = 0,
            startup_frames  = 2,
            active_frames   = 14,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.85,
            cooldown_time   = 2.6,
            is_counter      = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f <= 2 then
                    local t = f / 2.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0, -0.02,  0.02,  -5.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.00, -0.28,  -2.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.03, -0.40,  -2.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.08,  0.06,  14.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.24,  0.02, -24.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.24, -0.02, -52.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.22,  0.33,  12.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.22,  0.33, -12.0, t)
                elseif f <= 16 then
                    local sway = math.sin(f * 0.45) * 1.5
                    character:SetPartOffset("body",      -0.02,  0.02,  -5.0)
                    character:SetPartOffset("head",       0.00, -0.28,  -2.0)
                    character:SetPartOffset("hair",      -0.03, -0.40,  -2.0 + sway)
                    character:SetPartOffset("cape",      -0.08,  0.06,  16.0 + sway * 1.4)
                    character:SetPartOffset("left_arm",  -0.24,  0.02, -24.0)
                    character:SetPartOffset("right_arm",  0.24, -0.02, -52.0)
                    character:SetPartOffset("left_leg",  -0.22,  0.33,  12.0)
                    character:SetPartOffset("right_leg",  0.22,  0.33, -12.0)
                else
                    local t = (f - 16) / 12.0
                    LerpPart(character, "body",      -0.02,  0.02,  -5.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.00, -0.28,  -2.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",      -0.03, -0.40,  -2.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.08,  0.06,  16.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.24,  0.02, -24.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.24, -0.02, -52.0,  0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.33,  12.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.33, -12.0,  0.18,  0.33,  -8.0, t)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.deflect_stance)
                    SpawnVFX(player, {
                        preset       = "BlockSpark",
                        shader       = "lancer_deflect_barrier",
                        x_offset_pct = 0.02,
                        y_offset_pct = -0.01,
                        scale        = 1.45,
                        lifetime     = 0.28,
                        color        = { 90, 245, 170 }
                    })
                end

                if f >= 2 and f <= 16 then
                    local list = PhysicsEngine.ActiveProjectiles
                    if list ~= nil then
                        for i = 1, #list do
                            local p = list[i]
                            if p ~= nil and p.IsActive and p.Owner ~= player then
                                local dx = math.abs(p.PosX - player.PosX)
                                local dy = math.abs(p.PosY - player.PosY)
                                if dx < 110 and dy < 110 then
                                    local dmg = math.max(12, p.Damage)
                                    p:Destroy()

                                    SpawnVFX(player, { preset = "CounterFlash", scale = 1.1, color = { 120, 255, 185 } })
                                    SpawnVFX(player, {
                                        preset       = "Shockwave",
                                        shader       = "lancer_gale_burst",
                                        x_offset_pct = 0.03,
                                        y_offset_pct = -0.01,
                                        scale        = 1.15,
                                        lifetime     = 0.20,
                                        color        = { 115, 255, 185 }
                                    })
                                    PlaySkillSfx(player, SFX.deflect_reflect)
                                    SetHitstop(4)

                                    CreateProjectile(player, {
                                        shader        = "wind_vortex",
                                        x_offset_pct  = 0.05,
                                        y_offset_pct  = 0.0,
                                        speed_x_pct   = 0.62,
                                        width_pct     = 0.055,
                                        height_pct    = 0.075,
                                        damage        = dmg,
                                        hitStun       = 0.55,
                                        knockback_pct = 0.34,
                                        lifetime      = 2.0,
                                        scroll_speed  = 14.0,
                                        color         = { 110, 255, 175 }
                                    })
                                    break
                                end
                            end
                        end
                    end
                end
            end,
            on_counter = function(defender, attacker)
                local backDir = defender.FacingRight and -1 or 1
                defender:SetVelocityPct(backDir * DEFLECT_BACKSTEP_VEL_X_PCT, 0)
                ApplyHitForce(defender, attacker, DEFLECT_COUNTER_DAMAGE, DEFLECT_COUNTER_STUN, DEFLECT_KNOCKBACK_PCT)
                PlaySkillSfx(defender, SFX.deflect_counter)
                SpawnVFX(defender, { preset = "CounterFlash", spawn_at_target = true, scale = 1.1, color = { 120, 255, 185 } })
                SpawnVFX(defender, {
                    preset          = "Shockwave",
                    shader          = "lancer_gale_burst",
                    spawn_at_target = true,
                    scale           = 1.25,
                    lifetime        = 0.24,
                    color           = { 110, 255, 180 }
                })
                SetHitstop(6)
                TriggerScreenShake(8, 6, 10)
            end
        },

        gale_launcher = {
            input_trigger   = Keys.KeyTop,
            animation       = "Lance_Vertical_Poke",
            damage          = 14,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 5,
            recovery_frames = 11,
            hitbox          = { x_offset_pct = 0.15, y_offset_pct = -0.58, width_pct = 1.30, height_pct = 1.25 },
            hitStun         = 0.80,
            cooldown_time   = 1.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0,  0.00,  0.06,  10.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.02, -0.24,   2.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.02, -0.36,   4.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.09,  0.09,  16.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.36,  0.06,  24.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.18,  0.06,  12.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.24,  0.35,  18.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.24,  0.35, -18.0, t)
                elseif f <= 11 then
                    local t = (f - 6) / 5.0
                    LerpPart(character, "body",       0.00,  0.06,  10.0,  0.00, -0.05,  -8.0, t)
                    LerpPart(character, "head",       0.02, -0.24,   2.0, -0.01, -0.34,  -6.0, t)
                    LerpPart(character, "hair",      -0.02, -0.36,   4.0, -0.04, -0.46,  -8.0, t)
                    LerpPart(character, "cape",      -0.09,  0.09,  16.0, -0.08,  0.02,  -4.0, t)
                    LerpPart(character, "left_arm",  -0.36,  0.06,  24.0, -0.38,  0.02,  32.0, t)
                    LerpPart(character, "right_arm",  0.18,  0.06,  12.0,  0.22, -0.14, -138.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.35,  18.0, -0.16,  0.32,   6.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -18.0,  0.18,  0.32,  -6.0, t)
                else
                    local t = (f - 11) / 11.0
                    LerpPart(character, "body",       0.00, -0.05,  -8.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",      -0.01, -0.34,  -6.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",      -0.04, -0.46,  -8.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.08,  0.02,  -4.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.38,  0.02,  32.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.22, -0.14, -138.0, 0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.16,  0.32,   6.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.32,  -6.0,  0.18,  0.33,  -8.0, t)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.gale_cast_heavy)
                    PlaySkillSfx(player, SFX.gale_cast_wind)

                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "lancer_gale_burst",
                        x_offset_pct = 0.02,
                        y_offset_pct = 0.04,
                        scale        = 1.35,
                        lifetime     = 0.28,
                        color        = { 95, 248, 172 }
                    })
                    SpawnVFX(player, {
                        preset       = "HitSpark",
                        x_offset_pct = 0.02,
                        y_offset_pct = -0.14,
                        scale        = 0.95,
                        lifetime     = 0.20,
                        color        = { 180, 255, 215 }
                    })

                    CreateProjectile(player, {
                        shader             = "wind_tornado",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.015,
                        y_offset_pct       = -0.10,
                        speed_x_pct        = 0.0,
                        speed_y_pct        = 0.0,
                        width_pct          = 0.085,
                        height_pct         = 0.25,
                        damage             = 0,
                        destroy_on_hit     = false,
                        lifetime           = 0.36,
                        scroll_speed       = 13.0,
                        color              = { 95, 240, 165 },
                        trajectory         = function(proj, pDt)
                            proj.Material:SetFloat("u_Progress", proj.ElapsedTime / proj.Lifetime)
                        end
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, GALE_LAUNCH_X_PCT, GALE_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.gale_hit)
                SetHitstop(5)
                TriggerScreenShake(4, 10, 8)
            end
        },

        sky_crescent = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Lance_Sky",
            damage          = 22,
            attack_height   = "overhead",
            startup_frames  = 6,
            active_frames   = 7,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.50, y_offset_pct = -0.55, width_pct = 2.05, height_pct = 1.35 },
            hitStun         = 0.85,
            cooldown_time   = 2.6,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0,  0.02,  0.06,  14.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.05, -0.24,   4.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0,  0.01, -0.36,   6.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.10,  0.08,  18.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.34,  0.06,  28.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.24,  0.08,  18.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.26,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.24,  0.35, -20.0, t)
                elseif f <= 13 then
                    local t = (f - 6) / 7.0
                    LerpPart(character, "body",       0.02,  0.06,  14.0, -0.02, -0.03, -10.0, t)
                    LerpPart(character, "head",       0.05, -0.24,   4.0,  0.00, -0.32,  -6.0, t)
                    LerpPart(character, "hair",       0.01, -0.36,   6.0, -0.05, -0.44, -10.0, t)
                    LerpPart(character, "cape",      -0.10,  0.08,  18.0, -0.12,  0.02,  26.0, t)
                    LerpPart(character, "left_arm",  -0.34,  0.06,  28.0, -0.40,  0.02,  36.0, t)
                    LerpPart(character, "right_arm",  0.24,  0.08,  18.0,  0.28, -0.12, -124.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.35,  22.0, -0.18,  0.32,   8.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -20.0,  0.20,  0.32, -10.0, t)
                else
                    local t = (f - 13) / 14.0
                    LerpPart(character, "body",      -0.02, -0.03, -10.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.00, -0.32,  -6.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",      -0.05, -0.44, -10.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.12,  0.02,  26.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.40,  0.02,  36.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.28, -0.12, -124.0, 0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.32,   8.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.20,  0.32, -10.0,  0.18,  0.33,  -8.0, t)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.crescent_slash)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        shader       = "lancer_crescent_arc",
                        x_offset_pct = 0.055,
                        y_offset_pct = -0.075,
                        scale        = 1.05,
                        lifetime     = 0.26,
                        rotation     = -8,
                        color        = { 85, 245, 165 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, SKY_CRESCENT_LAUNCH_X_PCT, SKY_CRESCENT_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.crescent_hit)
                SetHitstop(5)
                TriggerScreenShake(6, 10, 10)
            end
        },

        tempest_shot = {
            input_trigger   = Keys.KeyTop + Keys.KeyBottom,
            animation       = "Lance_Tempest",
            damage          = 0,
            startup_frames  = 9,
            active_frames   = 4,
            recovery_frames = 12,
            cooldown_time   = 3.0,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f <= 9 then
                    local t = f / 9.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0, -0.06,  0.03, -12.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0, -0.03, -0.27,  -5.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.08, -0.39,  -8.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.14,  0.06,  24.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.26,  0.02, -18.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.12,  0.04,  28.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.25,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.22,  0.34, -14.0, t)
                elseif f <= 13 then
                    local t = (f - 9) / 4.0
                    LerpPart(character, "body",      -0.06,  0.03, -12.0,  0.07,  0.04,  16.0, t)
                    LerpPart(character, "head",      -0.03, -0.27,  -5.0,  0.10, -0.26,   5.0, t)
                    LerpPart(character, "hair",      -0.08, -0.39,  -8.0,  0.05, -0.38,  10.0, t)
                    LerpPart(character, "cape",      -0.14,  0.06,  24.0, -0.12,  0.06,  30.0, t)
                    LerpPart(character, "left_arm",  -0.26,  0.02, -18.0, -0.40,  0.05,  36.0, t)
                    LerpPart(character, "right_arm",  0.12,  0.04,  28.0,  0.44,  0.00, -78.0, t)
                    LerpPart(character, "left_leg",  -0.25,  0.34,  18.0, -0.30,  0.34,  26.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.34, -14.0,  0.28,  0.34, -22.0, t)
                else
                    local t = (f - 13) / 12.0
                    LerpPart(character, "body",       0.07,  0.04,  16.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.10, -0.26,   5.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",       0.05, -0.38,  10.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.12,  0.06,  30.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.40,  0.05,  36.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.44,  0.00, -78.0,  0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.34,  26.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34, -22.0,  0.18,  0.33,  -8.0, t)
                end

                if f == 9 then
                    PlaySkillSfx(player, SFX.tempest_fire)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "lancer_gale_burst",
                        x_offset_pct = 0.065,
                        y_offset_pct = -0.02,
                        scale        = 1.05,
                        lifetime     = 0.22,
                        color        = { 90, 245, 170 }
                    })
                    CreateProjectile(player, {
                        shader             = "wind_vortex",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.08,
                        y_offset_pct       = -0.02,
                        speed_x_pct        = 0.36,
                        width_pct          = 0.075,
                        height_pct         = 0.115,
                        damage             = 16,
                        hitStun            = 0.50,
                        knockback_pct      = 0.28,
                        is_blockbreak      = true,
                        lifetime           = 2.4,
                        scroll_speed       = 12.0,
                        color              = { 85, 235, 155 },
                        on_blockbreak      = function(owner, target)
                            PlaySkillSfx(owner, SFX.tempest_break)
                        end
                    })
                end
            end
        },

        dragoon_dive = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation         = "Lance_Dive",
            damage            = 18,
            attack_height     = "overhead",
            startup_frames    = 8,
            active_frames     = 10,
            recovery_frames   = 16,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 15,
            hitbox            = { x_offset_pct = 0.45, y_offset_pct = 0.05, width_pct = 1.55, height_pct = 0.85 },
            hitStun           = 0.65,
            cooldown_time     = 8.0,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame
                AnchorLance(character)

                if f == 1 then
                    character.CustomData["dive_landed"] = 0
                    character.CustomData["dive_land_frame"] = 18
                    player.IsGrounded = false
                    player:SetVelocityPct(dir * 0.26, DRAGOON_LEAP_VEL_Y_PCT)
                    PlaySkillSfx(player, SFX.dragoon_leap)
                    SpawnVFX(player, { preset = "Dust", scale = 1.1 })
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "lancer_gale_burst",
                        x_offset_pct = 0.00,
                        y_offset_pct = 0.06,
                        scale        = 1.15,
                        lifetime     = 0.22,
                        color        = { 90, 245, 170 }
                    })
                elseif f == 8 then
                    player:SetVelocityPct(dir * DRAGOON_DIVE_VEL_X_PCT, DRAGOON_DIVE_VEL_Y_PCT)
                elseif f >= 9 and f <= 18 and (character.CustomData["dive_landed"] or 0) == 0 then
                    if player.IsGrounded or f == 16 then
                        character.CustomData["dive_landed"] = 1
                        character.CustomData["dive_land_frame"] = f
                        player:SetVelocityPct(0, 0)

                        TriggerScreenShake(12, 16, 16)
                        PlaySkillSfx(player, SFX.dragoon_slam, {
                            duck_world    = 0.08,
                            duck_frames   = 12,
                            duck_recovery = 0.50
                        })
                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "lancer_dive_impact",
                            x_offset_pct = 0.03,
                            y_offset_pct = 0.04,
                            scale        = 1.45,
                            lifetime     = 0.38,
                            color        = { 85, 248, 165 }
                        })
                        SpawnVFX(player, { preset = "Dust", scale = 1.4 })

                        local tickAcc = 0.0
                        CreateProjectile(player, {
                            shader             = "wind_vortex",
                            rotate_to_velocity = false,
                            x_offset_pct       = 0.05,
                            y_offset_pct       = -0.04,
                            speed_x_pct        = 0.0,
                            speed_y_pct        = 0.0,
                            width_pct          = 0.20,
                            height_pct         = 0.26,
                            damage             = 4,
                            hitStun            = 0.22,
                            knockback_pct      = 0.0,
                            is_blockbreak      = true,
                            destroy_on_hit     = false,
                            lifetime           = 1.55,
                            scroll_speed       = 15.0,
                            color              = { 80, 240, 155 },
                            trajectory         = function(proj, pDt)
                                local target = proj.Target
                                if target ~= nil then
                                    local dx = proj.PosX - target.PosX
                                    local dy = proj.PosY - target.PosY
                                    local dist = math.sqrt(dx * dx + dy * dy)
                                    if dist > 8.0 and dist < DRAGOON_VORTEX_RADIUS_PX then
                                        local pullX = (dx / dist) * 0.34
                                        local pullY = (dy / dist) * 0.22
                                        target:SetVelocityPct(pullX, pullY)
                                    end
                                end

                                tickAcc = tickAcc + pDt
                                if tickAcc >= 0.28 then
                                    tickAcc = 0.0
                                    proj:ResetHit()
                                end
                            end,
                            on_hit             = function(owner, hit_player, proj)
                                ApplyHitForce(owner, hit_player, 4, 0.22, 0.0)
                                PlaySkillSfx(owner, SFX.dragoon_vortex_dot)
                            end
                        })
                    end
                end

                local landed = (character.CustomData["dive_landed"] or 0) == 1
                if f <= 8 then
                    -- Vaulting high tuck
                    local t = f / 8.0
                    LerpPart(character, "body",       0.00,  0.02,   3.0, -0.03, -0.02, -10.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.00, -0.31,  -6.0, t)
                    LerpPart(character, "hair",      -0.01, -0.40,   0.0, -0.04, -0.43,   4.0, t)
                    LerpPart(character, "cape",      -0.06,  0.06,   5.0, -0.10,  0.10,  22.0, t)
                    LerpPart(character, "left_arm",  -0.35,  0.04,  14.0, -0.38,  0.02,  28.0, t)
                    LerpPart(character, "right_arm",  0.32,  0.04, -16.0,  0.22, -0.12, -125.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.33,   8.0, -0.20,  0.26,  24.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.33,  -8.0,  0.20,  0.24, -26.0, t)
                elseif f <= 18 and not landed then
                    -- Steep forward-pitched dragoon dive
                    local t = (f - 8) / 10.0
                    LerpPart(character, "body",      -0.03, -0.02, -10.0,  0.10,  0.03,  26.0, t)
                    LerpPart(character, "head",       0.00, -0.31,  -6.0,  0.16, -0.24,  12.0, t)
                    LerpPart(character, "hair",      -0.04, -0.43,   4.0,  0.10, -0.36,  22.0, t)
                    LerpPart(character, "cape",      -0.10,  0.10,  22.0, -0.16,  0.02,  46.0, t)
                    LerpPart(character, "left_arm",  -0.38,  0.02,  28.0, -0.42,  0.00,  44.0, t)
                    LerpPart(character, "right_arm",  0.22, -0.12, -125.0, 0.44,  0.04, -32.0, t)
                    LerpPart(character, "left_leg",  -0.20,  0.26,  24.0, -0.28,  0.30,  34.0, t)
                    LerpPart(character, "right_leg",  0.20,  0.24, -26.0,  0.24,  0.32, -22.0, t)
                else
                    -- Landed crater kneel -> heroic recovery rise
                    local landFrame = character.CustomData["dive_land_frame"] or 16
                    local t = Clamp((f - landFrame) / math.max(1.0, 34.0 - landFrame), 0.0, 1.0)
                    LerpPart(character, "body",       0.06,  0.08,  20.0,  0.00,  0.02,   3.0, t)
                    LerpPart(character, "head",       0.10, -0.22,   8.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "hair",       0.05, -0.34,  14.0, -0.01, -0.40,   0.0, t)
                    LerpPart(character, "cape",      -0.12,  0.10,  34.0, -0.06,  0.06,   5.0, t)
                    LerpPart(character, "left_arm",  -0.38,  0.08,  34.0, -0.35,  0.04,  14.0, t)
                    LerpPart(character, "right_arm",  0.38,  0.06, -34.0,  0.32,  0.04, -16.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.35,  26.0, -0.18,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.35, -24.0,  0.18,  0.33,  -8.0, t)
                end
            end,
            on_blockbreak = function(attacker, defender)
                ApplyHitForce(attacker, defender, 22, 0.85, 0.10)
                PlaySkillSfx(attacker, SFX.dragoon_break)
            end
        }
    }
}

return Character
