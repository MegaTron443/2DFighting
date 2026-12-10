local SFX = {
    -- Shared / Stance VFX
    heavy_slash       = { sound = "cosmic_heavy_slash",       pitch = 0.90, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    heavy_upper_slash = { sound = "cosmic_heavy_slash",       pitch = 0.96, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    light_slash       = { sound = "cosmic_light_slash",       pitch = 1.03, volume = 0.74, pitch_jitter = 0.06, volume_jitter = 0.05 },
    heavy_hit         = { sound = "gravity_heavy_hit",        pitch = 0.92, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },
    light_hit         = { sound = "gravity_light_hit",        pitch = 1.02, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },

    -- Stance Switch
    to_light_stance   = { sound = "gravity_to_light",         pitch = 1.02, volume = 0.85, pitch_jitter = 0.03, volume_jitter = 0.04 },
    to_heavy_stance   = { sound = "gravity_to_heavy",         pitch = 0.92, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Gravity Upper
    heavy_upper_hit   = { sound = "gravity_upper_hit",        pitch = 0.94, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.05 },
    light_upper_cast  = { sound = "prism_chime",              pitch = 1.02, volume = 0.74, pitch_jitter = 0.02, volume_jitter = 0.04 },
    light_upper_drop  = { sound = "gravity_anchor_drop",      pitch = 0.98, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    light_upper_hit   = { sound = "gravity_slam_impact",      pitch = 0.98, volume = 0.88, pitch_jitter = 0.06, volume_jitter = 0.06 },

    -- Event Horizon
    heavy_wave_fire   = { sound = "void_rumble",              pitch = 0.96, volume = 0.84, pitch_jitter = 0.03, volume_jitter = 0.05 },
    light_orb_fire    = { sound = "gravity_orb_cast",         pitch = 0.98, volume = 0.85, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Anchor Counter
    parry_stance      = { sound = "gravity_parry_stance",     pitch = 0.94, volume = 0.80, pitch_jitter = 0.03, volume_jitter = 0.04 },
    counter_parry     = { sound = "combat_counter",           pitch = 0.96, volume = 0.94, pitch_jitter = 0.02, volume_jitter = 0.04 },
    counter_slam      = { sound = "gravity_slam_impact",      pitch = 0.90, volume = 0.96, pitch_jitter = 0.06, volume_jitter = 0.06 },
    light_pull_cast   = { sound = "cosmic_recall",            pitch = 0.88, volume = 0.86, pitch_jitter = 0.03, volume_jitter = 0.05 },
    light_pull_hit    = { sound = "gravity_pull_hit",         pitch = 0.98, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Collapse Execution (Ultimate)
    heavy_ult_hit     = { sound = "gravity_slam_impact",      pitch = 0.88, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06 },
    heavy_ult_execute = { sound = "gravity_collapse_execute", pitch = 0.88, volume = 1.00, pitch_jitter = 0.06, volume_jitter = 0.06 },
    light_ult_pulse   = { sound = "cosmic_sub_drop",          pitch = 0.94, volume = 0.92, pitch_jitter = 0.06, volume_jitter = 0.06 },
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

local function AnchorSwords(character)
    character:SetPartOffset("sword",   0.62, 0.16, -62.0)
    character:SetPartOffset("sword_2", 0.62, 0.16, -62.0)
end

local COUNTER_UPFLING_Y_PCT     = -0.88
local COUNTER_SLAM_VEL_Y_PCT    = 1.65
local AIR_PULL_SLAM_VEL_Y_PCT   = 1.55
local COLLAPSE_DASH_VEL_X_PCT   = 1.05
local LIGHT_PULL_VEL_X_PCT      = 0.52
local LIGHT_ULT_PUSH_VEL_X_PCT  = 0.68
local LIGHT_ULT_RADIUS_PX       = 340.0

local function ApplySkillStats(skill, cfg)
    if skill == nil then return end
    if cfg.clip     then skill.AnimationClipName = cfg.clip     end
    if cfg.damage   then skill.Damage            = cfg.damage   end
    if cfg.startup  then skill.StartupFrames     = cfg.startup  end
    if cfg.active   then skill.ActiveFrames      = cfg.active   end
    if cfg.recovery then skill.RecoveryFrames    = cfg.recovery end
    if cfg.hitstun  then skill.HitStun           = cfg.hitstun  end
    if cfg.cooldown then skill.CooldownTime      = cfg.cooldown end
    if cfg.hb       then skill:SetHitbox(cfg.hb[1], cfg.hb[2], cfg.hb[3], cfg.hb[4]) end
end

local function SpawnCosmicSlashTrail(player, isHeavy, isUpper)
    local r, g, b = isHeavy and 185 or 110, isHeavy and 65 or 225, 255
    local scale   = isHeavy and 1.35 or 0.90

    SpawnVFX(player, {
        preset       = "SlashArc",
        x_offset_pct = isHeavy and 0.055 or 0.045,
        y_offset_pct = isUpper and -0.04 or 0.01,
        scale        = scale,
        lifetime     = isHeavy and 0.24 or 0.16,
        flip_y       = isUpper,
        rotation     = isUpper and -12 or 8,
        color        = { r, g, b }
    })

    if isHeavy then
        PlaySkillSfx(player, isUpper and SFX.heavy_upper_slash or SFX.heavy_slash)
    else
        PlaySkillSfx(player, SFX.light_slash)
    end
end

local function SetStance(character, stance)
    character.CustomData["stance"] = stance
    character:SetShaderFloat("u_Stance", stance)

    local sNormal  = character.Skills["Normal_Slash"]
    local sUpper   = character.Skills["Gravity_Upper"]
    local sShoot   = character.Skills["Event_Horizon"]
    local sCounter = character.Skills["Anchor_Counter"]
    local sUlt     = character.Skills["Collapse_Execution"]

    if stance == 0 then
        character.WalkSpeedPct = 0.20
        character.GravityPct   = 1.50
        character:SetPartVisible("sword", true)
        character:SetPartVisible("sword_2", true)
        character:SetPartShaderColor("sword",     "u_GlowColor", 195, 110, 255)
        character:SetPartShaderColor("sword_2",   "u_GlowColor", 195, 110, 255)
        character:SetPartShaderColor("head",      "u_GlowColor", 175, 95,  255)
        character:SetPartShaderColor("body",      "u_GlowColor", 190, 105, 255)
        character:SetPartShaderColor("hat",       "u_GlowColor", 190, 105, 255)
        character:SetPartShaderColor("left_leg",  "u_GlowColor", 190, 105, 255)
        character:SetPartShaderColor("right_leg", "u_GlowColor", 190, 105, 255)

        ApplySkillStats(sNormal, {
            clip = "Heavy_Overhead", damage = 24, startup = 12, active = 5, recovery = 13,
            hitstun = 0.42, cooldown = 0.55, hb = { 0.45, -0.04, 2.05, 0.85 }
        })
        ApplySkillStats(sUpper, {
            clip = "Upper_Slash", damage = 20, startup = 8, active = 5, recovery = 13,
            hitstun = 0.50, cooldown = 2.40, hb = { 0.45, -0.40, 1.75, 1.15 }
        })
        ApplySkillStats(sShoot, {
            clip = "Heavy_Overhead", damage = 18, startup = 13, active = 4, recovery = 14,
            hitstun = 0.38, cooldown = 2.10, hb = { 0.45, -0.04, 2.05, 0.82 }
        })
        ApplySkillStats(sCounter, {
            clip = "Anchor_Parry", damage = 0, startup = 2, active = 16, recovery = 13,
            hitstun = 0.70, cooldown = 2.60, hb = { 0.0, 0.0, 0.0, 0.0 }
        })
        ApplySkillStats(sUlt, {
            clip = "Stab_Thrust", damage = 38, startup = 8, active = 9, recovery = 16,
            hitstun = 0.75, cooldown = 8.00, hb = { 0.50, 0.22, 2.30, 0.55 }
        })
    else
        character.WalkSpeedPct = 0.36
        character.GravityPct   = 0.92
        character:SetPartVisible("sword", true)
        character:SetPartVisible("sword_2", false)
        character:SetPartShaderColor("sword",     "u_GlowColor", 130, 225, 255)
        character:SetPartShaderColor("head",      "u_GlowColor", 115, 230, 255)
        character:SetPartShaderColor("body",      "u_GlowColor", 120, 225, 255)
        character:SetPartShaderColor("hat",       "u_GlowColor", 120, 225, 255)
        character:SetPartShaderColor("left_leg",  "u_GlowColor", 120, 225, 255)
        character:SetPartShaderColor("right_leg", "u_GlowColor", 120, 225, 255)

        ApplySkillStats(sNormal, {
            clip = "Light_Slash", damage = 10, startup = 5, active = 3, recovery = 6,
            hitstun = 0.26, cooldown = 0.34, hb = { 0.45, 0.22, 1.45, 0.52 }
        })
        ApplySkillStats(sUpper, {
            clip = "Upper_Slash", damage = 10, startup = 6, active = 4, recovery = 9,
            hitstun = 0.45, cooldown = 1.30, hb = { 0.40, -0.20, 1.35, 0.85 }
        })
        ApplySkillStats(sShoot, {
            clip = "Light_Slash", damage = 8, startup = 6, active = 3, recovery = 8,
            hitstun = 0.24, cooldown = 1.60, hb = { 0.45, 0.22, 1.35, 0.50 }
        })
        ApplySkillStats(sCounter, {
            clip = "Light_Slash", damage = 8, startup = 8, active = 3, recovery = 11,
            hitstun = 0.30, cooldown = 2.10, hb = { 0.40, 0.22, 1.25, 0.50 }
        })
        ApplySkillStats(sUlt, {
            clip = "Ground_Stab", damage = 0, startup = 8, active = 18, recovery = 10,
            hitstun = 0.55, cooldown = 7.50, hb = { 0.0, 0.0, 0.0, 0.0 }
        })
    end
end

local Character = {
    name = "GravitySamurai",
    description = [[
DUAL-STANCE COSMIC BLADEMASTER
Shifts between Heavy (Combined Odachi) and Lightweight (Split Gravity) stances.

HEAVY STANCE (Combined Blades):
- Normal Slash (Right): Slow, high-damage overhead cleave.
- Gravity Upper (Top): Block-breaking rising slash that inflicts low gravity.
- Event Horizon (Left): Heavy overhead slash + forward wave (45 deg downward in air).
- Anchor Counter (Bottom): Parry stance that launches high then slams down.
- Collapse Execution (Top+Bottom): Armored stab dash; executes foes at or below 20 HP.

LIGHTWEIGHT STANCE (Low Gravity + High Speed):
- Normal Slash (Right): Rapid low-damage slash.
- Gravity Upper (Top): Summons block-crushing drop above foe; forces crouch & grounds aerial foes.
- Event Horizon (Left): Slow forward gravity orb that pulls foes in and deals tick damage.
- Anchor Counter (Bottom): Summons projectile behind foe that pulls them in with long stun.
- Collapse Execution (Top+Bottom): Ground stab emitting 5 repulsive sphere pulses that push foes away.

Stance Switch (Top+Right): Swaps between Heavy and Lightweight stances.
]],

    physics = {
        width_pct      = 0.055,
        height_pct     = 0.21,
        walk_speed_pct = 0.20,
        jump_force_pct = -0.66,
        gravity_pct    = 1.50,
        friction       = 0.84
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 45, 38, 65 },
        shader       = "gravity_ink",

        parts = {
            left_leg = {
                sprite_sheet    = "Assets/Characters/gravity/left_leg.png",
                shader          = "gravity_ink",
                z_order         = 1,
                x_offset_pct    = -0.24,
                y_offset_pct    = 0.34,
                width_pct       = 0.30,
                height_pct      = 0.31,
                rotation        = 10,
                color           = { 42, 46, 62 },
                secondary_color = { 18, 20, 30 },
                glow_color      = { 255, 175, 70 }
            },
            right_leg = {
                sprite_sheet    = "Assets/Characters/gravity/right_leg.png",
                shader          = "gravity_ink",
                z_order         = 1,
                x_offset_pct    = 0.24,
                y_offset_pct    = 0.34,
                width_pct       = 0.30,
                height_pct      = 0.31,
                rotation        = -10,
                color           = { 42, 46, 62 },
                secondary_color = { 18, 20, 30 },
                glow_color      = { 255, 175, 70 }
            },
            body = {
                sprite_sheet    = "Assets/Characters/gravity/body.png",
                shader          = "gravity_ink",
                z_order         = 2,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.02,
                width_pct       = 0.96,
                height_pct      = 0.43,
                rotation        = 4,
                color           = { 68, 52, 118 },
                secondary_color = { 24, 22, 44 },
                glow_color      = { 255, 185, 75 }
            },
            head = {
                sprite_sheet    = "Assets/Characters/gravity/head.png",
                shader          = "gravity_ink",
                z_order         = 3,
                x_offset_pct    = 0.03,
                y_offset_pct    = -0.27,
                width_pct       = 0.56,
                height_pct      = 0.18,
                glow_color      = { 175, 95, 255 }
            },
            hat = {
                sprite_sheet    = "Assets/Characters/gravity/hat.png",
                shader          = "gravity_ink",
                z_order         = 4,
                x_offset_pct    = 0.02,
                y_offset_pct    = -0.37,
                width_pct       = 1.52,
                height_pct      = 0.17,
                rotation        = -4,
                color           = { 34, 36, 52 },
                secondary_color = { 14, 15, 24 },
                glow_color      = { 255, 190, 85 }
            },
            sword = {
                sprite_sheet    = "Assets/Characters/gravity/sword_1.png",
                shader          = "gravity_ink",
                z_order         = 5,
                is_socket       = true,
                visible         = true,
                x_offset_pct    = 0.62,
                y_offset_pct    = 0.16,
                width_pct       = 1.38,
                height_pct      = 0.72,
                rotation        = -62,
                color           = { 58, 64, 82 },
                secondary_color = { 20, 22, 32 },
                glow_color      = { 195, 105, 255 }
            },
            sword_2 = {
                sprite_sheet    = "Assets/Characters/gravity/sword_2.png",
                shader          = "gravity_ink",
                z_order         = 6,
                is_socket       = true,
                visible         = true,
                x_offset_pct    = 0.62,
                y_offset_pct    = 0.16,
                width_pct       = 1.38,
                height_pct      = 0.72,
                rotation        = -62,
                color           = { 180, 75, 255 },
                glow_color      = { 195, 90, 255 }
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Heavy Overhead (12 + 3 + 3 + 12 = 30)
        Heavy_Overhead = {
            keyframes = {
                { frame = 0, duration = 12, afterimage = false, weapon_x = -0.42, weapon_y = -0.46, weapon_angle = -64 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.28, weapon_y = -0.20, weapon_angle =  16 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.46, weapon_y =  0.12, weapon_angle =  84 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.30, weapon_y =  0.18, weapon_angle =  92 }
            }
        },

        -- Light Slash (5 + 3 + 6 = 14)
        Light_Slash = {
            keyframes = {
                { frame = 0, duration = 5, afterimage = false, weapon_x = -0.22, weapon_y = -0.12, weapon_angle = -22 },
                { frame = 0, duration = 3, afterimage = true,  weapon_x =  0.42, weapon_y =  0.04, weapon_angle =  64 },
                { frame = 0, duration = 6, afterimage = false, weapon_x =  0.18, weapon_y =  0.10, weapon_angle =  74 }
            }
        },

        -- Upper Slash (8 + 3 + 2 + 13 = 26)
        Upper_Slash = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x =  0.14, weapon_y =  0.28, weapon_angle = 108 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.40, weapon_y = -0.18, weapon_angle =  12 },
                { frame = 0, duration = 2,  afterimage = true,  weapon_x =  0.26, weapon_y = -0.46, weapon_angle = -52 },
                { frame = 0, duration = 13, afterimage = false, weapon_x =  0.14, weapon_y = -0.36, weapon_angle = -36 }
            }
        },

        -- Heavy Execution Stab Thrust (8 + 9 + 16 = 33, horizontal angle total -48°)
        Stab_Thrust = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.42, weapon_y = 0.04, weapon_angle = 14 },
                { frame = 0, duration = 9,  afterimage = true,  weapon_x =  0.62, weapon_y = 0.02, weapon_angle = 14 },
                { frame = 0, duration = 16, afterimage = false, weapon_x =  0.24, weapon_y = 0.06, weapon_angle = 14 }
            }
        },

        -- Light Ground Stab (8 + 18 + 10 = 36, straight downward plunge total +42°)
        Ground_Stab = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.04, weapon_y = -0.34, weapon_angle = 104 },
                { frame = 0, duration = 18, afterimage = true,  weapon_x =  0.02, weapon_y =  0.34, weapon_angle = 104 },
                { frame = 0, duration = 10, afterimage = false, weapon_x =  0.02, weapon_y =  0.18, weapon_angle = 104 }
            }
        },

        -- Heavy Anchor Counter Parry Guard (2 + 16 + 13 = 31)
        Anchor_Parry = {
            keyframes = {
                { frame = 0, duration = 2,  afterimage = false, weapon_x = -0.24, weapon_y = -0.10, weapon_angle = -38 },
                { frame = 0, duration = 16, afterimage = false, weapon_x = -0.22, weapon_y = -0.12, weapon_angle = -44 },
                { frame = 0, duration = 13, afterimage = false, weapon_x = -0.08, weapon_y = -0.04, weapon_angle = -18 }
            }
        },

        -- Stance Switch Burst Cut (5 + 4 + 7 = 16)
        Stance_Shift = {
            keyframes = {
                { frame = 0, duration = 5, afterimage = false, weapon_x = -0.30, weapon_y = -0.08, weapon_angle = -30 },
                { frame = 0, duration = 4, afterimage = true,  weapon_x =  0.36, weapon_y =  0.04, weapon_angle =  48 },
                { frame = 0, duration = 7, afterimage = false, weapon_x =  0.12, weapon_y =  0.06, weapon_angle =  20 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["stance"] == nil then
            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("hat",       "u_PartMode", 3.0)
            character:SetPartShaderFloat("sword",     "u_PartMode", 4.0)
            character:SetPartShaderFloat("sword_2",   "u_PartMode", 5.0)

            SetStance(character, 0)

            character:SetPartShaderVec2("sword", "u_SingularityUV", 0.21, 0.21)
            character:SetPartShaderFloat("sword", "u_SingularityScale", 0.24)
            character:SetPartShaderFloat("sword", "u_SingularityAngle", 0.75)

            character:SetPartShaderVec2("left_leg", "u_SingularityUV", 0.50, 0.90)
            character:SetPartShaderFloat("left_leg", "u_SingularityScale", 0.42)
            character:SetPartShaderFloat("left_leg", "u_SingularityAngle", 0.0)

            character:SetPartShaderVec2("right_leg", "u_SingularityUV", 0.50, 0.90)
            character:SetPartShaderFloat("right_leg", "u_SingularityScale", 0.42)
            character:SetPartShaderFloat("right_leg", "u_SingularityAngle", 0.0)

            character:SetPartShaderFloat("body",    "u_SingularityScale", 0.0)
            character:SetPartShaderFloat("head",    "u_SingularityScale", 0.0)
            character:SetPartShaderFloat("hat",     "u_SingularityScale", 0.0)
            character:SetPartShaderFloat("sword_2", "u_SingularityScale", 0.0)

            character:SetShaderFloat("u_ParallaxStrength", 0.16)
            character:SetShaderFloat("u_SpaceScrollSpeed", 0.03)
        end

        character:SetShaderVec2("u_CharacterPos", player.PosX, player.PosY)
        character:SetShaderVec2("u_CharacterVelocity", player.Velocity.X, player.Velocity.Y)

        local targetArmor = character.IsHyperArmorActive and 1.0 or 0.0
        local curArmor = character.CustomData["armor_flash"] or 0.0
        curArmor = curArmor + (targetArmor - curArmor) * math.min(1.0, dt * 24.0)
        character.CustomData["armor_flash"] = curArmor
        character:SetShaderFloat("u_ArmorFlash", curArmor)

        local targetFlare = (character.ActiveSkill ~= nil) and 1.35 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 12.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        if character.ActiveSkill == nil then
            local stance = character.CustomData["stance"] or 0
            local speedX = math.abs(player.Velocity.X)
            local isWalking = player.IsGrounded and speedX > 15.0
            local breathe = math.sin(animT * 3.5) * 0.013

            if not player.IsGrounded then
                local airBlend = Clamp((player.Velocity.Y + 320.0) / 640.0, 0.0, 1.0)
                local headY = Lerp(-0.29, -0.26, SmoothStep(airBlend))
                LerpPart(character, "body",       0.00,  0.00,  -4.0,  0.03,  0.03,  10.0, airBlend)
                LerpPart(character, "head",       0.02, -0.29,  -3.0,  0.05, -0.26,   4.0, airBlend)
                LerpPart(character, "hat",        0.01, -0.40,  -7.0,  0.04, -0.37,  -1.0, airBlend)
                LerpPart(character, "left_leg",  -0.20,  0.30,  18.0, -0.26,  0.34,  24.0, airBlend)
                LerpPart(character, "right_leg",  0.22,  0.27, -20.0,  0.24,  0.32, -16.0, airBlend)
                local swRot = Lerp(-68.0, -52.0, SmoothStep(airBlend))
                character:SetPartOffset("sword",   0.60, 0.14, swRot)
                character:SetPartOffset("sword_2", 0.60, 0.14, swRot)
            elseif player.IsCrouching then
                character:SetPartOffset("body",       0.02,  0.04,  14.0)
                character:SetPartOffset("head",       0.06, -0.25,   2.0)
                character:SetPartOffset("hat",        0.05, -0.36, -10.0)
                character:SetPartOffset("left_leg",  -0.30,  0.34,  22.0)
                character:SetPartOffset("right_leg",  0.30,  0.34, -22.0)
                character:SetPartOffset("sword",      0.55,  0.22, -38.0)
                character:SetPartOffset("sword_2",    0.55,  0.22, -38.0)
            elseif isWalking then
                if stance == 1 then
                    -- Weightless astral hover-stride
                    local hover = math.sin(animT * 5.0) * 0.018
                    local headY = -0.27 + hover * 0.8
                    character:SetPartOffset("body",       0.03,  0.00 + hover, 13.0)
                    character:SetPartOffset("head",       0.06,  headY,         2.0)
                    character:SetPartOffset("hat",        0.05,  headY - 0.11, -10.0)
                    character:SetPartOffset("left_leg",  -0.25,  0.31 + hover,  24.0)
                    character:SetPartOffset("right_leg",  0.20,  0.29 + hover,  -4.0)
                    character:SetPartOffset("sword",      0.56,  0.16 + hover, -50.0)
                    character:SetPartOffset("sword_2",    0.56,  0.16 + hover, -50.0)
                else
                    -- Heavy imposing samurai march
                    local stride = math.sin(animT * 12.0)
                    local bob = math.abs(stride) * 0.012
                    local headY = -0.27 - bob * 0.5
                    character:SetPartOffset("body",       0.01,  0.02 - bob, 8.0)
                    character:SetPartOffset("head",       0.04,  headY,      1.0)
                    character:SetPartOffset("hat",        0.03,  headY - 0.11, -7.0)
                    character:SetPartOffset("left_leg",  -0.18 - stride * 0.17, 0.34,  stride * 22.0)
                    character:SetPartOffset("right_leg",  0.18 + stride * 0.17, 0.34, -stride * 22.0)
                    character:SetPartOffset("sword",      0.62,  0.16 - bob * 0.5, -62.0 + math.sin(animT * 6.0) * 2.5)
                    character:SetPartOffset("sword_2",    0.62,  0.16 - bob * 0.5, -62.0 + math.sin(animT * 6.0) * 2.5)
                end
            else
                if stance == 1 then
                    -- Lightweight floating poise
                    local floatY = math.sin(animT * 4.2) * 0.018
                    local headY = -0.27 + floatY * 1.1
                    character:SetPartOffset("body",       0.01,  0.00 + floatY,  6.0)
                    character:SetPartOffset("head",       0.04,  headY,          0.0)
                    character:SetPartOffset("hat",        0.03,  headY - 0.11,  -6.0)
                    character:SetPartOffset("left_leg",  -0.23,  0.31 + floatY * 0.7,  14.0)
                    character:SetPartOffset("right_leg",  0.23,  0.30 + floatY * 0.7, -14.0)
                    local swordTilt = -54.0 + math.sin(animT * 2.6) * 3.5
                    character:SetPartOffset("sword",      0.60,  0.15 + floatY, swordTilt)
                    character:SetPartOffset("sword_2",    0.60,  0.15 + floatY, swordTilt)
                else
                    -- Heavy grounded samurai stance
                    local headY = -0.27 + breathe * 1.1
                    character:SetPartOffset("body",       0.00,  0.02 + breathe, 4.0)
                    character:SetPartOffset("head",       0.03,  headY,          0.0)
                    character:SetPartOffset("hat",        0.02,  headY - 0.11,  -4.0)
                    character:SetPartOffset("left_leg",  -0.24,  0.34,  10.0)
                    character:SetPartOffset("right_leg",  0.24,  0.34, -10.0)
                    local swordBob  = math.sin(animT * 2.8 + 1.0) * 0.016
                    local swordTilt = -62.0 + math.sin(animT * 2.2) * 3.0
                    character:SetPartOffset("sword",      0.62,  0.16 + swordBob, swordTilt)
                    character:SetPartOffset("sword_2",    0.62,  0.16 + swordBob, swordTilt)
                end
            end
        end

        local lowGravTimer = character.CustomData["low_grav_timer"] or 0.0
        if lowGravTimer > 0.0 then
            lowGravTimer = lowGravTimer - dt
            character.CustomData["low_grav_timer"] = lowGravTimer
            if lowGravTimer <= 0.0 then
                local opp = player.TargetOpponent
                local origGrav = character.CustomData["low_grav_orig"]
                if opp ~= nil and opp.CurrentCharacter ~= nil and origGrav ~= nil then
                    opp.CurrentCharacter.GravityPct = origGrav
                end
                character.CustomData["low_grav_orig"] = nil
            end
        end

        local slamTimer = character.CustomData["counter_slam_timer"] or 0.0
        if slamTimer > 0.0 then
            slamTimer = slamTimer - dt
            character.CustomData["counter_slam_timer"] = slamTimer
            if slamTimer <= 0.0 then
                local opp = player.TargetOpponent
                if opp ~= nil then
                    opp.IsAirStalled = false
                    opp:SetVelocityPct(0, COUNTER_SLAM_VEL_Y_PCT)
                    ApplyHitForce(player, opp, 16, 0.70, 0.05)
                    SetHitstop(6)
                    TriggerScreenShake(0, 24, 14)
                    SpawnVFX(player, {
                        preset          = "Explosion",
                        shader          = "gravity_collapse_burst",
                        spawn_at_target = true,
                        scale           = 1.45,
                        lifetime        = 0.36,
                        color           = { 165, 55, 255 }
                    })
                    PlaySkillSfx(player, SFX.counter_slam, {
                        duck_world    = 0.04,
                        duck_frames   = 12,
                        duck_recovery = 0.55
                    })
                end
            end
        end
    end,

    skills = {
        Normal_Slash = {
            input_trigger   = Keys.KeyRight,
            animation       = "Heavy_Overhead",
            damage          = 24,
            attack_height   = "overhead",
            startup_frames  = 12,
            active_frames   = 5,
            recovery_frames = 13,
            hitStun         = 0.42,
            cooldown_time   = 0.55,
            hitbox = { x_offset_pct = 0.45, y_offset_pct = -0.04, width_pct = 2.05, height_pct = 0.85 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local stance = character.CustomData["stance"] or 0
                local f = character.CurrentActionFrame
                AnchorSwords(character)

                if stance == 0 then
                    if f <= 12 then
                        local t = f / 12.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.06,  0.00, -14.0, t)
                        LerpPart(character, "head",       0.03, -0.27,   0.0, -0.02, -0.29,  -8.0, t)
                        LerpPart(character, "hat",        0.02, -0.38,  -4.0, -0.04, -0.40, -14.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.28,  0.34,  18.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.22,  0.34, -12.0, t)
                    elseif f <= 17 then
                        local t = (f - 12) / 5.0
                        LerpPart(character, "body",      -0.06,  0.00, -14.0,  0.08,  0.05,  22.0, t)
                        LerpPart(character, "head",      -0.02, -0.29,  -8.0,  0.12, -0.23,  10.0, t)
                        LerpPart(character, "hat",       -0.04, -0.40, -14.0,  0.11, -0.34,   8.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.34,  18.0, -0.32,  0.35,  26.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.34, -12.0,  0.30,  0.35, -24.0, t)
                    else
                        local t = (f - 17) / 13.0
                        LerpPart(character, "body",       0.08,  0.05,  22.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.12, -0.23,  10.0,  0.03, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.11, -0.34,   8.0,  0.02, -0.38,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.32,  0.35,  26.0, -0.24,  0.34,  10.0, t)
                        LerpPart(character, "right_leg",  0.30,  0.35, -24.0,  0.24,  0.34, -10.0, t)
                    end
                    if f == 12 then
                        SpawnCosmicSlashTrail(player, true, false)
                    end
                else
                    if f <= 5 then
                        local t = f / 5.0
                        LerpPart(character, "body",       0.01,  0.00,   6.0, -0.04,  0.01,  -6.0, t)
                        LerpPart(character, "head",       0.04, -0.27,   0.0,  0.00, -0.28,  -4.0, t)
                        LerpPart(character, "hat",        0.03, -0.38,  -6.0, -0.01, -0.39, -10.0, t)
                        LerpPart(character, "left_leg",  -0.23,  0.31,  14.0, -0.26,  0.32,  18.0, t)
                        LerpPart(character, "right_leg",  0.23,  0.30, -14.0,  0.22,  0.31, -12.0, t)
                    elseif f <= 8 then
                        local t = (f - 5) / 3.0
                        LerpPart(character, "body",      -0.04,  0.01,  -6.0,  0.07,  0.02,  16.0, t)
                        LerpPart(character, "head",       0.00, -0.28,  -4.0,  0.10, -0.26,   6.0, t)
                        LerpPart(character, "hat",       -0.01, -0.39, -10.0,  0.09, -0.37,   2.0, t)
                        LerpPart(character, "left_leg",  -0.26,  0.32,  18.0, -0.30,  0.32,  24.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.31, -12.0,  0.28,  0.31, -20.0, t)
                    else
                        local t = (f - 8) / 6.0
                        LerpPart(character, "body",       0.07,  0.02,  16.0,  0.01,  0.00,   6.0, t)
                        LerpPart(character, "head",       0.10, -0.26,   6.0,  0.04, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.09, -0.37,   2.0,  0.03, -0.38,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.30,  0.32,  24.0, -0.23,  0.31,  14.0, t)
                        LerpPart(character, "right_leg",  0.28,  0.31, -20.0,  0.23,  0.30, -14.0, t)
                    end
                    if f == 4 then
                        SpawnCosmicSlashTrail(player, false, false)
                    end
                end
            end,
            on_hit = function(owner, hit_player, skill)
                local stance = owner.CurrentCharacter.CustomData["stance"] or 0
                if stance == 0 then
                    ApplyHitForce(owner, hit_player, skill.Damage, skill.HitStun, 0.22)
                    PlaySkillSfx(owner, SFX.heavy_hit)
                    SetHitstop(5)
                    TriggerScreenShake(10, 5, 10)
                else
                    ApplyHitForce(owner, hit_player, skill.Damage, skill.HitStun, 0.11)
                    PlaySkillSfx(owner, SFX.light_hit)
                    SetHitstop(2)
                    TriggerScreenShake(3, 1, 4)
                end
            end
        },

        Gravity_Upper = {
            input_trigger   = Keys.KeyTop,
            animation       = "Upper_Slash",
            damage          = 20,
            attack_height   = "mid",
            startup_frames  = 8,
            active_frames   = 5,
            recovery_frames = 13,
            hitStun         = 0.50,
            cooldown_time   = 2.4,
            is_blockbreak   = true,
            hitbox = { x_offset_pct = 0.45, y_offset_pct = -0.40, width_pct = 1.75, height_pct = 1.15 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local stance = character.CustomData["stance"] or 0
                local f = character.CurrentActionFrame
                AnchorSwords(character)

                if stance == 0 then
                    if f <= 7 then
                        local t = f / 7.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0,  0.02,  0.06,  14.0, t)
                        LerpPart(character, "head",       0.03, -0.27,   0.0,  0.05, -0.23,   4.0, t)
                        LerpPart(character, "hat",        0.02, -0.38,  -4.0,  0.04, -0.34,  -8.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.28,  0.35,  22.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.28,  0.35, -22.0, t)
                    elseif f <= 13 then
                        local t = (f - 7) / 6.0
                        LerpPart(character, "body",       0.02,  0.06,  14.0, -0.02, -0.04, -10.0, t)
                        LerpPart(character, "head",       0.05, -0.23,   4.0,  0.00, -0.32,  -6.0, t)
                        LerpPart(character, "hat",        0.04, -0.34,  -8.0, -0.02, -0.43, -12.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.35,  22.0, -0.18,  0.32,   8.0, t)
                        LerpPart(character, "right_leg",  0.28,  0.35, -22.0,  0.22,  0.32, -10.0, t)
                    else
                        local t = (f - 13) / 13.0
                        LerpPart(character, "body",      -0.02, -0.04, -10.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.00, -0.32,  -6.0,  0.03, -0.27,   0.0, t)
                        LerpPart(character, "hat",       -0.02, -0.43, -12.0,  0.02, -0.38,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.18,  0.32,   8.0, -0.24,  0.34,  10.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.32, -10.0,  0.24,  0.34, -10.0, t)
                    end
                    if f == 8 then
                        SpawnCosmicSlashTrail(player, true, true)
                    end
                else
                    if f <= 6 then
                        local t = f / 6.0
                        LerpPart(character, "body",       0.01,  0.00,   6.0,  0.02,  0.04,  12.0, t)
                        LerpPart(character, "head",       0.04, -0.27,   0.0,  0.05, -0.24,   2.0, t)
                        LerpPart(character, "hat",        0.03, -0.38,  -6.0,  0.04, -0.35,  -8.0, t)
                        LerpPart(character, "left_leg",  -0.23,  0.31,  14.0, -0.26,  0.33,  18.0, t)
                        LerpPart(character, "right_leg",  0.23,  0.30, -14.0,  0.26,  0.32, -18.0, t)
                    elseif f <= 10 then
                        local t = (f - 6) / 4.0
                        LerpPart(character, "body",       0.02,  0.04,  12.0, -0.02, -0.03,  -8.0, t)
                        LerpPart(character, "head",       0.05, -0.24,   2.0,  0.01, -0.30,  -5.0, t)
                        LerpPart(character, "hat",        0.04, -0.35,  -8.0, -0.01, -0.41, -10.0, t)
                        LerpPart(character, "left_leg",  -0.26,  0.33,  18.0, -0.20,  0.29,  10.0, t)
                        LerpPart(character, "right_leg",  0.26,  0.32, -18.0,  0.22,  0.28, -12.0, t)
                    else
                        local t = (f - 10) / 9.0
                        LerpPart(character, "body",      -0.02, -0.03,  -8.0,  0.01,  0.00,   6.0, t)
                        LerpPart(character, "head",       0.01, -0.30,  -5.0,  0.04, -0.27,   0.0, t)
                        LerpPart(character, "hat",       -0.01, -0.41, -10.0,  0.03, -0.38,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.20,  0.29,  10.0, -0.23,  0.31,  14.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.28, -12.0,  0.23,  0.30, -14.0, t)
                    end
                    if f == 6 then
                        SpawnCosmicSlashTrail(player, false, true)
                        PlaySkillSfx(player, SFX.light_upper_cast)

                        local opp = player.TargetOpponent
                        local dropped = false

                        local proj = CreateProjectile(player, {
                            shader        = "gravity_meteor_anchor",
                            x_offset_pct  = 0.0,
                            y_offset_pct  = -0.58,
                            speed_x_pct   = 0.0,
                            speed_y_pct   = 0.01,
                            width_pct     = 0.065,
                            height_pct    = 0.080,
                            damage        = 14,
                            hitStun       = 0.85,
                            is_blockbreak = true,
                            lifetime      = 1.8,
                            color         = { 130, 210, 255 },
                            trajectory    = function(p, pDt)
                                if not dropped and p.ElapsedTime >= 0.22 then
                                    dropped = true
                                    p:SetVelocity(0, 480)
                                    PlaySkillSfx(player, SFX.light_upper_drop)
                                end
                            end,
                            on_hit        = function(owner, target, p)
                                target.IsCrouching = true
                                if not target.IsGrounded then
                                    target.IsAirStalled = false
                                    target:SetVelocityPct(0, AIR_PULL_SLAM_VEL_Y_PCT)
                                end
                                ApplyHitForce(owner, target, 14, 0.85, 0.04)
                                PlaySkillSfx(owner, SFX.light_upper_hit)
                                SetHitstop(5)
                                TriggerScreenShake(0, 14, 10)
                                SpawnVFX(owner, {
                                    preset          = "BlockBreak",
                                    spawn_at_target = true,
                                    scale           = 1.1,
                                    color           = { 130, 215, 255 }
                                })
                                SpawnVFX(owner, {
                                    preset          = "Explosion",
                                    shader          = "gravity_collapse_burst",
                                    spawn_at_target = true,
                                    scale           = 1.05,
                                    lifetime        = 0.26,
                                    color           = { 125, 225, 255 }
                                })
                            end
                        })

                        if proj ~= nil and opp ~= nil then
                            pcall(function()
                                proj.Position = NewVec2(opp.PosX, opp.PosY - 360)
                            end)
                            SpawnVFX(player, {
                                preset          = "Shockwave",
                                shader          = "gravity_pulse_ring",
                                spawn_at_target = true,
                                y_offset_pct    = -0.55,
                                scale           = 1.05,
                                lifetime        = 0.26,
                                color           = { 130, 225, 255 }
                            })
                        end
                    end
                end
            end,
            on_hit = function(owner, hit_player, skill)
                local ch = owner.CurrentCharacter
                local stance = ch.CustomData["stance"] or 0
                if stance == 0 then
                    if hit_player.CurrentCharacter ~= nil then
                        if ch.CustomData["low_grav_orig"] == nil then
                            ch.CustomData["low_grav_orig"] = hit_player.CurrentCharacter.GravityPct
                        end
                        hit_player.CurrentCharacter.GravityPct = ch.CustomData["low_grav_orig"] * 0.35
                        ch.CustomData["low_grav_timer"] = 3.5
                    end

                    ApplyLaunchForce(owner, hit_player, skill.Damage, 0.60, 0.08, -0.78)
                    PlaySkillSfx(owner, SFX.heavy_upper_hit)
                    SetHitstop(5)
                    TriggerScreenShake(0, 12, 10)
                    TriggerPaletteShift(140, 40, 255, 0.45, 6, 0.35)
                else
                    hit_player.IsCrouching = true
                    if not hit_player.IsGrounded then
                        hit_player.IsAirStalled = false
                        hit_player:SetVelocityPct(0, AIR_PULL_SLAM_VEL_Y_PCT)
                    end
                    ApplyHitForce(owner, hit_player, 10, 0.85, 0.04)
                    PlaySkillSfx(owner, SFX.light_hit)
                end
            end
        },

        Event_Horizon = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Heavy_Overhead",
            damage          = 18,
            attack_height   = "overhead",
            startup_frames  = 13,
            active_frames   = 4,
            recovery_frames = 14,
            hitStun         = 0.38,
            cooldown_time   = 2.1,
            hitbox = { x_offset_pct = 0.45, y_offset_pct = -0.04, width_pct = 2.05, height_pct = 0.82 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local stance = character.CustomData["stance"] or 0
                local f = character.CurrentActionFrame
                AnchorSwords(character)

                if stance == 0 then
                    if f <= 12 then
                        local t = f / 12.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.06,  0.00, -14.0, t)
                        LerpPart(character, "head",       0.03, -0.27,   0.0, -0.02, -0.29,  -8.0, t)
                        LerpPart(character, "hat",        0.02, -0.38,  -4.0, -0.04, -0.40, -14.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.28,  0.34,  18.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.22,  0.34, -12.0, t)
                    elseif f <= 17 then
                        local t = (f - 12) / 5.0
                        LerpPart(character, "body",      -0.06,  0.00, -14.0,  0.09,  0.04,  20.0, t)
                        LerpPart(character, "head",      -0.02, -0.29,  -8.0,  0.13, -0.24,   8.0, t)
                        LerpPart(character, "hat",       -0.04, -0.40, -14.0,  0.12, -0.35,   4.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.34,  18.0, -0.32,  0.35,  26.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.34, -12.0,  0.30,  0.35, -24.0, t)
                    else
                        local t = (f - 17) / 14.0
                        LerpPart(character, "body",       0.09,  0.04,  20.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.13, -0.24,   8.0,  0.03, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.12, -0.35,   4.0,  0.02, -0.38,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.32,  0.35,  26.0, -0.24,  0.34,  10.0, t)
                        LerpPart(character, "right_leg",  0.30,  0.35, -24.0,  0.24,  0.34, -10.0, t)
                    end
                    if f == 13 then
                        SpawnCosmicSlashTrail(player, true, false)
                        PlaySkillSfx(player, SFX.heavy_wave_fire)
                        TriggerScreenShake(6, 6, 8)

                        local inAir = not player.IsGrounded
                        CreateProjectile(player, {
                            shader       = "gravity_crescent_wave",
                            x_offset_pct = 0.06,
                            y_offset_pct = inAir and 0.04 or 0.0,
                            speed_x_pct  = inAir and 0.40 or 0.50,
                            speed_y_pct  = inAir and 0.40 or 0.0,
                            width_pct    = 0.048,
                            height_pct   = 0.15,
                            damage       = 12,
                            hitStun      = 0.32,
                            color        = { 165, 65, 255 }
                        })
                    end
                else
                    if f <= 6 then
                        local t = f / 6.0
                        LerpPart(character, "body",       0.01,  0.00,   6.0, -0.05,  0.01,  -8.0, t)
                        LerpPart(character, "head",       0.04, -0.27,   0.0, -0.01, -0.28,  -4.0, t)
                        LerpPart(character, "hat",        0.03, -0.38,  -6.0, -0.02, -0.39, -10.0, t)
                        LerpPart(character, "left_leg",  -0.23,  0.31,  14.0, -0.26,  0.32,  18.0, t)
                        LerpPart(character, "right_leg",  0.23,  0.30, -14.0,  0.22,  0.31, -12.0, t)
                    elseif f <= 9 then
                        local t = (f - 6) / 3.0
                        LerpPart(character, "body",      -0.05,  0.01,  -8.0,  0.08,  0.02,  15.0, t)
                        LerpPart(character, "head",      -0.01, -0.28,  -4.0,  0.11, -0.26,   5.0, t)
                        LerpPart(character, "hat",       -0.02, -0.39, -10.0,  0.10, -0.37,   0.0, t)
                        LerpPart(character, "left_leg",  -0.26,  0.32,  18.0, -0.29,  0.32,  22.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.31, -12.0,  0.27,  0.31, -18.0, t)
                    else
                        local t = (f - 9) / 8.0
                        LerpPart(character, "body",       0.08,  0.02,  15.0,  0.01,  0.00,   6.0, t)
                        LerpPart(character, "head",       0.11, -0.26,   5.0,  0.04, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.10, -0.37,   0.0,  0.03, -0.38,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.29,  0.32,  22.0, -0.23,  0.31,  14.0, t)
                        LerpPart(character, "right_leg",  0.27,  0.31, -18.0,  0.23,  0.30, -14.0, t)
                    end
                    if f == 6 then
                        SpawnCosmicSlashTrail(player, false, false)
                        PlaySkillSfx(player, SFX.light_orb_fire)

                        local tickAcc = 0.0
                        CreateProjectile(player, {
                            shader         = "gravity_singularity_orb",
                            x_offset_pct   = 0.07,
                            y_offset_pct   = 0.0,
                            speed_x_pct    = 0.14,
                            width_pct      = 0.068,
                            height_pct     = 0.085,
                            damage         = 4,
                            hitStun        = 0.22,
                            destroy_on_hit = false,
                            lifetime       = 2.6,
                            color          = { 115, 215, 255 },
                            trajectory     = function(proj, pDt)
                                tickAcc = tickAcc + pDt
                                local target = proj.Target
                                if target ~= nil then
                                    local dx = proj.PosX - target.PosX
                                    local dy = proj.PosY - target.PosY
                                    local dist = math.sqrt(dx * dx + dy * dy)
                                    if dist > 4.0 and dist < 210.0 then
                                        local pullX = (dx / dist) * 0.28
                                        local pullY = (dy / dist) * 0.16
                                        target:SetVelocityPct(pullX, pullY)
                                    end
                                end
                                if tickAcc >= 0.22 then
                                    tickAcc = 0.0
                                    proj:ResetHit()
                                end
                            end
                        })
                    end
                end
            end
        },

        Anchor_Counter = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Anchor_Parry",
            damage          = 0,
            startup_frames  = 2,
            active_frames   = 16,
            recovery_frames = 13,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.70,
            is_counter      = true,
            cooldown_time   = 2.6,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local stance = character.CustomData["stance"] or 0
                local f = character.CurrentActionFrame
                AnchorSwords(character)

                if stance == 0 then
                    if f <= 2 then
                        local t = f / 2.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.02,  0.02,  -6.0, t)
                        LerpPart(character, "head",       0.03, -0.27,   0.0,  0.01, -0.27,  -2.0, t)
                        LerpPart(character, "hat",        0.02, -0.38,  -4.0,  0.00, -0.38,  -8.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.26,  0.34,  14.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.26,  0.34, -14.0, t)
                    elseif f <= 18 then
                        local pulse = math.sin(f * 0.35) * 0.005
                        character:SetPartOffset("body",      -0.02,  0.02 + pulse, -6.0)
                        character:SetPartOffset("head",       0.01, -0.27 + pulse, -2.0)
                        character:SetPartOffset("hat",        0.00, -0.38 + pulse, -8.0)
                        character:SetPartOffset("left_leg",  -0.26,  0.34,  14.0)
                        character:SetPartOffset("right_leg",  0.26,  0.34, -14.0)
                    else
                        local t = (f - 18) / 13.0
                        LerpPart(character, "body",      -0.02,  0.02,  -6.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.01, -0.27,  -2.0,  0.03, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.00, -0.38,  -8.0,  0.02, -0.38,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.26,  0.34,  14.0, -0.24,  0.34,  10.0, t)
                        LerpPart(character, "right_leg",  0.26,  0.34, -14.0,  0.24,  0.34, -10.0, t)
                    end

                    if f == 2 then
                        PlaySkillSfx(player, SFX.parry_stance)
                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "gravity_pulse_ring",
                            x_offset_pct = 0.02,
                            y_offset_pct = -0.01,
                            scale        = 1.25,
                            lifetime     = 0.34,
                            color        = { 175, 85, 255 }
                        })
                    end
                else
                    if f <= 8 then
                        local t = f / 8.0
                        LerpPart(character, "body",       0.01,  0.00,   6.0, -0.05,  0.01, -10.0, t)
                        LerpPart(character, "head",       0.04, -0.27,   0.0, -0.01, -0.28,  -5.0, t)
                        LerpPart(character, "hat",        0.03, -0.38,  -6.0, -0.02, -0.39, -11.0, t)
                        LerpPart(character, "left_leg",  -0.23,  0.31,  14.0, -0.28,  0.32,  20.0, t)
                        LerpPart(character, "right_leg",  0.23,  0.30, -14.0,  0.24,  0.31, -14.0, t)
                    elseif f <= 11 then
                        local t = (f - 8) / 3.0
                        LerpPart(character, "body",      -0.05,  0.01, -10.0,  0.06,  0.02,  14.0, t)
                        LerpPart(character, "head",      -0.01, -0.28,  -5.0,  0.09, -0.26,   4.0, t)
                        LerpPart(character, "hat",       -0.02, -0.39, -11.0,  0.08, -0.37,  -2.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.32,  20.0, -0.30,  0.32,  24.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.31, -14.0,  0.26,  0.31, -18.0, t)
                    else
                        local t = (f - 11) / 11.0
                        LerpPart(character, "body",       0.06,  0.02,  14.0,  0.01,  0.00,   6.0, t)
                        LerpPart(character, "head",       0.09, -0.26,   4.0,  0.04, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.08, -0.37,  -2.0,  0.03, -0.38,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.30,  0.32,  24.0, -0.23,  0.31,  14.0, t)
                        LerpPart(character, "right_leg",  0.26,  0.31, -18.0,  0.23,  0.30, -14.0, t)
                    end

                    if f == 8 then
                        SpawnCosmicSlashTrail(player, false, false)
                        PlaySkillSfx(player, SFX.light_pull_cast)

                        local opp = player.TargetOpponent
                        local proj = CreateProjectile(player, {
                            shader        = "gravity_meteor_anchor",
                            x_offset_pct  = -0.35,
                            y_offset_pct  = 0.0,
                            speed_x_pct   = -0.42,
                            width_pct     = 0.055,
                            height_pct    = 0.075,
                            damage        = 12,
                            hitStun       = 0.85,
                            is_blockbreak = false,
                            lifetime      = 1.4,
                            color         = { 150, 225, 255 },
                            on_hit        = function(owner, target, p)
                                local pullDir = owner.FacingRight and -1 or 1
                                ApplyHitForce(owner, target, 12, 0.85, 0.0)
                                target:SetVelocityPct(pullDir * LIGHT_PULL_VEL_X_PCT, -0.14)
                                TriggerGravityPinch(0.30, 6, 0.25, 0.5, 0.5)
                                PlaySkillSfx(owner, SFX.light_pull_hit)
                            end
                        })

                        if proj ~= nil and opp ~= nil then
                            local behindOffset = player.FacingRight and 300 or -300
                            pcall(function()
                                proj.Position = NewVec2(opp.PosX + behindOffset, opp.PosY)
                            end)
                            SpawnVFX(player, {
                                preset          = "Shockwave",
                                shader          = "gravity_pulse_ring",
                                spawn_at_target = true,
                                x_offset_pct    = 0.156,
                                scale           = 0.95,
                                lifetime        = 0.24,
                                color           = { 140, 225, 255 }
                            })
                        end
                    end
                end
            end,
            on_counter = function(owner, attacker)
                local stance = owner.CurrentCharacter.CustomData["stance"] or 0
                if stance == 1 then return end

                SetHitstop(7)
                TriggerImpactFrame(4, 1)
                TriggerScreenShake(0, 14, 10)
                TriggerPaletteShift(135, 25, 255, 0.70, 8, 0.40)
                PlaySkillSfx(owner, SFX.counter_parry)

                ApplyLaunchForce(owner, attacker, 10, 0.95, 0.06, COUNTER_UPFLING_Y_PCT)
                owner.CurrentCharacter.CustomData["counter_slam_timer"] = 0.28
            end
        },

        Stance_Switch = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Stance_Shift",
            damage          = 10,
            startup_frames  = 5,
            active_frames   = 4,
            recovery_frames = 7,
            hitStun         = 0.25,
            cooldown_time   = 0.85,
            hitbox = { x_offset_pct = 0.45, y_offset_pct = 0.22, width_pct = 1.55, height_pct = 0.55 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorSwords(character)

                if f <= 5 then
                    local t = f / 5.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.03,  0.04, -10.0, t)
                    LerpPart(character, "head",       0.03, -0.27,   0.0,  0.01, -0.25,  -4.0, t)
                    LerpPart(character, "hat",        0.02, -0.38,  -4.0,  0.00, -0.36, -10.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.26,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.26,  0.34, -18.0, t)
                elseif f <= 9 then
                    local t = (f - 5) / 4.0
                    LerpPart(character, "body",      -0.03,  0.04, -10.0,  0.06, -0.01,  14.0, t)
                    LerpPart(character, "head",       0.01, -0.25,  -4.0,  0.09, -0.28,   4.0, t)
                    LerpPart(character, "hat",        0.00, -0.36, -10.0,  0.08, -0.39,  -2.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.34,  18.0, -0.22,  0.32,  12.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.34, -18.0,  0.22,  0.32, -12.0, t)
                else
                    local t = (f - 9) / 7.0
                    LerpPart(character, "body",       0.06, -0.01,  14.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.09, -0.28,   4.0,  0.03, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.08, -0.39,  -2.0,  0.02, -0.38,  -4.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.32,  12.0, -0.24,  0.34,  10.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.32, -12.0,  0.24,  0.34, -10.0, t)
                end

                if f == 5 then
                    local stance = character.CustomData["stance"] or 0
                    if stance == 0 then
                        SetStance(character, 1)
                        SpawnCosmicSlashTrail(player, false, false)
                        SpawnVFX(player, { preset = "Shockwave", shader = "gravity_pulse_ring", scale = 1.25, lifetime = 0.28, color = { 130, 225, 255 } })
                        TriggerScreenShake(8, 0, 6)
                        PlaySkillSfx(player, SFX.to_light_stance)
                    else
                        SetStance(character, 0)
                        SpawnCosmicSlashTrail(player, true, false)
                        SpawnVFX(player, { preset = "Shockwave", shader = "gravity_pulse_ring", scale = 1.40, lifetime = 0.30, color = { 180, 65, 255 } })
                        character:SpawnAfterimage(180, 60, 255)
                        TriggerScreenShake(10, 4, 8)
                        PlaySkillSfx(player, SFX.to_heavy_stance)
                    end
                end
            end
        },

        Collapse_Execution = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom,
            animation         = "Stab_Thrust",
            damage            = 38,
            attack_height     = "mid",
            startup_frames    = 8,
            active_frames     = 9,
            recovery_frames   = 16,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 14,
            is_blockbreak     = true,
            hitStun           = 0.75,
            cooldown_time     = 8.0,
            hitbox = { x_offset_pct = 0.50, y_offset_pct = 0.22, width_pct = 2.30, height_pct = 0.55 },
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local stance = character.CustomData["stance"] or 0
                local frame = character.CurrentActionFrame
                AnchorSwords(character)

                if stance == 0 then
                    if frame <= 8 then
                        local t = frame / 8.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.06,  0.05, -14.0, t)
                        LerpPart(character, "head",       0.03, -0.27,   0.0, -0.02, -0.24,  -6.0, t)
                        LerpPart(character, "hat",        0.02, -0.38,  -4.0, -0.04, -0.35, -14.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  10.0, -0.30,  0.35,  24.0, t)
                        LerpPart(character, "right_leg",  0.24,  0.34, -10.0,  0.26,  0.35, -18.0, t)
                    elseif frame <= 17 then
                        local t = (frame - 8) / 9.0
                        LerpPart(character, "body",      -0.06,  0.05, -14.0,  0.12,  0.06,  26.0, t)
                        LerpPart(character, "head",      -0.02, -0.24,  -6.0,  0.16, -0.22,  10.0, t)
                        LerpPart(character, "hat",       -0.04, -0.35, -14.0,  0.15, -0.33,   6.0, t)
                        LerpPart(character, "left_leg",  -0.30,  0.35,  24.0, -0.36,  0.35,  32.0, t)
                        LerpPart(character, "right_leg",  0.26,  0.35, -18.0,  0.32,  0.35, -26.0, t)
                    else
                        local t = (frame - 17) / 16.0
                        LerpPart(character, "body",       0.12,  0.06,  26.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.16, -0.22,  10.0,  0.03, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.15, -0.33,   6.0,  0.02, -0.38,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.36,  0.35,  32.0, -0.24,  0.34,  10.0, t)
                        LerpPart(character, "right_leg",  0.32,  0.35, -26.0,  0.24,  0.34, -10.0, t)
                    end

                    if frame >= 4 and frame <= 13 then
                        local dir = player.FacingRight and 1 or -1
                        player:SetVelocityPct(dir * COLLAPSE_DASH_VEL_X_PCT, 0)
                        character:SpawnAfterimage(160, 35, 255)
                    end
                    if frame == 6 then
                        SpawnCosmicSlashTrail(player, true, false)
                    end
                else
                    if frame <= 8 then
                        local t = frame / 8.0
                        LerpPart(character, "body",       0.01,  0.00,   6.0, -0.02, -0.06,  -8.0, t)
                        LerpPart(character, "head",       0.04, -0.27,   0.0,  0.01, -0.33,  -6.0, t)
                        LerpPart(character, "hat",        0.03, -0.38,  -6.0,  0.00, -0.44, -10.0, t)
                        LerpPart(character, "left_leg",  -0.23,  0.31,  14.0, -0.20,  0.27,  16.0, t)
                        LerpPart(character, "right_leg",  0.23,  0.30, -14.0,  0.20,  0.26, -16.0, t)
                    elseif frame <= 26 then
                        local t = (frame - 8) / 18.0
                        LerpPart(character, "body",      -0.02, -0.06,  -8.0,  0.04,  0.06,  16.0, Clamp(t * 2.5, 0.0, 1.0))
                        LerpPart(character, "head",       0.01, -0.33,  -6.0,  0.08, -0.23,   6.0, Clamp(t * 2.5, 0.0, 1.0))
                        LerpPart(character, "hat",        0.00, -0.44, -10.0,  0.07, -0.34,   2.0, Clamp(t * 2.5, 0.0, 1.0))
                        LerpPart(character, "left_leg",  -0.20,  0.27,  16.0, -0.28,  0.34,  24.0, Clamp(t * 2.5, 0.0, 1.0))
                        LerpPart(character, "right_leg",  0.20,  0.26, -16.0,  0.28,  0.34, -24.0, Clamp(t * 2.5, 0.0, 1.0))
                    else
                        local t = (frame - 26) / 10.0
                        LerpPart(character, "body",       0.04,  0.06,  16.0,  0.01,  0.00,   6.0, t)
                        LerpPart(character, "head",       0.08, -0.23,   6.0,  0.04, -0.27,   0.0, t)
                        LerpPart(character, "hat",        0.07, -0.34,   2.0,  0.03, -0.38,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.34,  24.0, -0.23,  0.31,  14.0, t)
                        LerpPart(character, "right_leg",  0.28,  0.34, -24.0,  0.23,  0.30, -14.0, t)
                    end

                    if frame >= 8 and frame <= 24 and ((frame - 8) % 4 == 0) then
                        local pulseIdx = ((frame - 8) / 4) + 1
                        PlaySkillSfx(player, SFX.light_ult_pulse, {
                            pitch         = 0.92 + (pulseIdx * 0.025),
                            duck_world    = 0.08,
                            duck_frames   = 8,
                            duck_recovery = 0.45
                        })
                        TriggerScreenShake(8, 8, 6)
                        TriggerGravityPinch(-0.45, 6, 0.25, 0.5, 0.5)

                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "gravity_pulse_ring",
                            x_offset_pct = 0.02,
                            y_offset_pct = 0.08,
                            scale        = 0.75 + (pulseIdx * 0.32),
                            lifetime     = 0.26,
                            color        = { 110 + (pulseIdx * 20), 215, 255 }
                        })

                        local opp = player.TargetOpponent
                        if opp ~= nil then
                            local dx = opp.PosX - player.PosX
                            local dy = opp.PosY - player.PosY
                            local dist = math.sqrt(dx * dx + dy * dy)
                            if dist <= LIGHT_ULT_RADIUS_PX then
                                local pushDir = (dx >= 0) and 1 or -1
                                ApplyHitForce(player, opp, 6, 0.45, 0.0)
                                opp:SetVelocityPct(pushDir * LIGHT_ULT_PUSH_VEL_X_PCT, -0.14)
                                SetHitstop(2)
                            end
                        end
                    end
                end
            end,
            on_hit = function(owner, hit_player, skill)
                local stance = owner.CurrentCharacter.CustomData["stance"] or 0
                if stance == 1 then
                    return
                end

                local isExecute = (hit_player.Health <= 20)
                if isExecute then
                    ApplyHitForce(owner, hit_player, 999, 1.0, 0.0)
                    SetHitstop(14)
                    TriggerImpactFrame(8, 2)
                    TriggerScreenShake(18, 26, 22)
                    TriggerGravityPinch(0.75, 14, 0.55, 0.5, 0.5)
                    TriggerPaletteShift(145, 25, 255, 0.95, 16, 0.75)
                    SpawnVFX(owner, {
                        preset          = "Explosion",
                        shader          = "gravity_collapse_burst",
                        spawn_at_target = true,
                        scale           = 2.10,
                        lifetime        = 0.45,
                        color           = { 195, 70, 255 }
                    })
                    PlaySkillSfx(owner, SFX.heavy_ult_execute, {
                        duck_world    = 0.0,
                        duck_frames   = 18,
                        duck_recovery = 0.85
                    })
                else
                    ApplyHitForce(owner, hit_player, skill.Damage, skill.HitStun, 0.26)
                    SetHitstop(8)
                    TriggerImpactFrame(5, 1)
                    TriggerScreenShake(10, 20, 16)
                    TriggerGravityPinch(0.45, 10, 0.40, 0.5, 0.5)
                    TriggerPaletteShift(145, 35, 255, 0.75, 10, 0.45)
                    SpawnVFX(owner, {
                        preset          = "Explosion",
                        shader          = "gravity_collapse_burst",
                        spawn_at_target = true,
                        scale           = 1.45,
                        lifetime        = 0.34,
                        color           = { 175, 65, 255 }
                    })
                    PlaySkillSfx(owner, SFX.heavy_ult_hit, {
                        duck_world    = 0.04,
                        duck_frames   = 14,
                        duck_recovery = 0.65
                    })
                end
            end
        }
    }
}

return Character
