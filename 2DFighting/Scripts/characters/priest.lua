local SFX = {
    -- Sanctified Ray (White / Pure)
    sanctified_cast    = { sound = "holy_bell",             pitch = 0.98, volume = 0.84, pitch_jitter = 0.02, volume_jitter = 0.04 },
    sanctified_hit     = { sound = "priest_sanctified_hit", pitch = 1.00, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Benediction Pulse (White HoT)
    benediction_cast   = { sound = "holy_bell",             pitch = 1.03, volume = 0.88, pitch_jitter = 0.02, volume_jitter = 0.04 },
    benediction_tick   = { sound = "combat_heal",           pitch = 1.04, volume = 0.44, pitch_jitter = 0.02, volume_jitter = 0.04 },

    -- Crimson Fireball (Red / Solar)
    fireball_cast      = { sound = "fire_whoosh",           pitch = 1.00, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    fireball_hit       = { sound = "priest_fire_hit",       pitch = 0.98, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.06 },
    sunburn_detonate   = { sound = "fire_explode",          pitch = 0.90, volume = 0.96, pitch_jitter = 0.06, volume_jitter = 0.06, duck_world = 0.10, duck_frames = 10, duck_recovery = 0.45 },

    -- Chromatic Uppercut
    uppercut_slash     = { sound = "priest_water_slash",    pitch = 1.00, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },
    uppercut_hit       = { sound = "priest_chromatic_hit",  pitch = 0.98, volume = 0.86, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Abyssal Heresy (Dark / Lifesteal Tentacles)
    abyssal_cast       = { sound = "void_rumble",           pitch = 0.88, volume = 0.88, pitch_jitter = 0.03, volume_jitter = 0.04 },
    abyssal_hit        = { sound = "priest_abyss_lash",     pitch = 0.96, volume = 0.78, pitch_jitter = 0.05, volume_jitter = 0.05 },

    -- Violet Warp (Purple / Arcane Blink)
    warp_depart        = { sound = "shadow_blink",          pitch = 1.04, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    warp_arrive        = { sound = "prism_chime",           pitch = 1.04, volume = 0.76, pitch_jitter = 0.02, volume_jitter = 0.04 },
    warp_hit           = { sound = "priest_chromatic_hit",  pitch = 1.02, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },

    -- Lux Aeterna (Full-Spectrum Ultimate Beam)
    ult_telegraph      = { sound = "priest_lux_telegraph",  pitch = 0.98, volume = 0.94, pitch_jitter = 0.02, volume_jitter = 0.04, duck_world = 0.35, duck_frames = 14, duck_recovery = 0.50 },
    ult_beam_fire      = { sound = "priest_lux_beam",       pitch = 0.96, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06 },
    ult_beam_tick      = { sound = "priest_lux_tick",       pitch = 1.00, volume = 0.60, pitch_jitter = 0.04, volume_jitter = 0.05 },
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

local VIOLET_WARP_VEL_X_PCT = 2.85
local ABYSSAL_SELF_COST_HP  = 6
local BENEDICTION_DURATION  = 2.15
local BENEDICTION_INTERVAL  = 0.35
local BENEDICTION_HEAL_TICK = 3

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

local function AnchorStaff(character)
    character:SetPartOffset("staff", -0.68, 0.02, 6.0)
end

local function ShiftWaterVector(character, tr, tg, tb, weight)
    local w = weight or 0.45
    local cr = character.CustomData["target_r"] or 70.0
    local cg = character.CustomData["target_g"] or 195.0
    local cb = character.CustomData["target_b"] or 255.0

    character.CustomData["target_r"] = Clamp(cr + (tr - cr) * w, 15.0, 255.0)
    character.CustomData["target_g"] = Clamp(cg + (tg - cg) * w, 15.0, 255.0)
    character.CustomData["target_b"] = Clamp(cb + (tb - cb) * w, 15.0, 255.0)
end

local function GetWaterState(character)
    local r = (character.CustomData["target_r"] or 70.0) / 255.0
    local g = (character.CustomData["target_g"] or 195.0) / 255.0
    local b = (character.CustomData["target_b"] or 255.0) / 255.0

    local luma   = (r + g + b) / 3.0
    local redDom = math.max(0.0, r - (g + b) * 0.5)              -- High when Red/Solar
    local arcDom = math.max(0.0, ((r + b) * 0.5) - g)            -- High when Purple/Arcane
    local pure   = (luma > 0.72) and (luma - 0.72) / 0.28 or 0.0 -- High when White/Pure
    local abyss  = (luma < 0.32) and (0.32 - luma) / 0.32 or 0.0 -- High when Dark/Abyss

    return r, g, b, redDom, arcDom, pure, abyss
end

local function DealChromaticHit(owner, target, baseDmg, hitStun, knockbackPct, extraFlatHeal)
    local ch   = owner.CurrentCharacter
    local mult = ch.CustomData["dmg_mult"] or 1.0
    local ls   = ch.CustomData["lifesteal"] or 0.0
    local dmg  = math.max(1, math.floor(baseDmg * mult))

    ApplyHitForce(owner, target, dmg, hitStun, knockbackPct)

    local heal = (extraFlatHeal or 0) + ((ls > 0.05) and math.floor(dmg * ls) or 0)
    if heal > 0 and owner.IsAlive then
        owner.Health = math.min(owner.MAX_HEALTH, owner.Health + heal)
    end
    return dmg
end

local function ApplyWaterBuffs(player, character, dt)
    local _, _, _, redDom, arcDom, pure, abyss = GetWaterState(character)

    -- Arcane (Purple/Blue) -> faster movement & lighter gravity
    character.WalkSpeedPct = 0.25 + (arcDom * 0.10)
    character.GravityPct   = 1.35 - (arcDom * 0.28)

    -- Pure (White) -> gentle passive HP regen (up to ~2 HP/sec)
    if pure > 0.15 and player.IsAlive and player.Health < player.MAX_HEALTH then
        local acc = (character.CustomData["regen_acc"] or 0.0) + (pure * 2.0 * dt)
        if acc >= 1.0 then
            local heal = math.floor(acc)
            player.Health = math.min(player.MAX_HEALTH, player.Health + heal)
            acc = acc - heal
        end
        character.CustomData["regen_acc"] = acc
    end

    -- Red -> up to +30% bonus damage | Abyss -> up to +25% lifesteal
    character.CustomData["dmg_mult"]  = 1.0 + (redDom * 0.30) + (abyss * 0.12)
    character.CustomData["lifesteal"] = abyss * 0.25
end

local Character = {
    name = "ChromaticPriest",
    description = [[
CHROMATIC WATER INQUISITOR
Channels a living Water Vector across his robes that dynamically shifts his stats and attacks.

PASSIVE (Water Vector Attunement):
- Pure (White): Passive HP regeneration.
- Solar (Red): Up to +30% bonus skill damage.
- Abyss (Dark): Up to +25% lifesteal on hit.
- Arcane (Purple): Faster walk speed and lighter gravity.

MOVE LIST:
- Sanctified Ray (Right): Attunes White; quick mid-range staff flash.
- Benediction Pulse (Bottom): Attunes White; grants Heal-Over-Time (18 HP total).
- Crimson Fireball (Top): Attunes Red; fires a fireball (3 hits detonate Sunburn to launch).
- Chromatic Uppercut (Top+Right): Rising staff slash colored by your current Water Vector.
- Abyssal Heresy (Left): Attunes Dark; sacrifices 6 HP to unleash 3 unblockable lifesteal tentacles.
- Violet Warp (Left+Bottom): Attunes Purple; blinks forward with departure and arrival shockwaves.
- Lux Aeterna (Top+Bottom+Right): Telegraphs and drops a sky-to-ground prismatic water beam.
]],

    physics = {
        width_pct      = 0.05,
        height_pct     = 0.20,
        walk_speed_pct = 0.25,
        jump_force_pct = -0.64,
        gravity_pct    = 1.35,
        friction       = 0.86
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 240, 240, 245 },
        shader       = "priest_water",

        parts = {
            left_leg = {
                sprite_sheet = "Assets/Characters/priest/Left_leg.png",
                shader       = "priest_water",
                z_order      = 1,
                x_offset_pct = -0.22,
                y_offset_pct = 0.35,
                width_pct    = 0.28,
                height_pct   = 0.28,
                rotation     = 8
            },
            right_leg = {
                sprite_sheet = "Assets/Characters/priest/Right_leg.png",
                shader       = "priest_water",
                z_order      = 1,
                x_offset_pct = 0.22,
                y_offset_pct = 0.35,
                width_pct    = 0.28,
                height_pct   = 0.28,
                rotation     = -8
            },
            body = {
                sprite_sheet = "Assets/Characters/priest/Body.png",
                shader       = "priest_water",
                z_order      = 2,
                x_offset_pct = 0.0,
                y_offset_pct = 0.04,
                width_pct    = 1.14,
                height_pct   = 0.46
            },
            head = {
                sprite_sheet = "Assets/Characters/priest/Head.png",
                shader       = "priest_water",
                z_order      = 3,
                x_offset_pct = 0.0,
                y_offset_pct = -0.27,
                width_pct    = 0.48,
                height_pct   = 0.21
            },
            hat = {
                sprite_sheet = "Assets/Characters/priest/Hat.png",
                shader       = "priest_water",
                z_order      = 4,
                x_offset_pct = 0.0,
                y_offset_pct = -0.43,
                width_pct    = 1.36,
                height_pct   = 0.29,
                rotation     = -3
            },
            staff = {
                sprite_sheet = "Assets/Characters/priest/Staff.png",
                shader       = "priest_water",
                z_order      = 5,
                is_socket    = true,
                x_offset_pct = -0.68,
                y_offset_pct = 0.02,
                width_pct    = 0.62,
                height_pct   = 1.05,
                rotation     = 6
            }
        }
    },

    animations = {
        idle = { start_frame = 0, frame_count = 1, speed = 6.0 },
        walk = { start_frame = 0, frame_count = 1, speed = 10.0 },

        -- Sanctified Ray (6 + 5 + 8 = 19)
        Staff_Backswing = {
            keyframes = {
                { frame = 0, duration = 6, afterimage = false, weapon_x = -0.20, weapon_y = -0.06, weapon_angle = -58 },
                { frame = 0, duration = 5, afterimage = true,  weapon_x = -0.15, weapon_y =  0.04, weapon_angle = -102 },
                { frame = 0, duration = 8, afterimage = false, weapon_x = -0.08, weapon_y =  0.02, weapon_angle = -25 }
            }
        },

        -- Benediction Pulse (10 + 4 + 8 = 22)
        Staff_Heal = {
            keyframes = {
                { frame = 0, duration = 10, afterimage = false, weapon_x = 0.0, weapon_y = -0.22, weapon_angle = 0 },
                { frame = 0, duration = 4,  afterimage = false, weapon_x = 0.0, weapon_y = -0.32, weapon_angle = 0 },
                { frame = 0, duration = 8,  afterimage = false, weapon_x = 0.0, weapon_y = -0.12, weapon_angle = 0 }
            }
        },

        -- Chromatic Uppercut (6 + 3 + 3 + 10 = 22)
        Staff_Uppercut = {
            keyframes = {
                { frame = 0, duration = 6,  afterimage = false, weapon_x = 0.10, weapon_y =  0.28, weapon_angle =  110 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x = 0.45, weapon_y = -0.22, weapon_angle =   15 },
                { frame = 0, duration = 3,  afterimage = true,  weapon_x = 0.25, weapon_y = -0.46, weapon_angle =  -45 },
                { frame = 0, duration = 10, afterimage = false, weapon_x = 0.12, weapon_y = -0.32, weapon_angle =  -20 }
            }
        },

        -- Crimson Fireball (7 + 4 + 9 = 20)
        Staff_Cast = {
            keyframes = {
                { frame = 0, duration = 7, afterimage = false, weapon_x = 0.05, weapon_y = -0.05, weapon_angle = -60 },
                { frame = 0, duration = 4, afterimage = true,  weapon_x = 0.25, weapon_y =  0.02, weapon_angle = -90 },
                { frame = 0, duration = 9, afterimage = false, weapon_x = 0.10, weapon_y =  0.02, weapon_angle = -40 }
            }
        },

        -- Abyssal Heresy (9 + 6 + 11 = 26)
        Staff_Abyssal = {
            keyframes = {
                { frame = 0, duration = 9,  afterimage = false, weapon_x = 0.00, weapon_y =  0.05, weapon_angle = -75  },
                { frame = 0, duration = 6,  afterimage = true,  weapon_x = 0.28, weapon_y = -0.04, weapon_angle = -115 },
                { frame = 0, duration = 11, afterimage = false, weapon_x = 0.10, weapon_y =  0.02, weapon_angle = -55  }
            }
        },

        -- Violet Warp (10 + 4 + 8 = 22)
        Staff_Warp = {
            keyframes = {
                { frame = 0, duration = 10, afterimage = false, weapon_x = -0.10, weapon_y = -0.25, weapon_angle = -15 },
                { frame = 0, duration = 4,  afterimage = true,  weapon_x =  0.40, weapon_y =  0.00, weapon_angle =  60 },
                { frame = 0, duration = 8,  afterimage = false, weapon_x =  0.15, weapon_y =  0.02, weapon_angle =  20 }
            }
        },

        -- Lux Aeterna (14 + 40 + 12 = 66)
        Staff_Ultimate = {
            keyframes = {
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.0,  weapon_y = -0.36, weapon_angle =  0 },
                { frame = 0, duration = 40, afterimage = true,  weapon_x = 0.45, weapon_y = -0.10, weapon_angle = 78 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.15, weapon_y =  0.00, weapon_angle = 25 }
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["init"] == nil then
            character.CustomData["init"]     = 1.0
            character.CustomData["water_r"]  = 70.0
            character.CustomData["water_g"]  = 195.0
            character.CustomData["water_b"]  = 255.0
            character.CustomData["target_r"] = 70.0
            character.CustomData["target_g"] = 195.0
            character.CustomData["target_b"] = 255.0

            character:SetPartShaderFloat("left_leg",  "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg", "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",      "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",      "u_PartMode", 2.0)
            character:SetPartShaderFloat("hat",       "u_PartMode", 3.0)
            character:SetPartShaderFloat("staff",     "u_PartMode", 4.0)

            character:SetShaderColor("u_ClothColor1", 40, 44, 66)
            character:SetShaderColor("u_ClothColor2", 222, 226, 236)
            character:SetShaderColor("u_MetalColor",  130, 142, 165)

            character:SetPartShaderFloat("body", "u_HasPotion", 1.0)
            character:SetPartShaderVec2("body",  "u_PotionUV",   0.23, 0.76)
            character:SetPartShaderVec2("body",  "u_PotionSize", 0.14, 0.16)
            character:SetPartShaderColor("body", "u_PotionColor", 45, 235, 125)
        end

        local lerpT = math.min(1.0, dt * 6.5)
        local wr = (character.CustomData["water_r"] or 70.0)
        local wg = (character.CustomData["water_g"] or 195.0)
        local wb = (character.CustomData["water_b"] or 255.0)

        wr = wr + ((character.CustomData["target_r"] or 70.0)  - wr) * lerpT
        wg = wg + ((character.CustomData["target_g"] or 195.0) - wg) * lerpT
        wb = wb + ((character.CustomData["target_b"] or 255.0) - wb) * lerpT

        character.CustomData["water_r"] = wr
        character.CustomData["water_g"] = wg
        character.CustomData["water_b"] = wb
        character:SetShaderColor("u_WaterColor", wr, wg, wb)

        local targetFlare = (character.ActiveSkill ~= nil) and 1.35 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 12.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        local hotTimer = character.CustomData["hot_timer"] or 0.0
        local targetBen = (hotTimer > 0.0) and 1.0 or 0.0
        local curBen = character.CustomData["benediction_glow"] or 0.0
        curBen = curBen + (targetBen - curBen) * math.min(1.0, dt * 8.0)
        character.CustomData["benediction_glow"] = curBen
        character:SetShaderFloat("u_BenedictionGlow", curBen)

        ApplyWaterBuffs(player, character, dt)

        local t = (character.CustomData["t"] or 0.0) + dt
        character.CustomData["t"] = t

        if character.ActiveSkill == nil then
            local breathe = math.sin(t * 3.2) * 0.012
            local isWalking = player.IsGrounded and math.abs(player.Velocity.X) > 15.0

            if not player.IsGrounded then
                local airBlend = Clamp((player.Velocity.Y + 320.0) / 640.0, 0.0, 1.0)
                local headY = Lerp(-0.29, -0.26, SmoothStep(airBlend))
                LerpPart(character, "body",       0.00,  0.02,  -4.0,  0.02,  0.05,   8.0, airBlend)
                LerpPart(character, "head",       0.00, -0.29,  -3.0,  0.03, -0.26,   4.0, airBlend)
                LerpPart(character, "hat",       -0.01, -0.45,  -8.0,  0.02, -0.42,  -1.0, airBlend)
                LerpPart(character, "left_leg",  -0.18,  0.31,  18.0, -0.24,  0.34,  22.0, airBlend)
                LerpPart(character, "right_leg",  0.20,  0.28, -20.0,  0.22,  0.33, -14.0, airBlend)
                LerpPart(character, "staff",     -0.66, -0.02,  12.0, -0.68,  0.04,   2.0, airBlend)
            elseif player.IsCrouching then
                local headY = -0.25
                character:SetPartOffset("body",       0.00,  0.06,  8.0)
                character:SetPartOffset("head",       0.02,  headY,  0.0)
                character:SetPartOffset("hat",        0.02,  headY - 0.16, -8.0)
                character:SetPartOffset("left_leg",  -0.28,  0.35,  18.0)
                character:SetPartOffset("right_leg",  0.28,  0.35, -18.0)
                character:SetPartOffset("staff",     -0.64,  0.06,  12.0)
            elseif isWalking then
                local stride = math.sin(t * 13.0)
                local bob = math.abs(stride) * 0.010
                local headY = -0.27 - bob * 0.5
                character:SetPartOffset("body",       0.00,  0.04 - bob, 5.0)
                character:SetPartOffset("head",       0.01,  headY,      0.0)
                character:SetPartOffset("hat",        0.01,  headY - 0.16, -6.0)
                character:SetPartOffset("left_leg",  -0.18 - stride * 0.15, 0.35,  stride * 20.0)
                character:SetPartOffset("right_leg",  0.18 + stride * 0.15, 0.35, -stride * 20.0)
                character:SetPartOffset("staff",     -0.68 + stride * 0.04, 0.02 - bob * 0.5, 6.0 - stride * 6.0)
            else
                local headY = -0.27 + breathe
                character:SetPartOffset("body",       0.00,  0.04 + breathe,  0.0)
                character:SetPartOffset("head",       0.00,  headY,  0.0)
                character:SetPartOffset("hat",        0.00,  headY - 0.16, -3.0)
                character:SetPartOffset("left_leg",  -0.22,  0.35,  8.0)
                character:SetPartOffset("right_leg",  0.22,  0.35, -8.0)
                local staffBob = math.sin(t * 2.6 + 0.8) * 0.02
                character:SetPartOffset("staff",     -0.68,  0.02 + staffBob, 6.0 + math.sin(t * 2.0) * 2.5)
            end
        end

        if hotTimer > 0.0 then
            hotTimer = hotTimer - dt
            character.CustomData["hot_timer"] = hotTimer
            local hotTick = (character.CustomData["hot_tick"] or 0.0) + dt
            if hotTick >= BENEDICTION_INTERVAL then
                hotTick = hotTick - BENEDICTION_INTERVAL
                if player.IsAlive and player.Health < player.MAX_HEALTH then
                    player.Health = math.min(player.MAX_HEALTH, player.Health + BENEDICTION_HEAL_TICK)
                    PlaySkillSfx(player, SFX.benediction_tick)
                    SpawnVFX(player, {
                        preset   = "HealGlow",
                        scale    = 1.05,
                        lifetime = 0.32,
                        color    = { 245, 250, 255 }
                    })
                end
            end
            character.CustomData["hot_tick"] = hotTick
        end
    end,

    skills = {
        Sanctified_Ray = {
            input_trigger   = Keys.KeyRight,
            animation       = "Staff_Backswing",
            damage          = 12,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 5,
            recovery_frames = 8,
            hitStun         = 0.30,
            cooldown_time   = 0.52,
            hitbox          = { x_offset_pct = 0.55, y_offset_pct = 0.16, width_pct = 1.45, height_pct = 0.64 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0, -0.04,  0.04,  -9.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0, -0.02, -0.27,  -4.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0, -0.03, -0.43,  -8.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.26,  0.35,  14.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.22,  0.35, -10.0, t)
                elseif f <= 11 then
                    local t = (f - 6) / 5.0
                    LerpPart(character, "body",      -0.04,  0.04,  -9.0,  0.06,  0.05,  14.0, t)
                    LerpPart(character, "head",      -0.02, -0.27,  -4.0,  0.08, -0.26,   5.0, t)
                    LerpPart(character, "hat",       -0.03, -0.43,  -8.0,  0.07, -0.42,   0.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.35,  14.0, -0.30,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35, -10.0,  0.28,  0.35, -20.0, t)
                else
                    local t = (f - 11) / 8.0
                    LerpPart(character, "body",       0.06,  0.05,  14.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.08, -0.26,   5.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.07, -0.42,   0.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.35,  22.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.35, -20.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 1 then
                    ShiftWaterVector(character, 245, 248, 255, 0.45)
                    PlaySkillSfx(player, SFX.sanctified_cast)
                elseif f == 6 then
                    SpawnVFX(player, {
                        preset       = "CounterFlash",
                        shader       = "priest_sanctified_ray",
                        x_offset_pct = 0.06,
                        y_offset_pct = -0.01,
                        scale        = 1.00,
                        lifetime     = 0.24,
                        color        = { 255, 252, 240 }
                    })
                end
            end,
            on_hit = function(owner, hit_player, skill)
                DealChromaticHit(owner, hit_player, skill.Damage, skill.HitStun, 0.16, 0)
                PlaySkillSfx(owner, SFX.sanctified_hit)
                SetHitstop(3)
                TriggerScreenShake(4, 2, 5)
            end
        },

        Benediction_Pulse = {
            input_trigger   = Keys.KeyBottom,
            animation       = "Staff_Heal",
            damage          = 0,
            startup_frames  = 10,
            active_frames   = 4,
            recovery_frames = 8,
            cooldown_time   = 6.5,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 10 then
                    local t = f / 10.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0,  0.00,  0.01,  -4.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0,  0.00, -0.30,  -4.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0,  0.00, -0.46,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.20,  0.34,   6.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.20,  0.34,  -6.0, t)
                elseif f <= 14 then
                    local t = (f - 10) / 4.0
                    LerpPart(character, "body",       0.00,  0.01,  -4.0,  0.00, -0.02,  -6.0, t)
                    LerpPart(character, "head",       0.00, -0.30,  -4.0,  0.00, -0.32,  -6.0, t)
                    LerpPart(character, "hat",        0.00, -0.46,  -6.0, -0.01, -0.48,  -8.0, t)
                    LerpPart(character, "left_leg",  -0.20,  0.34,   6.0, -0.22,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.20,  0.34,  -6.0,  0.22,  0.34,  -8.0, t)
                else
                    local t = (f - 14) / 8.0
                    LerpPart(character, "body",       0.00, -0.02,  -6.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.00, -0.32,  -6.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",       -0.01, -0.48,  -8.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.34,   8.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.34,  -8.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 1 then
                    ShiftWaterVector(character, 245, 248, 255, 0.55)
                elseif f == 10 then
                    character.CustomData["hot_timer"] = BENEDICTION_DURATION
                    character.CustomData["hot_tick"]  = BENEDICTION_INTERVAL
                    SpawnVFX(player, {
                        preset   = "Shockwave",
                        shader   = "priest_benediction_halo",
                        scale    = 1.55,
                        lifetime = 0.40,
                        color    = { 245, 250, 255 }
                    })
                    PlaySkillSfx(player, SFX.benediction_cast)
                    TriggerPaletteShift(245, 250, 255, 0.25, 5, 0.25)
                end
            end
        },

        Crimson_Fireball = {
            input_trigger   = Keys.KeyTop,
            animation       = "Staff_Cast",
            damage          = 0,
            attack_height   = "mid",
            startup_frames  = 7,
            active_frames   = 4,
            recovery_frames = 9,
            cooldown_time   = 1.10,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 7 then
                    local t = f / 7.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0, -0.05,  0.05, -10.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0, -0.03, -0.26,  -5.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0, -0.04, -0.42,  -9.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.26,  0.35,  16.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.22,  0.35, -10.0, t)
                elseif f <= 11 then
                    local t = (f - 7) / 4.0
                    LerpPart(character, "body",      -0.05,  0.05, -10.0,  0.08,  0.05,  15.0, t)
                    LerpPart(character, "head",      -0.03, -0.26,  -5.0,  0.10, -0.25,   5.0, t)
                    LerpPart(character, "hat",       -0.04, -0.42,  -9.0,  0.09, -0.41,   0.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.35,  16.0, -0.30,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35, -10.0,  0.28,  0.35, -20.0, t)
                else
                    local t = (f - 11) / 9.0
                    LerpPart(character, "body",       0.08,  0.05,  15.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.10, -0.25,   5.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.09, -0.41,   0.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.35,  22.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.35, -20.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 1 then
                    ShiftWaterVector(character, 255, 55, 35, 0.50)
                elseif f == 7 then
                    PlaySkillSfx(player, SFX.fireball_cast)
                    SpawnVFX(player, { preset = "HitSpark", x_offset_pct = 0.06, scale = 0.75, color = { 255, 90, 35 } })

                    CreateProjectile(player, {
                        shader       = "fireball",
                        x_offset_pct = 0.06,
                        y_offset_pct = -0.02,
                        speed_x_pct  = 0.46,
                        width_pct    = 0.055,
                        height_pct   = 0.072,
                        damage       = 12,
                        hitStun      = 0.32,
                        lifetime     = 2.2,
                        color        = { 255, 70, 30 },
                        on_hit       = function(owner, hit_player, proj)
                            local ch   = owner.CurrentCharacter
                            local mult = ch.CustomData["dmg_mult"] or 1.0
                            local ls   = ch.CustomData["lifesteal"] or 0.0
                            local dmg  = math.max(1, math.floor(12 * mult))

                            local stacks = (ch.CustomData["sunburn"] or 0) + 1
                            if stacks >= 3 then
                                ch.CustomData["sunburn"] = 0
                                local burstDmg = dmg + 12
                                ApplyLaunchForce(owner, hit_player, burstDmg, 0.50, 0.10, -0.78)
                                PlaySkillSfx(owner, SFX.sunburn_detonate)
                                SetHitstop(6)
                                TriggerScreenShake(12, 12, 10)
                                TriggerPaletteShift(255, 80, 30, 0.55, 8, 0.35)
                                SpawnVFX(owner, {
                                    preset          = "Explosion",
                                    shader          = "priest_sunburn_nova",
                                    spawn_at_target = true,
                                    scale           = 1.50,
                                    lifetime        = 0.36,
                                    color           = { 255, 90, 25 }
                                })
                                if ls > 0.05 then
                                    owner.Health = math.min(owner.MAX_HEALTH, owner.Health + math.floor(burstDmg * ls))
                                end
                            else
                                ch.CustomData["sunburn"] = stacks
                                ApplyHitForce(owner, hit_player, dmg, 0.32, 0.14)
                                PlaySkillSfx(owner, SFX.fireball_hit, { pitch = 0.96 + (stacks * 0.03) })
                                SetHitstop(2)
                                SpawnVFX(owner, {
                                    preset          = "HitSpark",
                                    spawn_at_target = true,
                                    scale           = 0.70 + (stacks * 0.25),
                                    color           = { 255, 130, 35 }
                                })
                                if ls > 0.05 then
                                    owner.Health = math.min(owner.MAX_HEALTH, owner.Health + math.floor(dmg * ls))
                                end
                            end
                        end
                    })
                end
            end
        },

        Chromatic_Uppercut = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            animation       = "Staff_Uppercut",
            damage          = 18,
            attack_height   = "mid",
            startup_frames  = 6,
            active_frames   = 6,
            recovery_frames = 10,
            hitStun         = 0.45,
            cooldown_time   = 1.4,
            hitbox          = { x_offset_pct = 0.40, y_offset_pct = -0.35, width_pct = 1.55, height_pct = 1.15 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0,  0.02,  0.07,  12.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0,  0.03, -0.23,   3.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0,  0.03, -0.39,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.28,  0.35,  20.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.28,  0.35, -20.0, t)
                elseif f <= 12 then
                    local t = (f - 6) / 6.0
                    LerpPart(character, "body",       0.02,  0.07,  12.0, -0.02, -0.02, -10.0, t)
                    LerpPart(character, "head",       0.03, -0.23,   3.0,  0.00, -0.32,  -6.0, t)
                    LerpPart(character, "hat",        0.03, -0.39,  -6.0, -0.02, -0.48, -10.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.35,  20.0, -0.20,  0.33,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.35, -20.0,  0.22,  0.33, -10.0, t)
                else
                    local t = (f - 12) / 10.0
                    LerpPart(character, "body",      -0.02, -0.02, -10.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.00, -0.32,  -6.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",       -0.02, -0.48, -10.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.20,  0.33,   8.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.33, -10.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 6 then
                    local wr = math.floor(character.CustomData["water_r"] or 70)
                    local wg = math.floor(character.CustomData["water_g"] or 195)
                    local wb = math.floor(character.CustomData["water_b"] or 255)

                    SpawnVFX(player, {
                        preset       = "SlashArc",
                        x_offset_pct = 0.045,
                        y_offset_pct = -0.055,
                        scale        = 0.95,
                        lifetime     = 0.22,
                        flip_y       = true,
                        rotation     = -10,
                        color        = { wr, wg, wb }
                    })
                    PlaySkillSfx(player, SFX.uppercut_slash)
                end
            end,
            on_hit = function(owner, hit_player, skill)
                local ch   = owner.CurrentCharacter
                local mult = ch.CustomData["dmg_mult"] or 1.0
                local ls   = ch.CustomData["lifesteal"] or 0.0
                local dmg  = math.max(1, math.floor(skill.Damage * mult))

                ApplyLaunchForce(owner, hit_player, dmg, skill.HitStun, 0.08, -0.70)
                if ls > 0.05 then
                    owner.Health = math.min(owner.MAX_HEALTH, owner.Health + math.floor(dmg * ls))
                end
                PlaySkillSfx(owner, SFX.uppercut_hit)
                SetHitstop(4)
                TriggerScreenShake(6, 10, 8)
            end
        },

        Abyssal_Heresy = {
            input_trigger   = Keys.KeyLeft,
            animation       = "Staff_Abyssal",
            damage          = 0,
            attack_height   = "overhead",
            startup_frames  = 9,
            active_frames   = 6,
            recovery_frames = 11,
            is_blockbreak   = true,
            cooldown_time   = 3.2,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 8 then
                    local t = f / 8.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0, -0.04,  0.07, -10.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0, -0.01, -0.23,  -5.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0, -0.02, -0.39, -10.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.26,  0.35,  16.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.24,  0.35, -14.0, t)
                elseif f <= 15 then
                    local t = (f - 8) / 7.0
                    LerpPart(character, "body",      -0.04,  0.07, -10.0,  0.06,  0.06,  14.0, t)
                    LerpPart(character, "head",      -0.01, -0.23,  -5.0,  0.08, -0.24,   6.0, t)
                    LerpPart(character, "hat",       -0.02, -0.39, -10.0,  0.07, -0.40,   0.0, t)
                    LerpPart(character, "left_leg",  -0.26,  0.35,  16.0, -0.28,  0.35,  20.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -14.0,  0.26,  0.35, -18.0, t)
                else
                    local t = (f - 15) / 11.0
                    LerpPart(character, "body",       0.06,  0.06,  14.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.08, -0.24,   6.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.07, -0.40,   0.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.35,  20.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.35, -18.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 1 then
                    ShiftWaterVector(character, 38, 12, 32, 0.55)
                    if player.Health > 1 then
                        player.Health = math.max(1, player.Health - ABYSSAL_SELF_COST_HP)
                    end
                    PlaySkillSfx(player, SFX.abyssal_cast)
                elseif f == 9 then
                    local baseOffsetsY = { -0.09, 0.0, 0.09 }
                    local dir = player.FacingRight and 1.0 or -1.0

                    for idx = 1, 3 do
                        local randY  = baseOffsetsY[idx] + (math.random() - 0.5) * 0.05
                        local maxLen = 0.32 + math.random() * 0.14
                        local speed  = 6.5 + math.random() * 3.0
                        local seed   = math.random() * 100.0
                        local driftY = (math.random() - 0.5) * 24.0

                        local baseX = nil
                        local baseY = nil

                        local proj = CreateProjectile(player, {
                            shader             = "abyss_tentacle",
                            rotate_to_velocity = false,
                            x_offset_pct       = 0.08,
                            y_offset_pct       = randY,
                            speed_x_pct        = 0.0,
                            speed_y_pct        = 0.0,
                            width_pct          = 0.02,
                            height_pct         = 0.045,
                            damage             = 6,
                            hitStun            = 0.40,
                            is_blockbreak      = true,
                            attack_height      = "overhead",
                            destroy_on_hit     = false,
                            lifetime           = 0.58,
                            scroll_speed       = speed,
                            color              = { 215, 25, 85 },
                            trajectory         = function(p, pDt)
                                if baseX == nil then
                                    baseX = p.PosX
                                    baseY = p.PosY
                                end

                                baseY = baseY + (driftY * pDt)

                                local progress = p.ElapsedTime / p.Lifetime
                                local growT
                                if progress < 0.30 then
                                    local t = progress / 0.30
                                    growT = 1.0 - (1.0 - t) * (1.0 - t)
                                elseif progress < 0.78 then
                                    growT = 1.0
                                else
                                    growT = 1.0 - ((progress - 0.78) / 0.22) * 0.50
                                end

                                p.WidthPct = math.max(0.02, maxLen * growT)
                                p.Position = NewVec2(baseX + dir * (p.Width * 0.5), baseY)
                                p.Material:SetFloat("u_Progress", progress)
                            end,
                            on_hit             = function(owner, hit_player, p)
                                DealChromaticHit(owner, hit_player, 6, 0.40, 0.12, 2)
                                PlaySkillSfx(owner, SFX.abyssal_hit, { pitch = 0.92 + idx * 0.03 })
                                SpawnVFX(owner, {
                                    preset          = "BlockBreak",
                                    spawn_at_target = true,
                                    scale           = 0.75,
                                    color           = { 215, 30, 95 }
                                })
                                SetHitstop(3)
                                TriggerScreenShake(6, 6, 6)
                            end
                        })

                        if proj ~= nil then
                            proj.Material:SetFloat("u_Seed", seed)
                        end
                    end
                end
            end
        },

        Violet_Warp = {
            input_trigger   = Keys.KeyLeft + Keys.KeyBottom,
            animation       = "Staff_Warp",
            damage          = 12,
            startup_frames  = 10,
            active_frames   = 4,
            recovery_frames = 8,
            hitStun         = 0.28,
            cooldown_time   = 1.8,
            hitbox          = { x_offset_pct = 0.25, y_offset_pct = 0.05, width_pct = 1.05, height_pct = 0.80 },
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                if f <= 9 then
                    local t = f / 9.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0,  0.02,  0.08,  16.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0,  0.05, -0.22,   6.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0,  0.05, -0.38,  -4.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.28,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.26,  0.35, -20.0, t)
                elseif f <= 13 then
                    local t = (f - 9) / 4.0
                    LerpPart(character, "body",       0.02,  0.08,  16.0,  0.10,  0.04,  24.0, t)
                    LerpPart(character, "head",       0.05, -0.22,   6.0,  0.14, -0.24,  10.0, t)
                    LerpPart(character, "hat",        0.05, -0.38,  -4.0,  0.12, -0.40,   2.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.35,  22.0, -0.32,  0.34,  30.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.35, -20.0,  0.30,  0.34, -26.0, t)
                else
                    local t = (f - 13) / 9.0
                    LerpPart(character, "body",       0.10,  0.04,  24.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.14, -0.24,  10.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.12, -0.40,   2.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.32,  0.34,  30.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.30,  0.34, -26.0,  0.22,  0.35,  -8.0, t)
                end

                if f == 1 then
                    ShiftWaterVector(character, 155, 55, 255, 0.55)
                    SpawnVFX(player, {
                        preset   = "Shockwave",
                        shader   = "priest_violet_warp",
                        scale    = 1.05,
                        lifetime = 0.30,
                        color    = { 175, 70, 255 }
                    })
                    character:SpawnAfterimage(160, 70, 255)
                    PlaySkillSfx(player, SFX.warp_depart)
                elseif f == 10 then
                    local dir = player.FacingRight and 1 or -1
                    player:SetVelocityPct(dir * VIOLET_WARP_VEL_X_PCT, 0)
                    character:SpawnAfterimage(210, 110, 255)
                elseif f == 13 then
                    player:SetVelocityPct(0, 0)
                    SpawnVFX(player, {
                        preset   = "Shockwave",
                        shader   = "priest_violet_warp",
                        scale    = 1.05,
                        lifetime = 0.30,
                        color    = { 210, 120, 255 }
                    })
                    SpawnVFX(player, { preset = "CounterFlash", scale = 0.85, lifetime = 0.20, color = { 210, 140, 255 } })
                    PlaySkillSfx(player, SFX.warp_arrive)
                end
            end,
            on_hit = function(owner, hit_player, skill)
                DealChromaticHit(owner, hit_player, skill.Damage, skill.HitStun, 0.14, 0)
                PlaySkillSfx(owner, SFX.warp_hit)
            end
        },

        Lux_Aeterna = {
            input_trigger     = Keys.KeyBottom + Keys.KeyTop + Keys.KeyRight,
            animation         = "Staff_Ultimate",
            damage            = 0,
            attack_height     = "mid",
            startup_frames    = 14,
            active_frames     = 40,
            recovery_frames   = 12,
            is_hyperframes    = false,
            is_blockbreak     = true,
            hitStun           = 0.0,
            cooldown_time     = 9.0,
            is_customlogic    = true,
            on_customlogic    = function(player, character, dt)
                local f = character.CurrentActionFrame
                AnchorStaff(character)

                local r = 128 + math.floor(127 * math.sin(f * 0.45))
                local g = 128 + math.floor(127 * math.sin(f * 0.45 + 2.09))
                local b = 128 + math.floor(127 * math.sin(f * 0.45 + 4.18))
                ShiftWaterVector(character, r, g, b, 0.65)

                if f <= 14 then
                    local t = f / 14.0
                    LerpPart(character, "body",       0.00,  0.04,   0.0, -0.02, -0.02, -8.0, t)
                    LerpPart(character, "head",       0.00, -0.27,   0.0, -0.01, -0.32, -6.0, t)
                    LerpPart(character, "hat",        0.00, -0.43,  -3.0, -0.02, -0.48, -10.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.35,   8.0, -0.20,  0.34,  6.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.35,  -8.0,  0.20,  0.34, -6.0, t)
                elseif f <= 54 then
                    local bob = math.sin(f * 0.25) * 0.008
                    character:SetPartOffset("body",       0.03,  0.01 + bob,   8.0)
                    character:SetPartOffset("head",       0.04, -0.29 + bob,   2.0)
                    character:SetPartOffset("hat",        0.03, -0.45 + bob,  -4.0)
                    character:SetPartOffset("left_leg",  -0.24,  0.35,  14.0)
                    character:SetPartOffset("right_leg",  0.24,  0.35, -14.0)
                else
                    local t = (f - 54) / 12.0
                    LerpPart(character, "body",       0.03,  0.01,   8.0,  0.00,  0.04,   0.0, t)
                    LerpPart(character, "head",       0.04, -0.29,   2.0,  0.00, -0.27,   0.0, t)
                    LerpPart(character, "hat",        0.03, -0.45,  -4.0,  0.00, -0.43,  -3.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.35,  14.0, -0.22,  0.35,   8.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -14.0,  0.22,  0.35,  -8.0, t)
                end

                local opp = player.TargetOpponent

                if f == 1 then
                    character.CustomData["ult_x"] = (opp ~= nil) and opp.PosX or (player.PosX + (player.FacingRight and 260 or -260))
                    PlaySkillSfx(player, SFX.ult_telegraph)
                    SpawnVFX(player, {
                        preset          = "Shockwave",
                        shader          = "priest_lux_telegraph",
                        spawn_at_target = true,
                        y_offset_pct    = -0.28,
                        scale           = 1.15,
                        lifetime        = 0.42,
                        color           = { 255, 255, 255 }
                    })
                end

                if f == 14 then
                    PlaySkillSfx(player, SFX.ult_beam_fire, {
                        duck_world    = 0.04,
                        duck_frames   = 24,
                        duck_recovery = 0.85
                    })
                    TriggerScreenShake(8, 12, 16)

                    local targetX = character.CustomData["ult_x"] or player.PosX
                    local tickAcc = 0.0

                    local beam = CreateProjectile(player, {
                        shader             = "rainbow_water",
                        rotate_to_velocity = false,
                        x_offset_pct       = 0.25,
                        y_offset_pct       = 0.0,
                        speed_x_pct        = 0.0,
                        speed_y_pct        = 0.0,
                        width_pct          = 0.135,
                        height_pct         = 0.95,
                        damage             = 8,
                        hitStun            = 0.0,
                        is_blockbreak      = true,
                        destroy_on_hit     = false,
                        lifetime           = 0.65,
                        scroll_speed       = 3.4,
                        color              = { 255, 255, 255 },
                        trajectory         = function(proj, pDt)
                            if player.IsInHitstun or character.ActiveSkill == nil then
                                proj:Destroy()
                                return
                            end
                            tickAcc = tickAcc + pDt
                            if tickAcc >= 0.13 then
                                tickAcc = 0.0
                                proj:ResetHit()
                            end
                        end,
                        on_hit             = function(owner, hit_player, proj)
                            DealChromaticHit(owner, hit_player, 8, 0.0, 0.0, 0)
                            PlaySkillSfx(owner, SFX.ult_beam_tick)
                            SpawnVFX(owner, {
                                preset          = "BlockBreak",
                                spawn_at_target = true,
                                scale           = 0.85,
                                color           = { 180, 240, 255 }
                            })
                        end
                    })

                    if beam ~= nil then
                        pcall(function()
                            beam.Position = NewVec2(targetX, beam.GroundY * 0.5)
                        end)
                    end
                end
            end
        }
    }
}

return Character
