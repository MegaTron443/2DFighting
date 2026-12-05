local SFX = {
    -- Spear Poke (KeyRight)
    poke_thrust        = { sound = "cosmic_light_slash", pitch = 1.45, volume = 0.70 },
    poke_hit           = { sound = "cosmic_light_slash", pitch = 1.25, volume = 0.65 },

    -- Wind Vortex Slash (KeyBottom)
    vortex_slash       = { sound = "cosmic_heavy_slash", pitch = 1.25, volume = 0.85 },
    vortex_hit         = { sound = "cosmic_heavy_slash", pitch = 1.05, volume = 0.80 },

    -- Royal Deflect (KeyLeft)
    deflect_stance     = { sound = "cosmic_light_slash", pitch = 1.60, volume = 0.55 },
    deflect_reflect    = { sound = "prism_chime",        pitch = 1.45, volume = 0.90 },
    deflect_counter    = { sound = "cosmic_heavy_slash", pitch = 1.35, volume = 0.95 },

    -- Gale Launcher (KeyTop)
    gale_cast_heavy    = { sound = "cosmic_heavy_slash", pitch = 1.40, volume = 0.85 },
    gale_cast_wind     = { sound = "cosmic_light_slash", pitch = 1.65, volume = 0.65 },
    gale_hit           = { sound = "cosmic_heavy_slash", pitch = 1.20, volume = 0.85 },

    -- Sky Crescent (KeyTop + KeyRight)
    crescent_slash     = { sound = "cosmic_heavy_slash", pitch = 1.30, volume = 0.90 },
    crescent_hit       = { sound = "cosmic_heavy_slash", pitch = 1.10, volume = 0.85 },

    -- Tempest Shot (KeyTop + KeyBottom)
    tempest_fire       = { sound = "cosmic_heavy_slash", pitch = 1.15, volume = 0.85 },
    tempest_break      = { sound = "cosmic_sub_drop",    pitch = 1.10, volume = 0.90 },

    -- Dragoon Dive (KeyTop + KeyBottom + KeyRight)
    dragoon_leap       = { sound = "cosmic_light_slash", pitch = 1.35, volume = 0.80 },
    dragoon_slam       = { sound = "cosmic_sub_drop",    pitch = 1.05, volume = 0.95 },
    dragoon_vortex_dot = { sound = "cosmic_light_slash", pitch = 1.55, volume = 0.40 },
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
local DRAGOON_VORTEX_RADIUS_PX   = 290.0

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
                width_pct       = 1.00,
                height_pct      = 0.56,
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
                width_pct       = 0.27,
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
                width_pct       = 0.27,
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
                width_pct       = 0.62,
                height_pct      = 0.25,
                rotation        = 0,
                color           = { 34, 145, 84 },
                secondary_color = { 15, 72, 42 },
                glow_color      = { 80, 225, 140 }
            },
            hair = {
                sprite_sheet    = "Assets/Characters/lancer/Hair.png",
                shader          = "lancer_wind",
                z_order         = 7,
                x_offset_pct    = 0.00,
                y_offset_pct    = -0.38,
                width_pct       = 0.68,
                height_pct      = 0.17,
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
                width_pct       = 1.65,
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

        Lance_Vertical_Poke = {
            keyframes = {
                { frame = 0, duration = 5, afterimage = false, weapon_x = -0.50, weapon_y =  0.04, weapon_angle = -45 },
                { frame = 0, duration = 4, afterimage = true,  weapon_x = -0.46, weapon_y = -0.78, weapon_angle = -60 },
                { frame = 0, duration = 8, afterimage = false, weapon_x = -0.22, weapon_y = -0.28, weapon_angle = -60 }
            }
        },

        Lance_Poke = {
            keyframes = {
                { frame = 0, duration = 4, afterimage = false, weapon_x = -0.35, weapon_y = -0.18, weapon_angle = 18 },
                { frame = 0, duration = 3, afterimage = true,  weapon_x =  0.55, weapon_y = -0.22, weapon_angle = 20 },
                { frame = 0, duration = 6, afterimage = false, weapon_x =  0.15, weapon_y = -0.10, weapon_angle = 10 }
            }
        },

        Lance_Sweep = {
            keyframes = {
                { frame = 0, duration = 7,  afterimage = false, weapon_x = 0.44, weapon_y = 0.14, weapon_angle = -95 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = 0.92, weapon_y = 0.42, weapon_angle = -20 },
                { frame = 0, duration = 10, afterimage = false, weapon_x = 0.64, weapon_y = 0.34, weapon_angle = -55 }
            }
        },

        Lance_Sky = {
            keyframes = {
                { frame = 0, duration = 5,  afterimage = false, weapon_x = 0.50, weapon_y = 0.36,  weapon_angle = -35  },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = 0.60, weapon_y = -0.06, weapon_angle = -115 },
                { frame = 0, duration = 8,  afterimage = false, weapon_x = 0.58, weapon_y = 0.16,  weapon_angle = -85  }
            }
        },

        Lance_Dive = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = 0.44, weapon_y = 0.02, weapon_angle = -120 },
                { frame = 0, duration = 12, afterimage = true,  weapon_x = 0.68, weapon_y = 0.42, weapon_angle = -10  },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.60, weapon_y = 0.34, weapon_angle = -55  }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0
            character:SetPartShaderFloat("cape",      "u_PartMode", 0.0)
            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("lance",     "u_PartMode", 4.0)
            character:SetPartShaderFloat("right_arm", "u_PartMode", 5.0)
            character:SetPartShaderFloat("left_arm",  "u_PartMode", 5.0)
            character:SetPartShaderFloat("hair",      "u_PartMode", 0.0)
        end

        local targetFlare = (character.ActiveSkill ~= nil) and 1.25 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 12.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        local breathe = math.sin(animT * 3.8) * 0.012
        local capeWave = math.sin(animT * 4.5) * 3.5
        local speedX = math.abs(player.Velocity.X)
        local isWalking = player.IsGrounded and speedX > 15.0

        local lean = isWalking and 8.0 or 3.0
        character:SetPartOffset("body",  0.0,   0.02 + breathe, lean)
        character:SetPartOffset("head",  0.02, -0.28 + breathe * 1.1, 0.0)
        character:SetPartOffset("hair", -0.02, -0.42 + breathe * 1.15, 0.0)
        character:SetPartOffset("cape", -0.06,  0.06 + breathe, (isWalking and 14.0 or 5.0) + capeWave)

        if player.IsCrouching then
            character:SetPartOffset("body",       0.02,  0.05,  12.0)
            character:SetPartOffset("head",       0.05, -0.25,   0.0)
            character:SetPartOffset("hair",       0.03, -0.35,   0.0)
            character:SetPartOffset("cape",      -0.07,  0.09,  10.0)
            character:SetPartOffset("left_leg",  -0.24,  0.34,  20.0)
            character:SetPartOffset("right_leg",  0.24,  0.34, -20.0)
            character:SetPartOffset("left_arm",  -0.33,  0.07,  20.0)
            character:SetPartOffset("right_arm",  0.30,  0.07, -24.0)
        elseif isWalking then
            local stride = math.sin(animT * 14.0)
            character:SetPartOffset("left_leg",  -0.16 - stride * 0.16, 0.33,  stride * 22.0)
            character:SetPartOffset("right_leg",  0.16 + stride * 0.16, 0.33, -stride * 22.0)
            character:SetPartOffset("left_arm",  -0.35 + stride * 0.05, 0.04,  14.0 - stride * 12.0)
            character:SetPartOffset("right_arm",  0.32 - stride * 0.04, 0.04, -16.0 + stride * 8.0)
        else
            character:SetPartOffset("left_leg",  -0.18, 0.33,   8.0)
            character:SetPartOffset("right_leg",  0.18, 0.33,  -8.0)
            character:SetPartOffset("left_arm",  -0.35, 0.04 + breathe,  14.0 + capeWave * 0.4)
            character:SetPartOffset("right_arm",  0.32, 0.04 + breathe, -16.0 - capeWave * 0.4)
        end

        if character.ActiveSkill == nil then
            local lanceBob = math.sin(animT * 3.2) * 0.012
            local lanceRot = -65.0 + math.sin(animT * 2.5) * 2.0
            character:SetPartOffset("lance", 0.64, 0.46 + lanceBob, lanceRot)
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
            hitbox          = { x_offset_pct = 0.75, y_offset_pct = 0.39, width_pct = 1.75, height_pct = 0.24 },
            hitStun         = 0.28,
            cooldown_time   = 0.38,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local dir = player.FacingRight and 1 or -1

                if f >= 4 and f <= 6 then
                    player:Translate(dir * character.WalkSpeed * 0.85 * dt, 0)
                    character:SetPartOffset("body",       0.06,  0.04,  16.0)
                    character:SetPartOffset("head",       0.10, -0.26,   4.0)
                    character:SetPartOffset("hair",       0.06, -0.40,   4.0)
                    character:SetPartOffset("left_leg",  -0.30,  0.34,  28.0)
                    character:SetPartOffset("right_leg",  0.28,  0.34, -22.0)
                end

                if f == 5 then
                    PlaySkillSfx(player, SFX.poke_thrust)
                    CreateProjectile(player, {
                        shader        = "cosmic_projectile",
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
            hitbox          = { x_offset_pct = -0.85, y_offset_pct = -0.10, width_pct = 2.70, height_pct = 1.05 },
            hitStun         = 0.48,
            cooldown_time   = 1.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                if character.CurrentActionFrame == 7 then
                    PlaySkillSfx(player, SFX.vortex_slash)
                    TriggerScreenShake(6, 4, 8)
                    CreateProjectile(player, {
                        shader             = "wind_vortex",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.0,
                        y_offset_pct       = 0.02,
                        speed_x_pct        = 0.0,
                        speed_y_pct        = 0.0,
                        width_pct          = 0.16,
                        height_pct         = 0.22,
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
            animation       = "Lance_Poke",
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
                if f == 2 then
                    PlaySkillSfx(player, SFX.deflect_stance)
                    SpawnVFX(player, { preset = "BlockSpark", scale = 1.1, lifetime = 0.24, color = { 100, 240, 170 } })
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
            hitbox          = { x_offset_pct = -0.10, y_offset_pct = -0.70, width_pct = 1.45, height_pct = 1.00 },
            hitStun         = 0.95,
            cooldown_time   = 1.4,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame

                if f >= 1 and f <= 4 then
                    character:SetPartOffset("body",       0.00,  0.06,  8.0)
                    character:SetPartOffset("head",       0.02, -0.24,  0.0)
                    character:SetPartOffset("hair",      -0.02, -0.38,  0.0)
                    character:SetPartOffset("left_leg",  -0.24,  0.35,  18.0)
                    character:SetPartOffset("right_leg",  0.24,  0.35, -18.0)
                elseif f >= 5 and f <= 9 then
                    character:SetPartOffset("body",       0.00, -0.04,  -6.0)
                    character:SetPartOffset("head",       0.00, -0.33,  -6.0)
                    character:SetPartOffset("hair",      -0.04, -0.47,  -6.0)
                    character:SetPartOffset("right_arm",  0.24, -0.10, -135.0)
                end

                if f == 6 then
                    PlaySkillSfx(player, SFX.gale_cast_heavy)
                    PlaySkillSfx(player, SFX.gale_cast_wind)

                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        x_offset_pct = 0.02,
                        y_offset_pct = 0.04,
                        scale        = 1.15,
                        lifetime     = 0.24,
                        color        = { 100, 245, 170 }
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
                        x_offset_pct       = 0.0,
                        y_offset_pct       = -0.14,
                        speed_x_pct        = 0.0,
                        speed_y_pct        = 0.0,
                        width_pct          = 0.12,
                        height_pct         = 0.21,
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
                if character.CurrentActionFrame == 6 then
                    PlaySkillSfx(player, SFX.crescent_slash)
                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        x_offset_pct = 0.06,
                        y_offset_pct = -0.06,
                        scale        = 1.45,
                        lifetime     = 0.24,
                        flip_y       = true,
                        rotation     = -12,
                        color        = { 80, 235, 145 }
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
            animation       = "Lance_Poke",
            damage          = 0,
            startup_frames  = 9,
            active_frames   = 4,
            recovery_frames = 12,
            cooldown_time   = 2.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                if character.CurrentActionFrame == 9 then
                    PlaySkillSfx(player, SFX.tempest_fire)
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
            damage            = 16,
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

                if f == 1 then
                    character.CustomData["dive_landed"] = 0
                    player.IsGrounded = false
                    player:SetVelocityPct(dir * 0.26, DRAGOON_LEAP_VEL_Y_PCT)
                    PlaySkillSfx(player, SFX.dragoon_leap)
                    SpawnVFX(player, { preset = "Dust", scale = 1.1 })
                elseif f == 8 then
                    player:SetVelocityPct(dir * DRAGOON_DIVE_VEL_X_PCT, DRAGOON_DIVE_VEL_Y_PCT)
                elseif f >= 9 and f <= 18 and (character.CustomData["dive_landed"] or 0) == 0 then
                    if player.IsGrounded or f == 16 then
                        character.CustomData["dive_landed"] = 1
                        player:SetVelocityPct(0, 0)

                        TriggerScreenShake(12, 16, 16)
                        PlaySkillSfx(player, SFX.dragoon_slam, {
                            duck_world    = 0.08,
                            duck_frames   = 12,
                            duck_recovery = 0.50
                        })
                        SpawnVFX(player, { preset = "Shockwave", scale = 1.6, lifetime = 0.35, color = { 90, 240, 160 } })
                        SpawnVFX(player, { preset = "Dust", scale = 1.4 })

                        local tickAcc = 0.0
                        CreateProjectile(player, {
                            shader             = "wind_vortex",
                            rotate_to_velocity = false,
                            x_offset_pct       = 0.05,
                            y_offset_pct       = -0.04,
                            speed_x_pct        = 0.0,
                            speed_y_pct        = 0.0,
                            width_pct          = 0.24,
                            height_pct         = 0.34,
                            damage             = 5,
                            hitStun            = 0.22,
                            knockback_pct      = 0.0,
                            is_blockbreak      = true,
                            destroy_on_hit     = false,
                            lifetime           = 2.2,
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
                                if tickAcc >= 0.22 then
                                    tickAcc = 0.0
                                    proj:ResetHit()
                                end
                            end,
                            on_hit             = function(owner, hit_player, proj)
                                ApplyHitForce(owner, hit_player, 5, 0.22, 0.0)
                                PlaySkillSfx(owner, SFX.dragoon_vortex_dot)
                            end
                        })
                    end
                end
            end,
            on_blockbreak = function(attacker, defender)
                ApplyHitForce(attacker, defender, 20, 0.85, 0.10)
            end
        }
    }
}

return Character