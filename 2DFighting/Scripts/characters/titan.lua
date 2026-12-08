local SFX = {
    -- Vacuum Clap (KeyTop)
    clap_windup        = { sound = "cosmic_light_slash", pitch = 0.85, volume = 0.75 },
    clap_shockwave     = { sound = "cosmic_sub_drop",    pitch = 0.80, volume = 0.95 },
    clap_hit           = { sound = "cosmic_heavy_slash", pitch = 0.85, volume = 0.85 },

    -- Boulder Toss (KeyBottom)
    boulder_heave      = { sound = "cosmic_heavy_slash", pitch = 0.75, volume = 0.85 },
    boulder_throw      = { sound = "cosmic_sub_drop",    pitch = 0.90, volume = 0.90 },

    -- Fortress Aegis (KeyLeft)
    aegis_stance       = { sound = "prism_chime",        pitch = 0.85, volume = 0.75 },
    aegis_counter      = { sound = "cosmic_sub_drop",    pitch = 0.70, volume = 1.00 },
    aegis_heal         = { sound = "prism_chime",        pitch = 1.35, volume = 0.80 },

    -- Juggernaut Tackle (KeyRight)
    tackle_charge      = { sound = "cosmic_recall",      pitch = 0.75, volume = 0.85 },
    tackle_hit         = { sound = "cosmic_heavy_slash", pitch = 0.78, volume = 0.95 },

    -- Spinebuster Grab (KeyTop + KeyBottom)
    grab_lunge         = { sound = "cosmic_heavy_slash", pitch = 0.80, volume = 0.85 },
    grab_slam          = { sound = "cosmic_sub_drop",    pitch = 0.65, volume = 1.00 },

    -- Sky Snatch (KeyTop + KeyRight)
    snatch_swing       = { sound = "cosmic_heavy_slash", pitch = 0.90, volume = 0.90 },
    snatch_hit         = { sound = "cosmic_sub_drop",    pitch = 0.75, volume = 0.95 },

    -- Cataclysm Slam (KeyTop + KeyBottom + KeyRight)
    cataclysm_leap     = { sound = "cosmic_heavy_slash", pitch = 0.82, volume = 0.90 },
    cataclysm_impact   = { sound = "cosmic_sub_drop",    pitch = 0.60, volume = 1.00 },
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

local REGEN_INTERVAL_SEC         = 1.5
local CROUCH_REGEN_INTERVAL_SEC = 0.4
local REGEN_HP_AMOUNT            = 1

local VACUUM_PULL_KNOCKBACK_PCT  = -0.18
local AEGIS_HEAL_AMOUNT          = 18
local AEGIS_COUNTER_DAMAGE       = 26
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

local Character = {
    name = "Titan",
    description = [[
ARMORED GRAPPLER / JUGGERNAUT
Colossal fortress fighter who absorbs hits with hyper-armor, pulls enemies close, and inflicts crushing grabs.

PASSIVE (Fortress Anchor):
Regenerates 1 HP every 1.5 seconds while grounded and out of hitstun, and braces behind his tower shield while crouching to regen 1 HP every 0.4 seconds.

MOVE LIST:
- Vacuum Clap (Top): Wide shockwave clap with negative knockback that pulls foes inward.
- Boulder Toss (Bottom): Throws a massive arcing boulder hitting overhead from afar.
- Fortress Aegis (Left): Counter stance restoring 18 HP while blasting attackers away.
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
                width_pct    = 0.34,
                height_pct   = 0.32,
                rotation     = 8
            },
            right_leg = {
                sprite_sheet = "Assets/Characters/titan/Right_leg.png",
                shader       = "cobalt_titan",
                z_order      = 2,
                x_offset_pct = 0.24,
                y_offset_pct = 0.34,
                width_pct    = 0.34,
                height_pct   = 0.32,
                rotation     = -8
            },
            body = {
                sprite_sheet = "Assets/Characters/titan/Body.png",
                shader       = "cobalt_titan",
                z_order      = 3,
                x_offset_pct = 0.0,
                y_offset_pct = 0.02,
                width_pct    = 1.08,
                height_pct   = 0.48,
                rotation     = 4
            },
            head = {
                sprite_sheet = "Assets/Characters/titan/Head.png",
                shader       = "cobalt_titan",
                z_order      = 4,
                x_offset_pct = 0.02,
                y_offset_pct = -0.29,
                width_pct    = 0.56,
                height_pct   = 0.21,
                rotation     = 0
            },
            hammer = {
                sprite_sheet = "Assets/Characters/titan/Hammer.png",
                shader       = "cobalt_titan",
                z_order      = 5,
                is_socket    = true,
                visible      = true,
                x_offset_pct = 0.62,
                y_offset_pct = 0.24,
                width_pct    = 1.25,
                height_pct   = 0.68,
                rotation     = 18
            },
            shield = {
                sprite_sheet = "Assets/Characters/titan/Shield.png",
                shader       = "cobalt_titan",
                z_order      = 6,
                visible      = true,
                x_offset_pct = -0.44,
                y_offset_pct = 0.06,
                width_pct    = 0.72,
                height_pct   = 0.44,
                rotation     = -6
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Vacuum Clap: wide twin-arm smash inward
        Titan_Clap = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.28, weapon_y = -0.08, weapon_angle = -45 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.58, weapon_y =  0.14, weapon_angle =  24 },
                { frame = 0, duration = 10, afterimage = false, weapon_x =  0.48, weapon_y =  0.22, weapon_angle =  16 }
            }
        },

        -- Boulder Toss: low heave to overhead catapult
        Titan_Throw = {
            keyframes = {
                { frame = 0, duration = 12, afterimage = false, weapon_x = -0.20, weapon_y =  0.30, weapon_angle =  38 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.54, weapon_y = -0.14, weapon_angle = -42 },
                { frame = 0, duration = 18, afterimage = false, weapon_x =  0.50, weapon_y =  0.20, weapon_angle =  14 }
            }
        },

        -- Fortress Aegis: plants heavy tower shield forward
        Titan_Aegis = {
            keyframes = {
                { frame = 0, duration = 3,  afterimage = false, weapon_x =  0.34, weapon_y =  0.22, weapon_angle =  12 },
                { frame = 0, duration = 14, afterimage = false, weapon_x =  0.30, weapon_y =  0.24, weapon_angle =  10 },
                { frame = 0, duration = 18, afterimage = false, weapon_x =  0.52, weapon_y =  0.24, weapon_angle =  16 }
            }
        },

        -- Juggernaut Tackle: shield braced ahead like a battering ram
        Titan_Tackle = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x =  0.30, weapon_y =  0.22, weapon_angle =   8 },
                { frame = 0, duration = 9,  afterimage = true,  weapon_x =  0.26, weapon_y =  0.26, weapon_angle =   4 },
                { frame = 0, duration = 16, afterimage = false, weapon_x =  0.52, weapon_y =  0.24, weapon_angle =  16 }
            }
        },

        -- Spinebuster Grab: wide reach into heavy slam
        Titan_Grab = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = -0.24, weapon_y =  0.04, weapon_angle = -42 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.62, weapon_y =  0.16, weapon_angle =  22 },
                { frame = 0, duration = 22, afterimage = false, weapon_x =  0.48, weapon_y =  0.24, weapon_angle =  16 }
            }
        },

        -- Sky Snatch: sweeping upward hammer snatch
        Titan_Snatch = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x =  0.34, weapon_y =  0.32, weapon_angle =  44 },
                { frame = 0, duration = 8,  afterimage = true,  weapon_x =  0.50, weapon_y = -0.38, weapon_angle = -68 },
                { frame = 0, duration = 18, afterimage = false, weapon_x =  0.52, weapon_y =  0.16, weapon_angle =   8 }
            }
        },

        -- Cataclysm Slam: overhead two-handed warhammer meteor smash
        Titan_Cataclysm = {
            keyframes = {
                { frame = 0, duration = 10, afterimage = false, weapon_x = -0.14, weapon_y = -0.40, weapon_angle = -82 },
                { frame = 0, duration = 10, afterimage = true,  weapon_x =  0.68, weapon_y =  0.30, weapon_angle =  54 },
                { frame = 0, duration = 26, afterimage = false, weapon_x =  0.56, weapon_y =  0.26, weapon_angle =  26 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0

            character:SetShaderColor("u_ArmorColor",  20, 87, 209)
            character:SetShaderColor("u_ArmorShadow", 8,  26, 77)
            character:SetShaderColor("u_TrimColor",   138, 153, 174)
            character:SetShaderColor("u_EnergyColor", 56, 224, 255)
            character:SetShaderFloat("u_DamageWear",  0.40)
        end

        local isCrouchGuard = (player.IsGrounded and player.IsCrouching and character.ActiveSkill == nil and not player.IsInHitstun)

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
            local lean = isWalking and 9.0 or 4.0
            character:SetPartOffset("body", 0.0,  0.02 + breathe, lean)
            character:SetPartOffset("head", 0.02, -0.29 + breathe * 1.1, 0.0)

            if player.IsCrouching then
                -- Hunker down & swing tower shield directly across torso to defend
                character:SetPartOffset("body",      0.02,  0.07,  12.0)
                character:SetPartOffset("head",      0.04, -0.22,   0.0)
                character:SetPartOffset("left_leg",  -0.30,  0.34,  24.0)
                character:SetPartOffset("right_leg",  0.30,  0.34, -24.0)
                character:SetPartOffset("shield",    0.22,  0.05,   0.0)
                character:SetPartOffset("hammer",    0.54,  0.28,  26.0)
            elseif not player.IsGrounded then
                local airTilt = Clamp(player.Velocity.Y * 0.018, -12.0, 12.0)
                character:SetPartOffset("body",      0.02,  0.01,  6.0 + airTilt * 0.4)
                character:SetPartOffset("head",      0.04, -0.30,  airTilt * 0.25)
                character:SetPartOffset("left_leg",  -0.26,  0.31,  18.0)
                character:SetPartOffset("right_leg",  0.18,  0.30, -24.0)
                character:SetPartOffset("shield",    -0.42,  0.03, -12.0)
                character:SetPartOffset("hammer",     0.58,  0.20,  10.0)
            elseif isWalking then
                local stride = math.sin(animT * 11.5)
                character:SetPartOffset("left_leg",  -0.20 - stride * 0.16, 0.34,  stride * 20.0)
                character:SetPartOffset("right_leg",  0.20 + stride * 0.16, 0.34, -stride * 20.0)
                character:SetPartOffset("shield",    -0.42 + stride * 0.06, 0.06 + breathe, -6.0 - stride * 8.0)
                character:SetPartOffset("hammer",     0.62 - stride * 0.07, 0.24 + breathe,  18.0 + stride * 10.0)
            else
                local shieldBob = math.sin(animT * 3.0 + 0.6) * 0.014
                character:SetPartOffset("left_leg",  -0.24, 0.34,   8.0)
                character:SetPartOffset("right_leg",  0.24, 0.34,  -8.0)
                character:SetPartOffset("shield",    -0.44, 0.06 + shieldBob, -6.0)
                character:SetPartOffset("hammer",     0.62, 0.24 - shieldBob,  18.0 + math.sin(animT * 2.2) * 2.5)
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
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = 0.05, width_pct = 1.45, height_pct = 0.55 },
            hitStun         = 0.42,
            cooldown_time   = 0.9,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                if f <= 5 then
                    character:SetPartOffset("body",   -0.03,  0.02, -6.0)
                    character:SetPartOffset("shield", -0.56, -0.02, -26.0)
                elseif f <= 9 then
                    character:SetPartOffset("body",    0.05,  0.03, 14.0)
                    character:SetPartOffset("shield",  0.34,  0.04, 14.0)
                else
                    character:SetPartOffset("body",    0.02,  0.02,  6.0)
                    character:SetPartOffset("shield", -0.36,  0.06, -8.0)
                end

                if f == 1 then
                    PlaySkillSfx(player, SFX.clap_windup)
                elseif f == 6 then
                    PlaySkillSfx(player, SFX.clap_shockwave)
                    TriggerScreenShake(6, 4, 8)
                    SpawnVFX(player, { preset = "Shockwave", x_offset_pct = 0.08, scale = 1.25, color = { 56, 224, 255 } })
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
            damage          = 20,
            attack_height   = "overhead",
            startup_frames  = 13,
            active_frames   = 3,
            recovery_frames = 18,
            hitbox          = { x_offset_pct = 0.60, y_offset_pct = 0.30, width_pct = 0.70, height_pct = 0.50 },
            hitStun         = 0.55,
            cooldown_time   = 2.4,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                if f <= 12 then
                    character:SetPartOffset("body",      -0.02,  0.06,  14.0)
                    character:SetPartOffset("head",       0.01, -0.24,   2.0)
                    character:SetPartOffset("shield",    -0.38,  0.10, -18.0)
                    character:SetPartOffset("left_leg",  -0.28,  0.34,  18.0)
                    character:SetPartOffset("right_leg",  0.28,  0.34, -18.0)
                elseif f <= 16 then
                    character:SetPartOffset("body",       0.04, -0.02, -10.0)
                    character:SetPartOffset("head",       0.05, -0.32,  -4.0)
                    character:SetPartOffset("shield",    -0.48,  0.02, -10.0)
                else
                    character:SetPartOffset("body",       0.01,  0.02,   4.0)
                    character:SetPartOffset("shield",    -0.44,  0.06,  -6.0)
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
                        damage             = 22,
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
            damage          = 24,
            startup_frames  = 3,
            active_frames   = 14,
            recovery_frames = 18,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 1.15, height_pct = 1.0 },
            hitStun         = 0.90,
            cooldown_time   = 3.5,
            is_counter      = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                if f >= 2 and f <= 16 then
                    character:SetPartOffset("body",      -0.02,  0.04,  -4.0)
                    character:SetPartOffset("head",       0.00, -0.27,   0.0)
                    character:SetPartOffset("shield",     0.38,  0.02,   2.0)
                    character:SetPartOffset("left_leg",  -0.28,  0.34,  16.0)
                    character:SetPartOffset("right_leg",  0.28,  0.34, -16.0)
                else
                    character:SetPartOffset("shield",    -0.44,  0.06,  -6.0)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.aegis_stance)
                    SpawnVFX(player, { preset = "BlockSpark", x_offset_pct = 0.05, scale = 1.25, lifetime = 0.28, color = { 56, 224, 255 } })
                end
            end,
            on_counter = function(defender, attacker)
                defender.Health = math.min(defender.MAX_HEALTH, defender.Health + AEGIS_HEAL_AMOUNT)
                ApplyHitForce(defender, attacker, AEGIS_COUNTER_DAMAGE, AEGIS_COUNTER_STUN, AEGIS_KNOCKBACK_PCT)
                PlaySkillSfx(defender, SFX.aegis_counter)
                PlaySkillSfx(defender, SFX.aegis_heal)

                SpawnVFX(defender, { preset = "CounterFlash", spawn_at_target = true, scale = 1.35, color = { 56, 224, 255 } })
                SpawnVFX(defender, { preset = "Shockwave", x_offset_pct = 0.06, scale = 1.45, color = { 40, 145, 255 } })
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
            hitbox            = { x_offset_pct = 0.60, y_offset_pct = 0.15, width_pct = 1.05, height_pct = 0.65 },
            hitStun           = 0.55,
            cooldown_time     = 2.8,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local dir = player.FacingRight and 1 or -1
                local f = character.CurrentActionFrame

                if f <= 8 then
                    character:SetPartOffset("body",   -0.03,  0.04, -6.0)
                    character:SetPartOffset("shield",  0.34,  0.04,  8.0)
                elseif f < 16 then
                    character:SetPartOffset("body",    0.07,  0.05, 18.0)
                    character:SetPartOffset("head",    0.10, -0.25,  6.0)
                    character:SetPartOffset("shield",  0.48,  0.04, 12.0)
                else
                    character:SetPartOffset("body",    0.02,  0.02,  6.0)
                    character:SetPartOffset("shield", -0.38,  0.06, -6.0)
                end

                if f == 2 then
                    PlaySkillSfx(player, SFX.tackle_charge)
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
            damage            = 38,
            attack_height     = "mid",
            startup_frames    = 7,
            active_frames     = 4,
            recovery_frames   = 22,
            is_hyperframes    = true,
            hyper_start_frame = 2,
            hyper_frames      = 8,
            hitbox            = { x_offset_pct = 0.50, y_offset_pct = 0.10, width_pct = 0.85, height_pct = 0.70 },
            hitStun           = 1.05,
            cooldown_time     = 4.5,
            is_blockbreak     = true,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                if f <= 6 then
                    character:SetPartOffset("body",   -0.02,  0.04, -4.0)
                    character:SetPartOffset("shield", -0.52,  0.02, -20.0)
                elseif f <= 10 then
                    character:SetPartOffset("body",    0.06,  0.05, 16.0)
                    character:SetPartOffset("head",    0.08, -0.25,  4.0)
                    character:SetPartOffset("shield",  0.36,  0.04, 10.0)
                else
                    character:SetPartOffset("body",    0.02,  0.02,  6.0)
                    character:SetPartOffset("shield", -0.44,  0.06, -6.0)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.grab_lunge)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, SPINEBUSTER_LAUNCH_X_PCT, SPINEBUSTER_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.grab_slam)
                SpawnVFX(attacker, { preset = "Explosion", spawn_at_target = true, scale = 1.30, color = { 56, 224, 255 } })
                SetHitstop(9)
                TriggerImpactFrame(5, 1)
                TriggerScreenShake(14, 16, 14)
            end,
            on_blockbreak = function(attacker, defender)
                ApplyLaunchForce(attacker, defender, 42, 1.15, SPINEBUSTER_LAUNCH_X_PCT, SPINEBUSTER_LAUNCH_Y_PCT)
                PlaySkillSfx(attacker, SFX.grab_slam, { pitch = 0.60 })
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.35, color = { 56, 224, 255 } })
                SetHitstop(10)
                TriggerImpactFrame(6, 2)
                TriggerScreenShake(16, 18, 16)
            end
        },

        sky_snatch = {
            input_trigger     = Keys.KeyTop + Keys.KeyRight,
            animation         = "Titan_Snatch",
            damage            = 28,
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
                if f <= 5 then
                    character:SetPartOffset("body",    0.02,  0.07, 14.0)
                    character:SetPartOffset("shield", -0.34,  0.10, -18.0)
                elseif f <= 13 then
                    character:SetPartOffset("body",    0.03, -0.04, -10.0)
                    character:SetPartOffset("head",    0.04, -0.33,  -6.0)
                    character:SetPartOffset("shield", -0.46, -0.08, -24.0)
                else
                    character:SetPartOffset("body",    0.01,  0.02,  4.0)
                    character:SetPartOffset("shield", -0.44,  0.06, -6.0)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.snatch_swing)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        x_offset_pct = 0.05,
                        y_offset_pct = -0.05,
                        scale        = 1.35,
                        lifetime     = 0.24,
                        flip_y       = true,
                        rotation     = -14,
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
            damage            = 42,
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

                if f < 10 then
                    character:SetPartOffset("body",   -0.02, -0.03, -12.0)
                    character:SetPartOffset("head",    0.00, -0.32,  -6.0)
                    character:SetPartOffset("shield", -0.48, -0.06, -24.0)

                    if f == 1 then
                        PlaySkillSfx(player, SFX.cataclysm_leap)
                        SpawnVFX(player, { preset = "Dust", scale = 1.25 })
                    end

                    player.IsGrounded = false
                    player:Translate(dir * character.WalkSpeed * 1.1 * dt, -character.WalkSpeed * 2.1 * dt)
                elseif f < 20 then
                    character:SetPartOffset("body",    0.06,  0.06,  24.0)
                    character:SetPartOffset("head",    0.10, -0.23,   8.0)
                    character:SetPartOffset("shield", -0.36,  0.10,  14.0)

                    player:Translate(dir * character.WalkSpeed * 1.8 * dt, character.WalkSpeed * 2.9 * dt)
                    if f % 2 == 0 then
                        character:SpawnAfterimage(35, 145, 255)
                    end
                elseif f == 20 then
                    character:SetPartOffset("body",    0.04,  0.05,  14.0)
                    character:SetPartOffset("shield", -0.42,  0.06,  -4.0)

                    PlaySkillSfx(player, SFX.cataclysm_impact, {
                        duck_world    = 0.04,
                        duck_frames   = 16,
                        duck_recovery = 0.65
                    })
                    TriggerScreenShake(16, 22, 18)
                    TriggerImpactFrame(6, 2)
                    SpawnVFX(player, { preset = "Explosion", x_offset_pct = 0.06, y_offset_pct = 0.06, scale = 1.50, color = { 56, 224, 255 } })
                    SpawnVFX(player, { preset = "Shockwave", x_offset_pct = 0.06, y_offset_pct = 0.06, scale = 1.70, color = { 40, 145, 255 } })
                    SpawnVFX(player, { preset = "Dust", scale = 1.5 })

                    CreateProjectile(player, {
                        shader             = "ground_shockwave",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.07,
                        y_offset_pct       = 0.065,
                        speed_x_pct        = 0.52,
                        width_pct          = 0.11,
                        height_pct         = 0.11,
                        damage             = 18,
                        attack_height      = "low",
                        hitStun            = 0.55,
                        color              = { 255, 255, 255 }
                    })
                else
                    character:SetPartOffset("body",    0.02,  0.02,   6.0)
                    character:SetPartOffset("shield", -0.44,  0.06,  -6.0)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.34)
                SpawnVFX(attacker, { preset = "HeavyHitSpark", spawn_at_target = true, scale = 1.45, color = { 56, 224, 255 } })
                SetHitstop(10)
            end,
            on_blockbreak = function(attacker, defender)
                ApplyHitForce(attacker, defender, 48, 1.20, 0.36)
                SpawnVFX(attacker, { preset = "BlockBreak", spawn_at_target = true, scale = 1.45, color = { 56, 224, 255 } })
                SetHitstop(11)
            end
        }
    }
}

return Character