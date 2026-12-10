local MAX_TENSION            = 100.0
local TENSION_GAIN_SEC       = 36.0
local TENSION_DRAIN_FWD      = 45.0

local VAULT_BACK_VEL_PCT     = -0.45
local VAULT_UP_VEL_PCT       = -0.64

local CYBER_WHITE            = { 238, 245, 255 }
local CYBER_SLATE            = { 38, 44, 58 }
local CYBER_BLUE             = { 55, 195, 255 }
local CYBER_OVERWOUND        = { 180, 246, 255 }

local SFX = {
    bow_fire          = { sound = "cyber_bow_twang",      pitch = 1.02, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },
    bow_overwound     = { sound = "vesper_bow_overwound", pitch = 0.95, volume = 0.92, pitch_jitter = 0.04, volume_jitter = 0.05 },
    zenith_ricochet   = { sound = "vesper_ricochet_ping", pitch = 1.00, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    pylon_plant       = { sound = "vesper_pylon_deploy",  pitch = 1.00, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    pylon_lock        = { sound = "vesper_pylon_lock",    pitch = 0.98, volume = 0.84, pitch_jitter = 0.03, volume_jitter = 0.04 },
    shotgun_blast     = { sound = "cyber_shotgun",        pitch = 0.98, volume = 0.90, pitch_jitter = 0.06, volume_jitter = 0.06 },
    shotgun_hit       = { sound = "vesper_shotgun_hit",   pitch = 0.98, volume = 0.86, pitch_jitter = 0.05, volume_jitter = 0.05 },
    snare_fire        = { sound = "vesper_snare_fire",    pitch = 1.00, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    snare_hit         = { sound = "vesper_snare_hit",     pitch = 0.96, volume = 0.88, pitch_jitter = 0.03, volume_jitter = 0.04 },
    orrery_charge     = { sound = "vesper_orrery_charge",       pitch = 0.94, volume = 0.90, pitch_jitter = 0.02, volume_jitter = 0.04 },
    orrery_fire       = { sound = "vesper_orrery_beam",         pitch = 0.98, volume = 0.94, pitch_jitter = 0.05, volume_jitter = 0.05, duck_world = 0.12, duck_frames = 14, duck_recovery = 0.55 },
    orrery_focused    = { sound = "vesper_orrery_beam_charged", pitch = 0.94, volume = 0.98, pitch_jitter = 0.05, volume_jitter = 0.05, duck_world = 0.06, duck_frames = 18, duck_recovery = 0.65 },
    orrery_hit        = { sound = "vesper_orrery_hit",          pitch = 0.96, volume = 0.96, pitch_jitter = 0.05, volume_jitter = 0.05, duck_world = 0.08, duck_frames = 20, duck_recovery = 0.70 },
    orrery_hit_charged = { sound = "vesper_orrery_hit_charged", pitch = 0.92, volume = 1.00, pitch_jitter = 0.05, volume_jitter = 0.05, duck_world = 0.04, duck_frames = 26, duck_recovery = 0.85 },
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

local function Clamp(v, lo, hi)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
end

local function FacingDir(player)
    return player.FacingRight and 1 or -1
end

local function EquipWeapon(character, weaponName)
    local useShotgun = (weaponName == "shotgun")
    character:SetPartVisible("bow",     not useShotgun)
    character:SetPartVisible("shotgun", useShotgun)
    -- Show thigh-holstered shotgun on coat whenever the Rail-Bow is equipped
    character:SetShaderFloat("u_ShotgunHolstered", useShotgun and 0.0 or 1.0)
end

local function ResetPose(character)
    EquipWeapon(character, "bow")
    character:SetPartOffset("bow", 0.24, 0.21, -45.0)
    character:SetShaderFloat("u_UltState", 0.0)
end

local Character = {
    name = "Vesper",
    description = [[
CYBER-BALLISTICS RAIL-ARCHER
Wields a high-tension cyber rail-bow paired with a compact self-defense scattergun.

PASSIVE (Escapement Winding):
Holding position or retreating winds Bow Tension (0-100). At 100 Tension, Vector Bolt fires at hyper-velocity and ricochets off arena walls. Advancing drains Tension.

MOVE LIST:
- Vector Bolt (Right): High-velocity rail arrow (ricochets off back wall at 100 Tension).
- Zenith Arc (Top): Fires toward the midpoint ceiling between fighters, ricocheting down onto the foe.
- Pylon Stake (Bottom): Plants a cyber beacon that splits Vector Bolts and concentrates Grand Orrery.
- Recoil Vault (Left): Draws cyber-shotgun for a point-blank blast that launches Vesper backward.
- Tether Snare (Top+Bottom): Fires a magnetic bola that slows opponent movement and jumps.
- Apex Volley (Top+Right): Point-blank 3-pellet shotgun spread to punish rushdown.
- Grand Orrery (Top+Bottom+Right): Long-charge full-screen rail beam; consumes an active Pylon to become a narrow, high-damage block-breaking lance.
]],

    physics = {
        width_pct      = 0.045,
        height_pct     = 0.195,
        walk_speed_pct = 0.28,
        jump_force_pct = -0.70,
        gravity_pct    = 1.42,
        friction       = 0.84
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = CYBER_WHITE,
        shader       = "vesper_cyber",

        parts = {
            left_leg = {
                sprite_sheet    = "Assets/Characters/vesper/Left_leg.png",
                shader          = "vesper_cyber",
                z_order         = 1,
                x_offset_pct    = -0.18,
                y_offset_pct    = 0.34,
                width_pct       = 0.24,
                height_pct      = 0.34,
                rotation        = 8,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            },
            right_leg = {
                sprite_sheet    = "Assets/Characters/vesper/Right_leg.png",
                shader          = "vesper_cyber",
                z_order         = 2,
                x_offset_pct    = 0.18,
                y_offset_pct    = 0.34,
                width_pct       = 0.24,
                height_pct      = 0.34,
                rotation        = -8,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            },
            body = {
                sprite_sheet    = "Assets/Characters/vesper/Body.png",
                shader          = "vesper_cyber",
                z_order         = 3,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.02,
                width_pct       = 0.72,
                height_pct      = 0.44,
                rotation        = 4,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            },
            head = {
                sprite_sheet    = "Assets/Characters/vesper/Head.png",
                shader          = "vesper_cyber",
                z_order         = 4,
                x_offset_pct    = 0.02,
                y_offset_pct    = -0.28,
                width_pct       = 0.54,
                height_pct      = 0.22,
                rotation        = 0,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            },
            bow = {
                sprite_sheet    = "Assets/Characters/vesper/Bow.png",
                shader          = "vesper_cyber",
                z_order         = 5,
                is_socket       = true,
                visible         = true,
                x_offset_pct    = 0.24,
                y_offset_pct    = 0.21,
                width_pct       = 1.36,
                height_pct      = 0.56,
                rotation        = -45,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            },
            shotgun = {
                sprite_sheet    = "Assets/Characters/vesper/Shotgun.png",
                shader          = "vesper_cyber",
                z_order         = 6,
                is_socket       = true,
                visible         = false,
                x_offset_pct    = 0.30,
                y_offset_pct    = 0.04,
                width_pct       = 0.92,
                height_pct      = 0.215,
                rotation        = 0,
                color           = CYBER_WHITE,
                secondary_color = CYBER_SLATE,
                glow_color      = CYBER_BLUE
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        Bow_Shot = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = -0.06, weapon_y =  0.00, weapon_angle = -5 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.08, weapon_y = -0.01, weapon_angle =  6 },
                { frame = 0, duration = 10, afterimage = false, weapon_x =  0.00, weapon_y =  0.00, weapon_angle =  0 }
            }
        },

        Bow_Zenith = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.04, weapon_y = -0.06, weapon_angle =  0 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.02, weapon_y = -0.10, weapon_angle = -6 },
                { frame = 0, duration = 12, afterimage = false, weapon_x =  0.00, weapon_y = -0.03, weapon_angle =  0 }
            }
        },

        Bow_Pylon = {
            keyframes = {
                { frame = 0, duration = 8,  afterimage = false, weapon_x = -0.02, weapon_y = -0.02, weapon_angle = 20 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x =  0.08, weapon_y =  0.06, weapon_angle = 40 },
                { frame = 0, duration = 11, afterimage = false, weapon_x =  0.02, weapon_y =  0.02, weapon_angle = 12 }
            }
        },

        Shotgun_Blast = {
            keyframes = {
                { frame = 0, duration = 4,  afterimage = false, weapon_x = -0.02, weapon_y =  0.00, weapon_angle =  -4 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x = -0.14, weapon_y = -0.04, weapon_angle = -20 },
                { frame = 0, duration = 10, afterimage = false, weapon_x =  0.02, weapon_y =  0.00, weapon_angle =  -2 }
            }
        },

        Bow_Orrery = {
            keyframes = {
                { frame = 0, duration = 22, afterimage = false, weapon_x =  0.06, weapon_y =  0.00, weapon_angle =   0 },
                { frame = 0, duration = 6,  afterimage = true,  weapon_x = -0.14, weapon_y = -0.03, weapon_angle = -14 },
                { frame = 0, duration = 24, afterimage = false, weapon_x =  0.00, weapon_y =  0.00, weapon_angle =  -2 }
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
            character:SetPartShaderFloat("bow",       "u_PartMode", 3.0)
            character:SetPartShaderFloat("shotgun",   "u_PartMode", 4.0)
            character:SetShaderColor("u_OverwoundColor", CYBER_OVERWOUND[1], CYBER_OVERWOUND[2], CYBER_OVERWOUND[3])
            character:SetShaderFloat("u_UltState", 0.0)
            character:SetShaderFloat("u_ShotgunHolstered", 1.0)
        end

        -- Sync Ult visor glow state (active during Grand Orrery)
        local isUlt = (character.ActiveSkill ~= nil and character.ActiveSkill.Name == "grand_orrery")
        local targetUlt = isUlt and 1.0 or 0.0
        local curUlt = character.CustomData["ult_glow"] or 0.0
        curUlt = curUlt + (targetUlt - curUlt) * math.min(1.0, dt * 14.0)
        character.CustomData["ult_glow"] = curUlt
        character:SetShaderFloat("u_UltState", curUlt)

        -- Push Pylon gyro-ring lock & Charge flare uniforms to vesper_cyber.fs
        character:SetShaderFloat("u_PylonActive", (character.CustomData["pylon_active"] or 0) == 1 and 1.0 or 0.0)

        local targetFlare = (character.ActiveSkill ~= nil) and (isUlt and 1.85 or 1.15) or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 12.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_ChargeIntensity", curFlare)

        -- Subtle idle / walk / crouch / airborne motion on trench vest, hood, greaves & bow
        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT
        local breathe = math.sin(animT * 3.8) * 0.012
        local speedX = math.abs(player.Velocity.X)
        local isWalking = player.IsGrounded and speedX > 15.0

        local bodyLean = isWalking and 9.0 or 4.0
        if not player.IsGrounded then
            bodyLean = (player.Velocity.Y < 0) and -6.0 or 10.0
        end

        if character.ActiveSkill == nil then
            character:SetPartOffset("body", 0.0, 0.02 + breathe, bodyLean)
            character:SetPartOffset("head", 0.02, -0.28 + breathe * 1.1, bodyLean * 0.3)

            if not player.IsGrounded then
                character:SetPartOffset("left_leg",  -0.22, 0.31,  22.0)
                character:SetPartOffset("right_leg",  0.22, 0.33, -14.0)
            elseif player.IsCrouching then
                character:SetPartOffset("body",      0.02,  0.05, 12.0)
                character:SetPartOffset("head",      0.05, -0.25, 0.0)
                character:SetPartOffset("left_leg",  -0.24, 0.34, 20.0)
                character:SetPartOffset("right_leg",  0.24, 0.34, -20.0)
            elseif isWalking then
                local stride = math.sin(animT * 14.0)
                character:SetPartOffset("left_leg",  -0.16 - stride * 0.16, 0.34,  stride * 22.0)
                character:SetPartOffset("right_leg",  0.16 + stride * 0.16, 0.34, -stride * 22.0)
            else
                character:SetPartOffset("left_leg",  -0.18, 0.34,  8.0)
                character:SetPartOffset("right_leg",  0.18, 0.34, -8.0)
            end

            EquipWeapon(character, "bow")
            character:SetPartOffset("bow", 0.24, 0.21 + breathe, -45.0 + math.sin(animT * 2.6) * 2.2)
        end

        -- Spawn queued Pylon split shards safely outside ProjectileManager's foreach loop
        if (character.CustomData["pending_split"] or 0) == 1 then
            character.CustomData["pending_split"] = 0
            local splitX = character.CustomData["pending_split_x"] or player.PosX
            local splitY = character.CustomData["pending_split_y"] or player.PosY
            local splitDir = character.CustomData["pending_split_dir"] or FacingDir(player)

            local offsetX = (splitX - player.PosX) / PhysicsEngine.LogicalWidth
            local offsetY = (splitY - player.PosY) / PhysicsEngine.LogicalHeight
            if not player.FacingRight then
                offsetX = -offsetX
            end

            local speedDir = (splitDir == FacingDir(player)) and 1 or -1
            for _, vy in ipairs({ -0.22, 0.22 }) do
                CreateProjectile(player, {
                    sprite_sheet       = "Assets/Characters/vesper/Arrow.png",
                    x_offset_pct       = offsetX,
                    y_offset_pct       = offsetY,
                    speed_x_pct        = 0.68 * speedDir,
                    speed_y_pct        = vy,
                    width_pct          = 0.044,
                    height_pct         = 0.015,
                    damage             = 7,
                    hitStun            = 0.24,
                    lifetime           = 1.1,
                    rotate_to_velocity = true,
                    shader             = "vesper_arrow",
                    color              = CYBER_OVERWOUND
                })
            end
        end

        -- Tension winding & forward-movement drain
        local tension = character.CustomData["tension"] or 0.0
        local dir = FacingDir(player)
        local movingForward = (player.Velocity.X * dir) > 15.0

        if movingForward then
            tension = Clamp(tension - TENSION_DRAIN_FWD * dt, 0.0, MAX_TENSION)
        elseif character.ActiveSkill == nil then
            tension = Clamp(tension + TENSION_GAIN_SEC * dt, 0.0, MAX_TENSION)
        end

        character.CustomData["tension"] = tension
        character:SetShaderFloat("u_TensionRatio", tension / MAX_TENSION)

        -- Pylon lifetime countdown
        local pylonTimer = character.CustomData["pylon_timer"] or 0.0
        if pylonTimer > 0.0 then
            pylonTimer = math.max(0.0, pylonTimer - dt)
            character.CustomData["pylon_timer"] = pylonTimer
            if pylonTimer <= 0.0 then
                character.CustomData["pylon_active"] = 0
            end
        end

        -- Rollback-safe Tether Snare damping
        local snareTimer = character.CustomData["snare_timer"] or 0.0
        if snareTimer > 0.0 then
            snareTimer = math.max(0.0, snareTimer - dt)
            character.CustomData["snare_timer"] = snareTimer

            local opp = player.TargetOpponent
            if opp ~= nil and opp.IsAlive and not opp.IsInHitstun then
                local oppChar = opp.CurrentCharacter
                if oppChar ~= nil and oppChar.ActiveSkill == nil then
                    local maxWalk = oppChar.WalkSpeed * 0.55
                    if math.abs(opp.Velocity.X) > maxWalk then
                        local signX = opp.Velocity.X >= 0 and 1 or -1
                        opp:SetVelocity(signX * maxWalk, opp.Velocity.Y)
                    end
                    if not opp.IsGrounded and opp.Velocity.Y < 0 then
                        opp:SetVelocity(opp.Velocity.X, opp.Velocity.Y + oppChar.Gravity * 0.45 * dt)
                    end
                end
            end
        end
    end,

    skills = {
        assist = {
            input_trigger   = 0,
            animation       = "Bow_Shot",
            damage          = 0,
            startup_frames  = 6,
            active_frames   = 3,
            recovery_frames = 10,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.30,
            cooldown_time   = 0.0,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "bow")
                if character.CurrentActionFrame == 6 then
                    PlaySkillSfx(player, SFX.bow_fire)
                    SpawnVFX(player, {
                        preset       = "Shockwave",
                        shader       = "vesper_ricochet",
                        x_offset_pct = 0.05,
                        y_offset_pct = -0.02,
                        scale        = 0.55,
                        lifetime     = 0.18,
                        color        = CYBER_BLUE
                    })
                    CreateProjectile(player, {
                        sprite_sheet       = "Assets/Characters/vesper/Arrow.png",
                        x_offset_pct       = 0.06,
                        y_offset_pct       = -0.02,
                        speed_x_pct        = 0.68,
                        width_pct          = 0.060,
                        height_pct         = 0.018,
                        damage             = 11,
                        hitStun            = 0.30,
                        knockback_pct      = 0.08,
                        lifetime           = 1.6,
                        rotate_to_velocity = true,
                        shader             = "vesper_arrow",
                        color              = CYBER_BLUE
                    })
                end
            end
        },

        vector_bolt = {
            input_trigger   = Keys.KeyRight,
            animation       = "Bow_Shot",
            damage          = 0,
            startup_frames  = 6,
            active_frames   = 3,
            recovery_frames = 10,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.30,
            cooldown_time   = 0.65,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "bow")
                local f = character.CurrentActionFrame
                if f <= 5 then
                    character:SetPartOffset("body", -0.01, 0.02, -2.0)
                    -- Pull laser bowstring taut during startup
                    character:SetShaderFloat("u_TensionRatio", math.max(character.CustomData["tension"] or 0.0, f * 18.0) / MAX_TENSION)
                elseif f <= 8 then
                    character:SetPartOffset("body", -0.02, 0.02, -5.0)
                end

                if f == 6 then
                    local tension = character.CustomData["tension"] or 0.0
                    local overwound = tension >= MAX_TENSION
                    if overwound then
                        character.CustomData["tension"] = 0.0
                        PlaySkillSfx(player, SFX.bow_overwound)
                        TriggerScreenShake(5, 3, 5)
                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "vesper_ricochet",
                            x_offset_pct = 0.06,
                            y_offset_pct = -0.02,
                            scale        = 0.85,
                            lifetime     = 0.22,
                            color        = CYBER_OVERWOUND
                        })
                    else
                        PlaySkillSfx(player, SFX.bow_fire)
                    end

                    local boltId = (character.CustomData["bolt_seq"] or 0) + 1
                    character.CustomData["bolt_seq"] = boltId
                    character.CustomData["bolt_bounced_" .. boltId] = 0
                    character.CustomData["bolt_split_" .. boltId] = 0

                    CreateProjectile(player, {
                        sprite_sheet       = "Assets/Characters/vesper/Arrow.png",
                        x_offset_pct       = 0.06,
                        y_offset_pct       = -0.02,
                        speed_x_pct        = overwound and 0.88 or 0.64,
                        width_pct          = overwound and 0.080 or 0.060,
                        height_pct         = overwound and 0.022 or 0.018,
                        damage             = overwound and 16 or 11,
                        hitStun            = overwound and 0.40 or 0.30,
                        knockback_pct      = overwound and 0.16 or 0.08,
                        lifetime           = 1.8,
                        rotate_to_velocity = true,
                        shader             = "vesper_arrow",
                        color              = overwound and CYBER_OVERWOUND or CYBER_BLUE,
                        trajectory         = function(proj, pDt)
                            local bounceKey = "bolt_bounced_" .. boltId
                            if overwound and (character.CustomData[bounceKey] or 0) == 0 then
                                local hitLeft  = proj.VelX < 0 and (proj.PosX - proj.Width * 0.5) <= PhysicsEngine.LeftBoundary
                                local hitRight = proj.VelX > 0 and (proj.PosX + proj.Width * 0.5) >= PhysicsEngine.RightBoundary
                                if hitLeft or hitRight then
                                    character.CustomData[bounceKey] = 1
                                    proj:SetVelocity(-proj.VelX, proj.VelY)
                                    proj:ResetHit()
                                    PlaySkillSfx(player, SFX.zenith_ricochet, { pitch = 1.00 })
                                    SpawnVFX(player, {
                                        preset       = "Shockwave",
                                        shader       = "vesper_ricochet",
                                        x_offset_pct = (proj.PosX - player.PosX) / PhysicsEngine.LogicalWidth * FacingDir(player),
                                        y_offset_pct = (proj.PosY - player.PosY) / PhysicsEngine.LogicalHeight,
                                        scale        = 0.85,
                                        lifetime     = 0.22,
                                        color        = CYBER_OVERWOUND
                                    })
                                end
                            end

                            local splitKey = "bolt_split_" .. boltId
                            if (character.CustomData[splitKey] or 0) == 0 and (character.CustomData["pylon_active"] or 0) == 1 then
                                local px = character.CustomData["pylon_x"] or 0
                                if math.abs(proj.PosX - px) < 24.0 then
                                    character.CustomData[splitKey]          = 1
                                    character.CustomData["pending_split"]     = 1
                                    character.CustomData["pending_split_x"]   = proj.PosX
                                    character.CustomData["pending_split_y"]   = proj.PosY
                                    character.CustomData["pending_split_dir"] = proj.VelX >= 0 and 1 or -1
                                    PlaySkillSfx(player, SFX.zenith_ricochet, { pitch = 1.04 })
                                    SpawnVFX(player, {
                                        preset       = "Shockwave",
                                        shader       = "vesper_ricochet",
                                        x_offset_pct = (proj.PosX - player.PosX) / PhysicsEngine.LogicalWidth * FacingDir(player),
                                        y_offset_pct = (proj.PosY - player.PosY) / PhysicsEngine.LogicalHeight,
                                        scale        = 0.80,
                                        lifetime     = 0.22,
                                        color        = CYBER_OVERWOUND
                                    })
                                end
                            end
                        end
                    })
                end
            end
        },

        zenith_arc = {
            input_trigger   = Keys.KeyTop,
            animation       = "Bow_Zenith",
            damage          = 0,
            attack_height   = "overhead",
            startup_frames  = 8,
            active_frames   = 3,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.36,
            cooldown_time   = 1.5,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "bow")

                local opp = player.TargetOpponent
                local targetX = (opp ~= nil) and opp.PosX or (player.PosX + FacingDir(player) * 320.0)
                local midX = (player.PosX + targetX) * 0.5
                local dxHalf = midX - player.PosX

                local topY = PhysicsEngine.GroundY - player.ScreenHeight * 0.78
                local dyUp = math.max(120.0, player.PosY - topY)
                local flightTime = 0.34
                local vx = dxHalf / flightTime
                local vyUp = -dyUp / flightTime

                local launchAngleDeg = math.deg(math.atan(vyUp, math.max(1.0, math.abs(vx))))
                character:SetPartOffset("bow", 0.20, 0.14, launchAngleDeg - 45.0)
                character:SetPartOffset("head", 0.02, -0.29, -12.0)

                if character.CurrentActionFrame == 8 then
                    PlaySkillSfx(player, SFX.bow_fire, { pitch = 1.05 })

                    local proj = CreateProjectile(player, {
                        sprite_sheet       = "Assets/Characters/vesper/Arrow.png",
                        x_offset_pct       = 0.02,
                        y_offset_pct       = -0.06,
                        speed_x_pct        = (vx / PhysicsEngine.LogicalWidth) * FacingDir(player),
                        speed_y_pct        = vyUp / PhysicsEngine.LogicalHeight,
                        width_pct          = 0.060,
                        height_pct         = 0.020,
                        damage             = 14,
                        hitStun            = 0.38,
                        attack_height      = "overhead",
                        lifetime           = 1.4,
                        rotate_to_velocity = true,
                        shader             = "vesper_arrow",
                        color              = CYBER_OVERWOUND,
                        trajectory         = function(p, pDt)
                            p.RotateToVelocity = true

                            if p.VelY < 0 and p.PosY <= topY then
                                p:SetVelocity(vx, math.abs(vyUp))
                                PlaySkillSfx(player, SFX.zenith_ricochet)
                                SpawnVFX(player, {
                                    preset       = "HitSpark",
                                    shader       = "vesper_ricochet",
                                    x_offset_pct = (p.PosX - player.PosX) / PhysicsEngine.LogicalWidth * FacingDir(player),
                                    y_offset_pct = (p.PosY - player.PosY) / PhysicsEngine.LogicalHeight,
                                    scale        = 1.0,
                                    lifetime     = 0.24,
                                    color        = CYBER_OVERWOUND
                                })
                            end
                        end
                    })

                    if proj ~= nil then
                        proj.RotateToVelocity = true
                        proj:SetVelocity(vx, vyUp)
                    end
                end
            end
        },

        pylon_stake = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Bow_Pylon",
            damage          = 0,
            startup_frames  = 8,
            active_frames   = 3,
            recovery_frames = 11,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.28,
            cooldown_time   = 2.4,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "bow")
                character:SetPartOffset("body", 0.02, 0.03, 12.0)

                if character.CurrentActionFrame == 8 then
                    PlaySkillSfx(player, SFX.pylon_plant)
                    CreateProjectile(player, {
                        x_offset_pct       = 0.05,
                        y_offset_pct       = 0.0,
                        speed_x_pct        = 0.44,
                        speed_y_pct        = 0.50,
                        width_pct          = 0.034,
                        height_pct         = 0.095,
                        damage             = 9,
                        hitStun            = 0.28,
                        lifetime           = 5.0,
                        destroy_on_hit     = false,
                        rotate_to_velocity = false,
                        shader             = "vesper_pylon",
                        color              = CYBER_BLUE,
                        trajectory         = function(proj, pDt)
                            local groundY = PhysicsEngine.GetEffectiveGroundY(proj.Position)
                            if proj.VelY > 0 and (proj.PosY + proj.Height * 0.5) >= groundY then
                                proj.Position = NewVec2(proj.PosX, groundY - proj.Height * 0.5)
                                proj:SavePreviousState()
                                proj:SetVelocity(0, 0)
                                character.CustomData["pylon_active"] = 1
                                character.CustomData["pylon_timer"]  = 4.8
                                character.CustomData["pylon_x"]      = proj.PosX
                                character.CustomData["pylon_y"]      = proj.PosY
                                PlaySkillSfx(player, SFX.pylon_lock)
                                SpawnVFX(player, {
                                    preset       = "Shockwave",
                                    shader       = "vesper_ricochet",
                                    x_offset_pct = (proj.PosX - player.PosX) / PhysicsEngine.LogicalWidth * FacingDir(player),
                                    y_offset_pct = (proj.PosY - player.PosY) / PhysicsEngine.LogicalHeight,
                                    scale        = 0.9,
                                    lifetime     = 0.26,
                                    color        = CYBER_BLUE
                                })
                            end
                        end
                    })
                end
            end
        },

        recoil_vault = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Shotgun_Blast",
            damage          = 10,
            startup_frames  = 4,
            active_frames   = 4,
            recovery_frames = 10,
            hitbox          = { x_offset_pct = 0.55, y_offset_pct = 0.20, width_pct = 1.45, height_pct = 0.55 },
            hitStun         = 0.35,
            cooldown_time   = 1.9,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "shotgun")
                local f = character.CurrentActionFrame
                if f >= 4 and f <= 12 then
                    character:SetPartOffset("body",      -0.03,  0.02, -14.0)
                    character:SetPartOffset("left_leg",  -0.26,  0.30,  32.0)
                    character:SetPartOffset("right_leg",  0.22,  0.34,  12.0)
                end

                if f == 4 then
                    player.IsGrounded = false
                    player:SetVelocityPct(FacingDir(player) * VAULT_BACK_VEL_PCT, VAULT_UP_VEL_PCT)
                    PlaySkillSfx(player, SFX.shotgun_blast)
                    TriggerScreenShake(7, 5, 6)
                    SpawnVFX(player, { preset = "HeavyHitSpark", shader = "vesper_shotgun_blast", x_offset_pct = 0.055, y_offset_pct = 0.0, scale = 0.90, lifetime = 0.22, color = CYBER_OVERWOUND })
                    character:SpawnAfterimage(55, 195, 255)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyHitForce(attacker, defender, skill.Damage, skill.HitStun, 0.26)
                PlaySkillSfx(attacker, SFX.shotgun_hit)
                SetHitstop(3)
            end
        },

        tether_snare = {
            input_trigger   = Keys.KeyTop + Keys.KeyBottom,
            animation       = "Bow_Shot",
            damage          = 0,
            startup_frames  = 7,
            active_frames   = 3,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.34,
            cooldown_time   = 3.2,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "bow")
                if character.CurrentActionFrame == 7 then
                    PlaySkillSfx(player, SFX.snare_fire)
                    CreateProjectile(player, {
                        x_offset_pct  = 0.06,
                        y_offset_pct  = -0.01,
                        speed_x_pct   = 0.58,
                        width_pct     = 0.052,
                        height_pct    = 0.045,
                        damage        = 8,
                        hitStun       = 0.34,
                        knockback_pct = 0.04,
                        lifetime      = 1.6,
                        shader        = "vesper_snare",
                        color         = CYBER_BLUE,
                        on_hit        = function(owner, target, proj)
                            local ch = owner.CurrentCharacter
                            if ch ~= nil then
                                ch.CustomData["snare_timer"] = 2.4
                            end
                            ApplyHitForce(owner, target, 8, 0.34, 0.04)
                            PlaySkillSfx(owner, SFX.snare_hit)
                            SpawnVFX(owner, { preset = "Shockwave", shader = "vesper_ricochet", spawn_at_target = true, scale = 1.1, lifetime = 0.28, color = CYBER_BLUE })
                        end
                    })
                end
            end
        },

        apex_volley = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Shotgun_Blast",
            damage          = 0,
            startup_frames  = 5,
            active_frames   = 3,
            recovery_frames = 12,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.30,
            cooldown_time   = 2.1,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                EquipWeapon(character, "shotgun")
                local f = character.CurrentActionFrame
                if f <= 4 then
                    character:SetPartOffset("body", 0.03, 0.02, 10.0)
                elseif f <= 8 then
                    character:SetPartOffset("body", -0.02, 0.02, -8.0)
                end

                if f == 5 then
                    PlaySkillSfx(player, SFX.shotgun_blast, { pitch = 1.00 })
                    TriggerScreenShake(8, 4, 6)
                    SpawnVFX(player, { preset = "HeavyHitSpark", shader = "vesper_shotgun_blast", x_offset_pct = 0.055, scale = 0.95, lifetime = 0.24, color = CYBER_OVERWOUND })

                    local spreads = { -0.24, 0.0, 0.24 }
                    for _, sy in ipairs(spreads) do
                        CreateProjectile(player, {
                            x_offset_pct       = 0.06,
                            y_offset_pct       = -0.01,
                            speed_x_pct        = 0.72,
                            speed_y_pct        = sy,
                            width_pct          = 0.038,
                            height_pct         = 0.016,
                            damage             = 7,
                            hitStun            = 0.28,
                            knockback_pct      = 0.14,
                            lifetime           = 0.38,
                            rotate_to_velocity = true,
                            shader             = "vesper_pellet",
                            color              = CYBER_OVERWOUND
                        })
                    end
                end
            end
        },

        grand_orrery = {
            input_trigger     = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation         = "Bow_Orrery",
            damage            = 0,
            attack_height     = "mid",
            startup_frames    = 22,
            active_frames     = 6,
            recovery_frames   = 24,
            is_hyperframes    = true,
            hyper_start_frame = 4,
            hyper_frames      = 16,
            hitbox            = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun           = 0.90,
            cooldown_time     = 8.0,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                EquipWeapon(character, "bow")
                character:SetShaderFloat("u_UltState", 1.0)
                local f = character.CurrentActionFrame

                if f == 1 then
                    PlaySkillSfx(player, SFX.orrery_charge)
                    TriggerPaletteShift(0.10, 0.45, 0.85, 0.40, 18, 0.30)
                end

                if f >= 4 and f <= 20 then
                    character:SetPartOffset("body", -0.02, 0.01, -4.0)
                    -- Draw the laser bowstring to maximum during Grand Orrery charge
                    character:SetShaderFloat("u_TensionRatio", 1.0)
                    if f % 4 == 0 then
                        SpawnVFX(player, { preset = "HealGlow", shader = "vesper_orrery_charge", x_offset_pct = 0.06, scale = 1.35, lifetime = 0.24, color = CYBER_OVERWOUND })
                    end
                end

                if f == 22 then
                    local hasPylon = (character.CustomData["pylon_active"] or 0) == 1
                    if hasPylon then
                        character.CustomData["pylon_active"] = 0
                        character.CustomData["pylon_timer"]  = 0.0
                        PlaySkillSfx(player, SFX.orrery_focused)
                        TriggerScreenShake(14, 10, 14)
                        TriggerImpactFrame(5, 2)
                    else
                        PlaySkillSfx(player, SFX.orrery_fire)
                        TriggerScreenShake(10, 8, 10)
                    end

                    player:SetVelocityPct(-FacingDir(player) * 0.25, 0)

                    local beamDamage    = hasPylon and 46 or 24
                    local beamHitStun   = hasPylon and 1.05 or 0.80
                    local beamKnockback = hasPylon and 0.34 or 0.24
                    local beamHitstop   = hasPylon and 10 or 6
                    local beamScale     = hasPylon and 1.85 or 1.45
                    local beamColor     = hasPylon and CYBER_OVERWOUND or CYBER_BLUE

                    CreateProjectile(player, {
                        x_offset_pct   = 0.08,
                        y_offset_pct   = -0.02,
                        speed_x_pct    = 1.65,
                        width_pct      = 0.32,
                        height_pct     = hasPylon and 0.075 or 0.13,
                        damage         = beamDamage,
                        hitStun        = beamHitStun,
                        knockback_pct  = beamKnockback,
                        is_blockbreak  = hasPylon,
                        destroy_on_hit = false,
                        lifetime       = 0.65,
                        shader         = "vesper_orrery_beam",
                        scroll_speed   = hasPylon and 2.6 or 1.8,
                        color          = beamColor,
                        on_hit         = function(owner, hit_player, proj)
                            ApplyHitForce(owner, hit_player, beamDamage, beamHitStun, beamKnockback)
                            PlaySkillSfx(owner, hasPylon and SFX.orrery_hit_charged or SFX.orrery_hit, { pitch = hasPylon and 0.92 or 1.00 })
                            SetHitstop(beamHitstop)
                            SpawnVFX(owner, {
                                preset          = "Explosion",
                                spawn_at_target = true,
                                scale           = beamScale,
                                color           = beamColor
                            })
                        end
                    })
                end
            end
        }
    }
}

return Character
