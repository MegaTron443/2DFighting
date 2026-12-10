local SFX = {
    -- Vacuum Clap (KeyTop)
    clap_windup        = { sound = "stone_heave",          pitch = 0.98, volume = 0.78, pitch_jitter = 0.03, volume_jitter = 0.05 },
    clap_shockwave     = { sound = "titan_vacuum_clap",    pitch = 0.95, volume = 0.95, pitch_jitter = 0.06, volume_jitter = 0.06 },
    clap_hit           = { sound = "titan_heavy_hit",      pitch = 0.94, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Boulder Toss (KeyBottom)
    boulder_heave      = { sound = "stone_heave",          pitch = 0.88, volume = 0.88, pitch_jitter = 0.03, volume_jitter = 0.05 },
    boulder_throw      = { sound = "titan_boulder_throw",  pitch = 0.95, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Fortress Aegis (KeyLeft)
    aegis_stance       = { sound = "titan_aegis_stance",   pitch = 0.94, volume = 0.84, pitch_jitter = 0.03, volume_jitter = 0.04 },
    aegis_counter      = { sound = "titan_heavy_hit",      pitch = 0.90, volume = 0.96, pitch_jitter = 0.03, volume_jitter = 0.04 },
    aegis_heal         = { sound = "combat_heal",          pitch = 0.90, volume = 0.78, pitch_jitter = 0.02, volume_jitter = 0.04 },

    -- Juggernaut Tackle (KeyRight)
    tackle_charge      = { sound = "titan_tackle_charge",  pitch = 0.95, volume = 0.88, pitch_jitter = 0.03, volume_jitter = 0.05 },
    tackle_hit         = { sound = "titan_heavy_hit",      pitch = 0.92, volume = 0.95, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Spinebuster Grab (KeyTop + KeyBottom)
    grab_lunge         = { sound = "titan_heavy_whoosh",   pitch = 0.92, volume = 0.86, pitch_jitter = 0.04, volume_jitter = 0.05 },
    grab_slam          = { sound = "titan_cataclysm_slam", pitch = 0.92, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06 },

    -- Sky Snatch (KeyTop + KeyRight)
    snatch_swing       = { sound = "titan_heavy_whoosh",   pitch = 0.98, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    snatch_hit         = { sound = "titan_heavy_hit",      pitch = 0.90, volume = 0.95, pitch_jitter = 0.03, volume_jitter = 0.04 },

    -- Cataclysm Slam (KeyTop + KeyBottom + KeyRight)
    cataclysm_leap     = { sound = "stone_heave",          pitch = 0.94, volume = 0.90, pitch_jitter = 0.03, volume_jitter = 0.04 },
    cataclysm_impact   = { sound = "titan_cataclysm_slam", pitch = 0.88, volume = 1.00, pitch_jitter = 0.06, volume_jitter = 0.06 },
    cataclysm_hit      = { sound = "titan_heavy_hit",      pitch = 0.88, volume = 0.98, pitch_jitter = 0.02, volume_jitter = 0.04 },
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

local REGEN_INTERVAL_SEC         = 1.5
local CROUCH_REGEN_INTERVAL_SEC  = 0.75
local REGEN_HP_AMOUNT            = 1

local VACUUM_PULL_KNOCKBACK_PCT  = -0.18
local AEGIS_HEAL_AMOUNT          = 14
local AEGIS_COUNTER_DAMAGE       = 22
local AEGIS_COUNTER_STUN         = 1.00
local AEGIS_KNOCKBACK_PCT        = 0.35

local TACKLE_SPEED_MULT          = 1.95
local TACKLE_KNOCKBACK_PCT       = 0.28

local SPINEBUSTER_LAUNCH_X_PCT   = 0.04
local SPINEBUSTER_LAUNCH_Y_PCT   = -0.88
local SKY_SNATCH_LAUNCH_X_PCT    = 0.05
local SKY_SNATCH_LAUNCH_Y_PCT    = -0.80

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

local function AnchorHammer(character)
    character:SetPartOffset("hammer", 0.58, 0.22, -22.0)
end

local Character = {
    name = "Titan",
    description = [[
ARMORED GRAPPLER / JUGGERNAUT
Colossal fortress fighter who absorbs hits with hyper-armor, pulls enemies close, and inflicts crushing grabs.

PASSIVE (Fortress Anchor):
Regenerates 1 HP every 1.5 seconds while grounded and out of hitstun, and braces behind his tower shield while crouching to regen 1 HP every 0.75 seconds.

MOVE LIST:
- Vacuum Clap (Top): Wide shockwave clap with negative knockback that pulls foes inward.
- Boulder Toss (Bottom): Throws a massive arcing boulder hitting overhead from afar.
- Fortress Aegis (Left): Counter stance restoring 14 HP while blasting attackers away.
- Juggernaut Tackle (Right): Armored freight-train shoulder charge plowing forward.
- Spinebuster Grab (Top+Bottom): Armored unblockable command grab launching foes sky-high.
- Sky Snatch (Top+Right): Armored anti-air slam snatching jumpers out of the sky.
- Cataclysm Slam (Top+Bottom+Right): Armored leap slam unleashing a low ground shockwave.
]],

    physics = {
        width_pct      = 0.066,
        height_pct     = 0.23,
        walk_speed_pct = 0.18,
        jump_force_pct = -0.58,
        gravity_pct    = 1.62,
        friction       = 0.88
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 20, 87, 209 },
        shader       = "cobalt_titan",

        parts = {
            left_leg = {
                sprite_sheet = "Assets/Characters/titan/Left_leg.png",
                shader       = "cobalt_titan",
                z_order      = 1,
                x_offset_pct = -0.24,
                y_offset_pct = 0.34,
                width_pct    = 0.40,
                height_pct   = 0.31,
                rotation     = 8
            },
            right_leg = {
                sprite_sheet = "Assets/Characters/titan/Right_leg.png",
                shader       = "cobalt_titan",
                z_order      = 2,
                x_offset_pct = 0.24,
                y_offset_pct = 0.34,
                width_pct    = 0.40,
                height_pct   = 0.31,
                rotation     = -8
            },
            body = {
                sprite_sheet = "Assets/Characters/titan/Body.png",
                shader       = "cobalt_titan",
                z_order      = 3,
                x_offset_pct = 0.0,
                y_offset_pct = 0.02,
                width_pct    = 1.04,
                height_pct   = 0.50,
                rotation     = 4
            },
            head = {
                sprite_sheet = "Assets/Characters/titan/Head.png",
                shader       = "cobalt_titan",
                z_order      = 4,
                x_offset_pct = 0.02,
                y_offset_pct = -0.29,
                width_pct    = 0.48,
                height_pct   = 0.23,
                rotation     = 0
            },
            hammer = {
                sprite_sheet = "Assets/Characters/titan/Hammer.png",
                shader       = "cobalt_titan",
                z_order      = 5,
                is_socket    = true,
                visible      = true,
                x_offset_pct = 0.58,
                y_offset_pct = 0.22,
                width_pct    = 1.32,
                height_pct   = 0.68,
                rotation     = -22
            },
            shield = {
                sprite_sheet = "Assets/Characters/titan/Shield.png",
                shader       = "cobalt_titan",
                z_order      = 6,
                visible      = true,
                x_offset_pct = -0.44,
                y_offset_pct = 0.06,
                width_pct    = 0.84,
                height_pct   = 0.40,
                rotation     = -6
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Vacuum Clap (6 + 4 + 10 = 20)
        Titan_Clap = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.52, weapon_y = -0.16, weapon_angle = -48 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.06, weapon_y = -0.06, weapon_angle = -22 },
                { frame = 0, duration = 10, afterimage = false, weapon_x = -0.04, weapon_y =  0.00, weapon_angle =  -4 }
            }
        },

        -- Boulder Toss (13 + 3 + 18 = 34)
        Titan_Throw = {
            keyframes = {
                { frame = 0, duration = 13, afterimage = false, weapon_x = -0.42, weapon_y =  0.12, weapon_angle =  38 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.04, weapon_y = -0.34, weapon_angle = -72 },
                { frame = 0, duration = 18, afterimage = false, weapon_x = -0.04, weapon_y =  0.00, weapon_angle =  -8 }
            }
        },

        -- Fortress Aegis (3 + 14 + 18 = 35)
        Titan_Aegis = {
            keyframes = {
                { frame = 0, duration = 3,  afterimage = false, weapon_x = -0.32, weapon_y = 0.02, weapon_angle = 12 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = -0.36, weapon_y = 0.04, weapon_angle = 16 },
                { frame = 0, duration = 18, afterimage = false, weapon_x = -0.10, weapon_y = 0.02, weapon_angle =  4 }
            }
        },

        -- Juggernaut Tackle (9 + 8 + 16 = 33)
        Titan_Tackle = {
            keyframes = {
                { frame = 0, duration = 9,  afterimage = false, weapon_x = -0.36, weapon_y = 0.02, weapon_angle = 18 },
                { frame = 0, duration = 8,  afterimage = true,  weapon_x = -0.42, weapon_y = 0.04, weapon_angle = 24 },
                { frame = 0, duration = 16, afterimage = false, weapon_x = -0.10, weapon_y = 0.02, weapon_angle =  6 }
            }
        },

        -- Spinebuster Grab (7 + 4 + 22 = 33)
        Titan_Grab = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.52, weapon_y = -0.08, weapon_angle = -52 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.08, weapon_y =  0.04, weapon_angle =  30 },
                { frame = 0, duration = 22, afterimage = false, weapon_x = -0.04, weapon_y =  0.02, weapon_angle =   8 }
            }
        },

        -- Sky Snatch (6 + 8 + 18 = 32)
        Titan_Snatch = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.22, weapon_y =  0.14, weapon_angle =  46 },
                { frame = 0, duration = 8,  afterimage = true,  weapon_x = -0.06, weapon_y = -0.46, weapon_angle = -96 },
                { frame = 0, duration = 18, afterimage = false, weapon_x = -0.04, weapon_y = -0.08, weapon_angle = -22 }
            }
        },

        -- Cataclysm Slam (11 + 10 + 26 = 47)
        Titan_Cataclysm = {
            keyframes = {
                { frame = 0, duration = 11, afterimage = false, weapon_x = -0.46, weapon_y = -0.52, weapon_angle = -106 },
                { frame = 0, duration = 10, afterimage = true,  weapon_x =  0.16, weapon_y =  0.14, weapon_angle =   48 },
                { frame = 0, duration = 26, afterimage = false, weapon_x =  0.06, weapon_y =  0.08, weapon_angle =   20 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0

            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("hammer",    "u_PartMode", 3.0)
            character:SetPartShaderFloat("shield",    "u_PartMode", 4.0)

            character:SetShaderColor("u_ArmorColor",  20, 87, 209)
            character:SetShaderColor("u_ArmorShadow", 8,  26, 77)
            character:SetShaderColor("u_TrimColor",   138, 153, 174)
            character:SetShaderColor("u_EnergyColor", 56, 224, 255)
            character:SetShaderFloat("u_DamageWear",  0.40)
        end

        local isCrouchGuard = (player.IsGrounded and player.IsCrouching and character.ActiveSkill == nil and not player.IsInHitstun)

        local targetArmor = character.IsHyperArmorActive and 1.0 or 0.0
        local curArmor = character.CustomData["armor_flash"] or 0.0
        curArmor = curArmor + (targetArmor - curArmor) * math.min(1.0, dt * 24.0)
        character.CustomData["armor_flash"] = curArmor
        character:SetShaderFloat("u_ArmorFlash", curArmor)

        local targetGuard = isCrouchGuard and 1.0 or 0.0
        local curGuard = character.CustomData["crouch_guard"] or 0.0
        curGuard = curGuard + (targetGuard - curGuard) * math.min(1.0, dt * 12.0)
        character.CustomData["crouch_guard"] = curGuard
        character:SetShaderFloat("u_CrouchGuard", curGuard)

        local targetPulse = 0.0
        if character.IsHyperArmorActive or isCrouchGuard then
            targetPulse = 1.45
        elseif character.ActiveSkill ~= nil then
            targetPulse = 0.90
        end
        local curPulse = character.CustomData["energy_pulse"] or 0.0
        curPulse = curPulse + (targetPulse - curPulse) * math.min(1.0, dt * 14.0)
        character.CustomData["energy_pulse"] = curPulse
        character:SetShaderFloat("u_EnergyPulse", curPulse)

        if player.IsGrounded and not player.IsInHitstun and player.Health > 0 and player.Health < player.MAX_HEALTH then
            local interval = isCrouchGuard and CROUCH_REGEN_INTERVAL_SEC or REGEN_INTERVAL_SEC
            local regenAcc = (character.CustomData["regenAcc"] or 0.0) + dt
            if regenAcc >= interval then
                regenAcc = 0.0
                player.Health = math.min(player.MAX_HEALTH, player.Health + REGEN_HP_AMOUNT)
                SpawnVFX(player, {
                    preset   = "HealGlow",
                    scale    = isCrouchGuard and 1.05 or 0.85,
                    lifetime = 0.25,
                    color    = { 56, 224, 255 }
                })
            end
            character.CustomData["regenAcc"] = regenAcc
        end

        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        local breathe = math.sin(animT * 3.0) * 0.012
        local speedX = math.abs(player.Velocity.X)
        local isWalking = player.IsGrounded and speedX > 12.0

        if character.ActiveSkill == nil then
            if player.IsCrouching then
                -- Hunker down & swing tower shield directly across torso to defend
                character:SetPartOffset("body",       0.02,  0.07,  12.0)
                character:SetPartOffset("head",       0.04, -0.22,   0.0)
                character:SetPartOffset("left_leg",  -0.30,  0.34,  24.0)
                character:SetPartOffset("right_leg",  0.30,  0.34, -24.0)
                character:SetPartOffset("shield",     0.22,  0.05,   0.0)
                character:SetPartOffset("hammer",     0.52,  0.26, -12.0)
            elseif not player.IsGrounded then
                local airBlend = Clamp((player.Velocity.Y + 340.0) / 680.0, 0.0, 1.0)
                LerpPart(character, "body",       0.01,  0.00,  -4.0,  0.04,  0.03,  12.0, airBlend)
                LerpPart(character, "head",       0.03, -0.30,  -3.0,  0.06, -0.27,   4.0, airBlend)
                LerpPart(character, "left_leg",  -0.24,  0.30,  20.0, -0.28,  0.34,  24.0, airBlend)
                LerpPart(character, "right_leg",  0.20,  0.28, -24.0,  0.24,  0.33, -16.0, airBlend)
                LerpPart(character, "shield",    -0.42,  0.02, -14.0, -0.38,  0.06,  -4.0, airBlend)
                LerpPart(character, "hammer",     0.56,  0.18, -30.0,  0.58,  0.24, -14.0, airBlend)
            elseif isWalking then
                local stride = math.sin(animT * 11.5)
                local stomp = math.abs(stride) * 0.012
                character:SetPartOffset("body",       0.01,  0.02 - stomp, 9.0)
                character:SetPartOffset("head",       0.03, -0.29 - stomp * 0.6, 1.5)
                character:SetPartOffset("left_leg",  -0.20 - stride * 0.16, 0.34,  stride * 20.0)
                character:SetPartOffset("right_leg",  0.20 + stride * 0.16, 0.34, -stride * 20.0)
                character:SetPartOffset("shield",    -0.42 + stride * 0.06, 0.06 + breathe, -6.0 - stride * 8.0)
                character:SetPartOffset("hammer",     0.58 - stride * 0.06, 0.22 + breathe, -22.0 + stride * 9.0)
            else
                local shieldBob = math.sin(animT * 3.0 + 0.6) * 0.014
                character:SetPartOffset("body",       0.00,  0.02 + breathe, 4.0)
                character:SetPartOffset("head",       0.02, -0.29 + breathe * 1.1, 0.0)
                character:SetPartOffset("left_leg",  -0.24,  0.34,  8.0)
                character:SetPartOffset("right_leg",  0.24,  0.34, -8.0)
                character:SetPartOffset("shield",    -0.44,  0.06 + shieldBob, -6.0)
                character:SetPartOffset("hammer",     0.58,  0.22 - shieldBob, -22.0 + math.sin(animT * 2.2) * 2.5)
            end
        end
    end,

    skills = {
        vacuum_clap = {
            input_trigger   = Keys.KeyTop,
            animation       = "Titan_Clap",
            damage          = 10,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 4,
            recovery_frames = 10,
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = 0.18, width_pct = 1.45, height_pct = 0.58 },
            hitStun         = 0.42,
            cooldown_time   = 0.9,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.05,  0.02, -10.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0, -0.01, -0.29,  -4.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.28,  0.34,  16.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.24,  0.34, -12.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0, -0.58, -0.02, -28.0, t)
                elseif f <= 10 then
                    local t = (f - 6) / 4.0
                    LerpPart(character, "body",      -0.05,  0.02, -10.0,  0.06,  0.03,  16.0, t)
                    LerpPart(character, "head",      -0.01, -0.29,  -4.0,  0.08, -0.27,   5.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  16.0, -0.32,  0.34,  24.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34, -12.0,  0.28,  0.34, -20.0, t)
                    LerpPart(character, "shield",    -0.58, -0.02, -28.0,  0.36,  0.04,  14.0, t)
                else
                    local t = (f - 10) / 10.0
                    LerpPart(character, "body",       0.06,  0.03,  16.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.08, -0.27,   5.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.32,  0.34,  24.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34, -20.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",     0.36,  0.04,  14.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 1 then
                    PlaySkillSfx(player, SFX.clap_windup)
                elseif f == 6 then
                    PlaySkillSfx(player, SFX.clap_shockwave)
                    TriggerScreenShake(6, 4, 8)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "titan_vacuum_clap",
                        x_offset_pct = 0.07,
                        scale        = 1.15,
                        lifetime     = 0.28,
                        color        = { 56, 224, 255 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, VACUUM_PULL_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.clap_hit)
                SpawnVFX(attacker, { preset = "HitSpark", spawn_at_target = true, scale = 1.0, color = { 56, 224, 255 } })
                SetHitstop(4)
                TriggerScreenShake(6, 4, 6)
            end
        },

        boulder_toss = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Titan_Throw",
            damage          = 12,
            attack_height   = "overhead",
            startup_frames  = 13,
            active_frames   = 3,
            recovery_frames = 18,
            hitbox          = { x_offset_pct = 0.55, y_offset_pct = 0.18, width_pct = 0.70, height_pct = 0.52 },
            hitStun         = 0.55,
            cooldown_time   = 2.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 12 then
                    local t = f / 12.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.02,  0.07,  16.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.02, -0.23,   3.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.30,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.30,  0.35, -22.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0, -0.36,  0.10, -20.0, t)
                elseif f <= 16 then
                    local t = (f - 12) / 4.0
                    LerpPart(character, "body",      -0.02,  0.07,  16.0,  0.04, -0.03, -12.0, t)
                    LerpPart(character, "head",       0.02, -0.23,   3.0,  0.05, -0.33,  -5.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.35,  22.0, -0.22,  0.33,  10.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.35, -22.0,  0.24,  0.33, -12.0, t)
                    LerpPart(character, "shield",    -0.36,  0.10, -20.0, -0.50,  0.00, -12.0, t)
                else
                    local t = (f - 16) / 18.0
                    LerpPart(character, "body",       0.04, -0.03, -12.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.05, -0.33,  -5.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.33,  10.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.33, -12.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",    -0.50,  0.00, -12.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.boulder_heave)
                    SpawnVFX(player, { preset = "Dust", x_offset_pct = 0.04, scale = 1.0 })
                elseif f == 13 then
                    PlaySkillSfx(player, SFX.boulder_throw)
                    TriggerScreenShake(7, 5, 8)
                    CreateProjectile(player, {
                        shader             = "titan_boulder",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.06,
                        y_offset_pct       = -0.06,
                        speed_x_pct        = 0.38,
                        speed_y_pct        = -0.52,
                        width_pct          = 0.065,
                        height_pct         = 0.095,
                        damage             = 18,
                        attack_height      = "overhead",
                        hitStun            = 0.60,
                        color              = { 255, 255, 255 },
                        trajectory         = Trajectories.Gravity(1350, 0.0)
                    })
                end
            end
        },

        fortress_aegis = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Titan_Aegis",
            damage          = 0,
            startup_frames  = 3,
            active_frames   = 14,
            recovery_frames = 18,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.90,
            cooldown_time   = 3.8,
            is_counter      = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 3 then
                    local t = f / 3.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.02,  0.04,  -4.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.28,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.28,  0.34, -18.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0,  0.38,  0.02,   2.0, t)
                elseif f <= 17 then
                    local pulse = math.sin(f * 0.35) * 0.004
                    character:SetPartOffset("body",      -0.02,  0.04 + pulse,  -4.0)
                    character:SetPartOffset("head",       0.00, -0.27 + pulse,   0.0)
                    character:SetPartOffset("left_leg",  -0.28,  0.34,  18.0)
                    character:SetPartOffset("right_leg",  0.28,  0.34, -18.0)
                    character:SetPartOffset("shield",     0.38,  0.02,   2.0)
                else
                    local t = (f - 17) / 18.0
                    LerpPart(character, "body",      -0.02,  0.04,  -4.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  18.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34, -18.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",     0.38,  0.02,   2.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.aegis_stance)
                    SpawnVFX(player, {
                        preset       = "BlockSpark",
                        shader       = "titan_aegis_barrier",
                        x_offset_pct = 0.05,
                        scale        = 1.20,
                        lifetime     = 0.34,
                        color        = { 56, 224, 255 }
                    })
                end
            end,
            on_counter = function(defender, attacker)
                defender.Health = math.min(defender.MAX_HEALTH, defender.Health + AEGIS_HEAL_AMOUNT)
                ApplyHitForce(defender, attacker, AEGIS_COUNTER_DAMAGE, AEGIS_COUNTER_STUN, AEGIS_KNOCKBACK_PCT)
                PlaySkillSfx(defender, SFX.aegis_counter)
                PlaySkillSfx(defender, SFX.aegis_heal)

                SpawnVFX(defender, { preset = "CounterFlash", spawn_at_target = true, scale = 1.35, color = { 56, 224, 255 } })
                SpawnVFX(defender, {
                    preset       = "Shockwave",
                    shader       = "titan_aegis_barrier",
                    x_offset_pct = 0.06,
                    scale        = 1.35,
                    lifetime     = 0.32,
                    color        = { 40, 165, 255 }
                })
                SpawnVFX(defender, { preset = "HealGlow", scale = 1.15, color = { 56, 224, 255 } })
                SetHitstop(8)
                TriggerImpactFrame(5, 1)
                TriggerScreenShake(12, 10, 14)
            end
        },

        juggernaut_tackle = {
            input_trigger     = Keys.KeyRight,
            animation         = "Titan_Tackle",
            damage            = 22,
            attack_height     = "mid",
            startup_frames    = 9,
            active_frames     = 8,
            recovery_frames   = 16,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 14,
            hitbox            = { x_offset_pct = 0.55, y_offset_pct = 0.15, width_pct = 0.95, height_pct = 0.65 },
            hitStun           = 0.55,
            cooldown_time     = 2.8,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 8 then
                    local t = f / 8.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.04,  0.04,  -8.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.00, -0.27,  -2.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.30,  0.34,  22.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.26,  0.34, -14.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0,  0.34,  0.04,   8.0, t)
                elseif f < 16 then
                    local stride = math.sin(f * 0.95)
                    character:SetPartOffset("body",       0.08,  0.05,  20.0)
                    character:SetPartOffset("head",       0.12, -0.24,   6.0)
                    character:SetPartOffset("left_leg",  -0.24 - stride * 0.14, 0.34,  18.0 + stride * 18.0)
                    character:SetPartOffset("right_leg",  0.22 + stride * 0.14, 0.34, -18.0 - stride * 18.0)
                    character:SetPartOffset("shield",     0.48,  0.04,  12.0)
                else
                    local t = (f - 16) / 17.0
                    LerpPart(character, "body",       0.08,  0.05,  20.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.12, -0.24,   6.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.34,  24.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34, -22.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",     0.48,  0.04,  12.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.tackle_charge)
                elseif f == 8 then
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "titan_tackle_ram",
                        x_offset_pct = 0.055,
                        y_offset_pct = 0.0,
                        scale        = 1.10,
                        lifetime     = 0.26,
                        color        = { 56, 224, 255 }
                    })
                end

                if f < 16 then
                    player:Translate(dir * character.WalkSpeed * TACKLE_SPEED_MULT * dt, 0)
                    if f >= 8 and f % 2 == 0 then
                        character:SpawnAfterimage(35, 130, 255)
                    end
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, TACKLE_KNOCKBACK_PCT)
                PlaySkillSfx(attacker, SFX.tackle_hit)
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = 1.25, color = { 56, 224, 255 } })
                SetHitstop(6)
                TriggerScreenShake(10, 6, 10)
            end
        },

        spinebuster_grab = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom,
            animation         = "Titan_Grab",
            damage            = 32,
            attack_height     = "mid",
            startup_frames    = 7,
            active_frames     = 4,
            recovery_frames   = 22,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 8,
            hitbox            = { x_offset_pct = 0.50, y_offset_pct = 0.10, width_pct = 0.85, height_pct = 0.70 },
            hitStun           = 1.05,
            cooldown_time     = 5.0,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.04,  0.04,  -6.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.00, -0.28,  -2.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.28,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.24,  0.34, -14.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0, -0.56,  0.02, -24.0, t)
                elseif f <= 11 then
                    local t = (f - 6) / 5.0
                    LerpPart(character, "body",      -0.04,  0.04,  -6.0,  0.08,  0.05,  18.0, t)
                    LerpPart(character, "head",       0.00, -0.28,  -2.0,  0.10, -0.25,   5.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  18.0, -0.32,  0.35,  26.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34, -14.0,  0.30,  0.35, -24.0, t)
                    LerpPart(character, "shield",    -0.56,  0.02, -24.0,  0.38,  0.04,  12.0, t)
                else
                    local t = (f - 11) / 22.0
                    LerpPart(character, "body",       0.08,  0.05,  18.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.10, -0.25,   5.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.32,  0.35,  26.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.35, -24.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",     0.38,  0.04,  12.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.grab_lunge)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, SPINEBUSTER_LAUNCH_X_PCT, SPINEBUSTER_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.grab_slam)
                SpawnVFX(attacker, {
                    preset          = "Explosion",
                    shader          = "titan_cataclysm_crater",
                    spawn_at_target = true,
                    scale           = 1.50,
                    lifetime        = 0.36,
                    color           = { 56, 224, 255 }
                })
                SetHitstop(9)
                TriggerImpactFrame(5, 1)
                TriggerScreenShake(14, 16, 14)
            end,
            on_blockbreak = function(attacker, defender)
                ApplyLaunchForce(attacker, defender, 36, 1.15, SPINEBUSTER_LAUNCH_X_PCT, SPINEBUSTER_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.grab_slam, { pitch = 0.84 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.35, color = { 56, 224, 255 } })
                SetHitstop(10)
                TriggerImpactFrame(6, 2)
                TriggerScreenShake(16, 18, 16)
            end
        },

        sky_snatch = {
            input_trigger     = Keys.KeyTop + Keys.KeyRight,
            animation         = "Titan_Snatch",
            damage            = 24,
            attack_height     = "overhead",
            startup_frames    = 6,
            active_frames     = 8,
            recovery_frames   = 18,
            is_hyperframes    = true,
            hyper_start_frame = 1,
            hyper_frames      = 9,
            hitbox            = { x_offset_pct = 0.55, y_offset_pct = -0.45, width_pct = 0.95, height_pct = 1.10 },
            hitStun           = 0.90,
            cooldown_time     = 3.5,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f <= 5 then
                    local t = f / 5.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0,  0.02,  0.07,  16.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.03, -0.24,   3.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.28,  0.35,  20.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.28,  0.35, -20.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0, -0.34,  0.10, -20.0, t)
                elseif f <= 14 then
                    local t = (f - 5) / 9.0
                    LerpPart(character, "body",       0.02,  0.07,  16.0,  0.02, -0.05, -12.0, t)
                    LerpPart(character, "head",       0.03, -0.24,   3.0,  0.04, -0.34,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.35,  20.0, -0.20,  0.32,  10.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.35, -20.0,  0.22,  0.32, -12.0, t)
                    LerpPart(character, "shield",    -0.34,  0.10, -20.0, -0.48, -0.06, -26.0, t)
                else
                    local t = (f - 14) / 18.0
                    LerpPart(character, "body",       0.02, -0.05, -12.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.04, -0.34,  -6.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.20,  0.32,  10.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.32, -12.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",    -0.48, -0.06, -26.0, -0.44,  0.06,  -6.0, t)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.snatch_swing)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        shader       = "titan_hammer_arc",
                        x_offset_pct = 0.05,
                        y_offset_pct = -0.05,
                        scale        = 1.15,
                        lifetime     = 0.26,
                        flip_y       = true,
                        rotation     = -12,
                        color        = { 56, 224, 255 }
                    })
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, SKY_SNATCH_LAUNCH_X_PCT, SKY_SNATCH_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.snatch_hit)
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = 1.30, color = { 56, 224, 255 } })
                SetHitstop(8)
                TriggerScreenShake(10, 14, 12)
            end
        },

        cataclysm_slam = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation         = "Titan_Cataclysm",
            damage            = 36,
            attack_height     = "overhead",
            startup_frames    = 11,
            active_frames     = 10,
            recovery_frames   = 26,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 19,
            hitbox            = { x_offset_pct = 0.40, y_offset_pct = 0.05, width_pct = 1.65, height_pct = 0.85 },
            hitStun           = 1.0,
            cooldown_time     = 8.5,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame
                AnchorHammer(character)

                if f < 10 then
                    local t = f / 10.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.03, -0.04, -14.0, t)
                    LerpPart(character, "head",       0.02, -0.29,   0.0,  0.00, -0.33,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.34,   8.0, -0.24,  0.27,  22.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.34,  -8.0,  0.22,  0.25, -24.0, t)
                    LerpPart(character, "shield",    -0.44,  0.06,  -6.0, -0.50, -0.06, -26.0, t)

                    if f == 1 then
                        PlaySkillSfx(player, SFX.cataclysm_leap)
                        SpawnVFX(player, { preset = "Dust", scale = 1.25 })
                    end

                    player.IsGrounded = false
                    player:Translate(dir * character.WalkSpeed * 1.1 * dt, -character.WalkSpeed * 2.1 * dt)
                elseif f < 20 then
                    local t = (f - 10) / 10.0
                    LerpPart(character, "body",      -0.03, -0.04, -14.0,  0.08,  0.06,  24.0, t)
                    LerpPart(character, "head",       0.00, -0.33,  -6.0,  0.12, -0.22,   9.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.27,  22.0, -0.30,  0.32,  28.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.25, -24.0,  0.28,  0.32, -24.0, t)
                    LerpPart(character, "shield",    -0.50, -0.06, -26.0, -0.36,  0.10,  14.0, t)

                    player:Translate(dir * character.WalkSpeed * 1.8 * dt, character.WalkSpeed * 2.9 * dt)
                    if f % 2 == 0 then
                        character:SpawnAfterimage(35, 145, 255)
                    end
                elseif f == 20 then
                    character:SetPartOffset("body",       0.06,  0.08,  18.0)
                    character:SetPartOffset("head",       0.10, -0.21,   6.0)
                    character:SetPartOffset("left_leg",  -0.30,  0.35,  26.0)
                    character:SetPartOffset("right_leg",  0.30,  0.35, -24.0)
                    character:SetPartOffset("shield",    -0.42,  0.08,  -4.0)

                    PlaySkillSfx(player, SFX.cataclysm_impact, {
                        duck_world    = 0.04,
                        duck_frames   = 16,
                        duck_recovery = 0.65
                    })
                    TriggerScreenShake(16, 22, 18)
                    TriggerImpactFrame(6, 2)
                    SpawnVFX(player, {
                        preset       = "Explosion",
                        shader       = "titan_cataclysm_crater",
                        x_offset_pct = 0.06,
                        y_offset_pct = 0.06,
                        scale        = 1.40,
                        lifetime     = 0.42,
                        color        = { 56, 224, 255 }
                    })
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "titan_aegis_barrier",
                        x_offset_pct = 0.06,
                        y_offset_pct = 0.06,
                        scale        = 1.25,
                        lifetime     = 0.32,
                        color        = { 40, 145, 255 }
                    })
                    SpawnVFX(player, { preset = "Dust", scale = 1.5 })

                    CreateProjectile(player, {
                        shader             = "ground_shockwave",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.065,
                        y_offset_pct       = 0.075,
                        speed_x_pct        = 0.52,
                        width_pct          = 0.095,
                        height_pct         = 0.095,
                        damage             = 14,
                        attack_height      = "low",
                        hitStun            = 0.55,
                        color              = { 255, 255, 255 }
                    })
                else
                    local t = (f - 20) / 27.0
                    LerpPart(character, "body",       0.06,  0.08,  18.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.10, -0.21,   6.0,  0.02, -0.29,   0.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.35,  26.0, -0.24,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.35, -24.0,  0.24,  0.34,  -8.0, t)
                    LerpPart(character, "shield",    -0.42,  0.08,  -4.0, -0.44,  0.06,  -6.0, t)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.34)
                PlaySkillSfx(attacker, SFX.cataclysm_hit)
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = 1.45, color = { 56, 224, 255 } })
                SetHitstop(10)
            end,
            on_blockbreak = function(attacker, defender)
                ApplyHitForce(attacker, defender, 42, 1.20, 0.36)
                PlaySkillSfx(attacker, SFX.cataclysm_hit, { pitch = 0.84 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.45, color = { 56, 224, 255 } })
                SetHitstop(11)
            end
        }
    }
}

return Character
