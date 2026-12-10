local CHAKRAM_TURN_TIME       = 0.62
local CHAKRAM_RETURN_ACCEL    = 1850
local CHAKRAM_LIFETIME        = 1.65
local CHAKRAM_HIT_DAMAGE      = 11
local CHAKRAM_HIT_STUN        = 0.34

local TELEPORT_BEHIND_PCT     = 0.09
local TELEPORT_FORWARD_PCT    = 0.24
local HIGH_JUMP_VEL_PCT       = -0.92
local ORB_CHARGE_FRAMES       = 14

local BLOOD_PRIMARY           = { 175, 18, 42 }
local BLOOD_DEEP              = { 55, 6, 18 }
local BLOOD_CREST             = { 255, 195, 205 }
local SHADOW_VIOLET           = { 115, 35, 185 }

local SFX = {
    chakram_throw     = { sound = "chakram_spin",            pitch = 1.00, volume = 0.86, pitch_jitter = 0.05, volume_jitter = 0.05 },
    chakram_hit       = { sound = "phantom_blade_hit",       pitch = 1.00, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    chakram_recall    = { sound = "phantom_chakram_catch",   pitch = 1.00, volume = 0.82, pitch_jitter = 0.04, volume_jitter = 0.05 },

    rupture_slam      = { sound = "phantom_blood_slam",      pitch = 0.94, volume = 0.90, pitch_jitter = 0.06, volume_jitter = 0.06 },
    rupture_hit       = { sound = "phantom_heavy_hit",       pitch = 0.96, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    slide_whoosh      = { sound = "phantom_shadow_slide",    pitch = 1.02, volume = 0.78, pitch_jitter = 0.06, volume_jitter = 0.05 },
    slide_hit         = { sound = "phantom_shadow_hit",      pitch = 1.02, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },

    cleave_slash      = { sound = "blade_cleave",            pitch = 1.00, volume = 0.84, pitch_jitter = 0.04, volume_jitter = 0.05 },
    cleave_hit        = { sound = "phantom_blade_hit",       pitch = 0.96, volume = 0.86, pitch_jitter = 0.04, volume_jitter = 0.05 },
    jab_slash         = { sound = "phantom_shadow_whoosh",   pitch = 1.02, volume = 0.76, pitch_jitter = 0.06, volume_jitter = 0.05 },
    jab_hit           = { sound = "phantom_shadow_hit",      pitch = 1.04, volume = 0.80, pitch_jitter = 0.06, volume_jitter = 0.05 },

    blink_cast        = { sound = "shadow_blink",            pitch = 1.00, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    kunai_throw       = { sound = "phantom_kunai_fan",       pitch = 1.02, volume = 0.82, pitch_jitter = 0.05, volume_jitter = 0.05 },
    ascent_slash      = { sound = "blade_cleave",            pitch = 1.04, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    ascent_hit        = { sound = "phantom_heavy_hit",       pitch = 0.98, volume = 0.90, pitch_jitter = 0.04, volume_jitter = 0.05 },

    orb_charge        = { sound = "phantom_eclipse_charge",  pitch = 0.94, volume = 0.86, pitch_jitter = 0.03, volume_jitter = 0.04 },
    orb_fire          = { sound = "void_rumble",             pitch = 0.88, volume = 0.92, pitch_jitter = 0.03, volume_jitter = 0.04 },
    orb_explode       = { sound = "phantom_eclipse_explode", pitch = 0.90, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06, duck_world = 0.06, duck_frames = 14, duck_recovery = 0.60 },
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

-- Helpers
local function Clamp(val, lo, hi)
    if val < lo then return lo end
    if val > hi then return hi end
    return val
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

local function SetChakramPose(character, x, y, rot)
    character:SetPartOffset("chakram_back",  x, y, rot)
    character:SetPartOffset("chakram_front", x, y, rot)
end

local function FacingDir(player)
    return player.FacingRight and 1 or -1
end

local function ApplyCleanTeleport(player, character, targetX, targetY)
    local minX = PhysicsEngine.LeftBoundary
    local maxX = PhysicsEngine.RightBoundary - character.Width
    local clampedX = Clamp(targetX, minX, maxX)
    local clampedY = math.min(targetY, PhysicsEngine.GroundY)

    player.Position = NewVec2(clampedX, clampedY)
    player:SavePreviousState()
end

local function SetChakramEquipped(character, equipped)
    character.CustomData["has_chakram"] = equipped and 1 or 0
    character:SetPartVisible("chakram_back", equipped)
    character:SetPartVisible("chakram_front", equipped)
end

local function HasChakram(character)
    return (character.CustomData["has_chakram"] or 1) > 0.5
end

local function SpawnBloodSlash(player, offsetX, offsetY, scale, rotationDeg, flipY)
    SpawnVFX(player, {
        preset       = "SlashArc",
        x_offset_pct = offsetX,
        y_offset_pct = offsetY,
        scale        = scale,
        rotation     = rotationDeg,
        flip_y       = flipY or false,
        color        = BLOOD_PRIMARY,
        shader       = "cosmic_slash"
    })
    if player.CurrentCharacter ~= nil then
        player.CurrentCharacter:SpawnAfterimage(185, 24, 52)
    end
end

local Character = {
    name = "Phantom",
    description = [[
BLOOD-CHAKRAM TRICKSTER
Wields a massive body-encircling blood chakram. Switches between Armed Ring Control and Unarmed Shadow Mobility while the chakram is airborne.

PASSIVE (Two Modes):
- Armed Mode: Wide full-body chakram slashes, ground blood-waves, and charged blood-moon orbs.
- Disarmed Mode (Chakram in Air): Faster low slides and quick shadow strikes while the giant chakram zones the arena.

MOVE LIST:
- Blood Chakram (Top): Hurls the giant full-body chakram; hits outward and pulls enemies inward on return.
- Crimson Rupture (Bottom): Slams the chakram into the ground for a dark blood wave (Shadow Slide when disarmed).
- Ring Cleave / Shadow Jab (Right): Sweeping chakram slash (quick shadow palm when disarmed).
- Phantom Blink (Left): Instant mobility teleport behind or past the opponent.
- Kunai Fan (Top+Bottom): Backflip throwing 3 downward-angled kunai.
- Crescent Ascent (Top+Right): Rising chakram uppercut slash launching foes skyward.
- Blood Eclipse Orb (Top+Bottom+Right): Leaps high, charges the giant chakram, and fires an exploding dark orb.
]],

    physics = {
        width_pct      = 0.043,
        height_pct     = 0.185,
        walk_speed_pct = 0.34,
        jump_force_pct = -0.74,
        gravity_pct    = 1.48,
        friction       = 0.82
    },

    rendering = {
        frame_width  = 256,
        frame_height = 256,
        body_color   = { 36, 38, 48 },
        shader       = "phantom_blood",

        parts = {
            chakram_back = {
                sprite_sheet    = "Assets/Characters/phantom/Chackram_Stand_back.png",
                shader          = "phantom_blood",
                z_order         = 1,
                visible         = true,
                is_socket       = false,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.0,
                width_pct       = 2.38,
                height_pct      = 0.70,
                rotation        = 0,
                color           = { 200, 200, 200 },
                secondary_color = BLOOD_DEEP,
                glow_color      = BLOOD_PRIMARY
            },
            left_leg = {
                sprite_sheet    = "Assets/Characters/phantom/Left_leg.png",
                shader          = "phantom_blood",
                z_order         = 2,
                x_offset_pct    = -0.19,
                y_offset_pct    = 0.34,
                width_pct       = 0.29,
                height_pct      = 0.34,
                rotation        = 8,
                color           = { 42, 45, 56 },
                secondary_color = { 16, 18, 24 },
                glow_color      = BLOOD_PRIMARY
            },
            right_leg = {
                sprite_sheet    = "Assets/Characters/phantom/Right_leg.png",
                shader          = "phantom_blood",
                z_order         = 3,
                x_offset_pct    = 0.19,
                y_offset_pct    = 0.34,
                width_pct       = 0.29,
                height_pct      = 0.34,
                rotation        = -8,
                color           = { 46, 49, 62 },
                secondary_color = { 18, 20, 26 },
                glow_color      = BLOOD_PRIMARY
            },
            body = {
                sprite_sheet    = "Assets/Characters/phantom/Body.png",
                shader          = "phantom_blood",
                z_order         = 4,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.02,
                width_pct       = 0.74,
                height_pct      = 0.44,
                rotation        = 4,
                color           = { 44, 47, 58 },
                secondary_color = { 16, 18, 24 },
                glow_color      = BLOOD_PRIMARY
            },
            head = {
                sprite_sheet    = "Assets/Characters/phantom/Head.png",
                shader          = "phantom_blood",
                z_order         = 5,
                x_offset_pct    = 0.02,
                y_offset_pct    = -0.28,
                width_pct       = 0.56,
                height_pct      = 0.24,
                rotation        = 0,
                color           = { 120, 128, 145 },
                secondary_color = { 42, 46, 56 },
                glow_color      = BLOOD_CREST
            },
            chakram_front = {
                sprite_sheet    = "Assets/Characters/phantom/Chackram_Stand_front.png",
                shader          = "phantom_blood",
                z_order         = 6,
                visible         = true,
                is_socket       = false,
                x_offset_pct    = 0.0,
                y_offset_pct    = 0.0,
                width_pct       = 2.38,
                height_pct      = 0.70,
                rotation        = 0,
                color           = { 220, 220, 220 },
                secondary_color = BLOOD_DEEP,
                glow_color      = BLOOD_CREST
            }
        }
    },

    on_passive = function(player, character, dt)
        if character.CustomData["shader_init"] == nil then
            character.CustomData["shader_init"] = 1.0
            character:SetPartShaderFloat("left_leg",      "u_PartMode", 0.0)
            character:SetPartShaderFloat("right_leg",     "u_PartMode", 0.0)
            character:SetPartShaderFloat("head",          "u_PartMode", 1.0)
            character:SetPartShaderFloat("body",          "u_PartMode", 2.0)
            character:SetPartShaderFloat("chakram_back",  "u_PartMode", 3.0)
            character:SetPartShaderFloat("chakram_front", "u_PartMode", 3.0)
        end

        local timer = character.CustomData["chakram_air_timer"] or 0.0
        if timer > 0.0 then
            timer = math.max(0.0, timer - dt)
            character.CustomData["chakram_air_timer"] = timer
            if timer <= 0.0 then
                SetChakramEquipped(character, true)
                PlaySkillSfx(player, SFX.chakram_recall)
                SpawnVFX(player, {
                    preset   = "Shockwave",
                    shader   = "phantom_blood_ring",
                    scale    = 0.95,
                    lifetime = 0.24,
                    color    = BLOOD_PRIMARY
                })
            end
        elseif character.CustomData["has_chakram"] == nil then
            SetChakramEquipped(character, true)
        end

        local armed = HasChakram(character)
        character:SetShaderFloat("u_Disarmed", armed and 0.0 or 1.0)

        local targetFlare = (character.ActiveSkill ~= nil) and 1.35 or 0.0
        local curFlare = character.CustomData["flare"] or 0.0
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 12.0)
        character.CustomData["flare"] = curFlare
        character:SetShaderFloat("u_AttackIntensity", curFlare)

        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        character.CustomData["anim_t"] = animT

        if character.ActiveSkill == nil then
            local breathe = math.sin(animT * 4.2) * 0.012
            local speedX = math.abs(player.Velocity.X)
            local isWalking = player.IsGrounded and speedX > 15.0

            if not player.IsGrounded then
                local airBlend = Clamp((player.Velocity.Y + 320.0) / 640.0, 0.0, 1.0)
                LerpPart(character, "body",       0.00,  0.00,  -4.0,  0.04,  0.03,  12.0, airBlend)
                LerpPart(character, "head",       0.02, -0.29,  -4.0,  0.06, -0.26,   4.0, airBlend)
                LerpPart(character, "left_leg",  -0.18,  0.30,  20.0, -0.24,  0.34,  26.0, airBlend)
                LerpPart(character, "right_leg",  0.22,  0.25, -24.0,  0.22,  0.32, -16.0, airBlend)
                if armed then
                    local airTilt = Lerp(-18.0, 8.0, SmoothStep(airBlend))
                    SetChakramPose(character, 0.02, 0.0, airTilt)
                end
            elseif player.IsCrouching then
                local crouchLean = armed and 14.0 or 18.0
                character:SetPartOffset("body",       0.03,  0.06, crouchLean)
                character:SetPartOffset("head",       0.06, -0.24,  2.0)
                character:SetPartOffset("left_leg",  -0.25,  0.34, 22.0)
                character:SetPartOffset("right_leg",  0.25,  0.34, -22.0)
                if armed then
                    SetChakramPose(character, 0.04, 0.05, -6.0)
                end
            elseif isWalking then
                local stride = math.sin(animT * (armed and 15.0 or 18.0))
                local lean = armed and 10.0 or 16.0
                local bob = math.abs(stride) * 0.013
                character:SetPartOffset("body",       0.01,  0.02 - bob, lean)
                character:SetPartOffset("head",       0.04, -0.28 - bob * 0.7, 2.0)
                character:SetPartOffset("left_leg",  -0.16 - stride * 0.17, 0.34,  stride * 24.0)
                character:SetPartOffset("right_leg",  0.16 + stride * 0.17, 0.34, -stride * 24.0)
                if armed then
                    SetChakramPose(character, 0.02, -bob * 0.5, -8.0 + math.sin(animT * 6.0) * 3.0)
                end
            else
                local lean = armed and 4.0 or 8.0
                character:SetPartOffset("body",       0.00,  0.02 + breathe, lean)
                character:SetPartOffset("head",       0.02, -0.28 + breathe * 1.1, 0.0)
                character:SetPartOffset("left_leg",  -0.19,  0.34,  8.0)
                character:SetPartOffset("right_leg",  0.19,  0.34, -8.0)
                if armed then
                    local ringOsc = math.sin(animT * 4.2) * 0.016
                    local tilt = -12.0 + math.sin(animT * 3.0) * 3.5
                    SetChakramPose(character, 0.0, ringOsc, tilt)
                end
            end
        end
    end,

    skills = {
        shadow_chakram = {
            input_trigger   = Keys.KeyTop,
            damage          = 0,
            startup_frames  = 7,
            active_frames   = 3,
            recovery_frames = 11,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = CHAKRAM_HIT_STUN,
            cooldown_time   = 1.85,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame

                if f <= 6 then
                    local t = f / 6.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.05,  0.03, -14.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0, -0.02, -0.27,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.25,  0.34,  18.0, t)
                    LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.22,  0.34, -14.0, t)
                    if HasChakram(character) then
                        local cx = Lerp(0.0, -0.26, SmoothStep(t))
                        local cy = Lerp(0.0, -0.10, SmoothStep(t))
                        local cr = Lerp(-12.0, -34.0, SmoothStep(t))
                        SetChakramPose(character, cx, cy, cr)
                    end
                elseif f <= 10 then
                    local t = (f - 6) / 4.0
                    LerpPart(character, "body",      -0.05,  0.03, -14.0,  0.09,  0.03,  20.0, t)
                    LerpPart(character, "head",      -0.02, -0.27,  -6.0,  0.12, -0.26,   8.0, t)
                    LerpPart(character, "left_leg",  -0.25,  0.34,  18.0, -0.30,  0.34,  28.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.34, -14.0,  0.28,  0.34, -22.0, t)
                else
                    local t = (f - 10) / 11.0
                    LerpPart(character, "body",       0.09,  0.03,  20.0,  0.00,  0.02,   8.0, t)
                    LerpPart(character, "head",       0.12, -0.26,   8.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.34,  28.0, -0.19,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.34, -22.0,  0.19,  0.34,  -8.0, t)
                end

                if f == 4 then
                    character:SpawnAfterimage(175, 18, 42)
                elseif f == 7 then
                    SetChakramEquipped(character, false)
                    character.CustomData["chakram_air_timer"] = CHAKRAM_LIFETIME

                    PlaySkillSfx(player, SFX.chakram_throw)
                    SpawnBloodSlash(player, 0.06, -0.02, 1.55, 0, false)

                    CreateProjectile(player, {
                        sprite_sheet   = "Assets/Characters/phantom/Chackram_Projectile.png",
                        x_offset_pct   = 0.06,
                        y_offset_pct   = -0.02,
                        speed_x_pct    = 0.64,
                        width_pct      = 0.115,
                        height_pct     = 0.185,
                        damage         = CHAKRAM_HIT_DAMAGE,
                        hitStun        = CHAKRAM_HIT_STUN,
                        lifetime       = CHAKRAM_LIFETIME,
                        destroy_on_hit = false,
                        color          = BLOOD_PRIMARY,
                        shader         = "Chackram_Projectile",
                        trajectory     = Trajectories.Boomerang(CHAKRAM_TURN_TIME, CHAKRAM_RETURN_ACCEL),
                        on_hit         = function(owner, hit_player, proj)
                            local isReturning = (proj ~= nil and proj.ElapsedTime > CHAKRAM_TURN_TIME)
                            local pull = isReturning and -0.14 or 0.07
                            ApplyHitForce(owner, hit_player, CHAKRAM_HIT_DAMAGE, CHAKRAM_HIT_STUN, pull)
                            PlaySkillSfx(owner, SFX.chakram_hit, { pitch = isReturning and 1.04 or 0.98 })
                            SetHitstop(3)
                            SpawnVFX(owner, {
                                preset          = "HeavyHitSpark",
                                spawn_at_target = true,
                                scale           = 0.95,
                                color           = BLOOD_CREST
                            })
                        end
                    })
                end
            end
        },

        crimson_rupture = {
            input_trigger   = Keys.KeyBottom,
            damage          = 12,
            attack_height   = "low",
            startup_frames  = 8,
            active_frames   = 5,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.70, y_offset_pct = 0.58, width_pct = 1.25, height_pct = 0.42 },
            hitStun         = 0.44,
            cooldown_time   = 1.9,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local armed = HasChakram(character)

                if armed then
                    SetHitbox(character.ActiveSkill, 0.70, 0.58, 1.25, 0.42)

                    if f <= 7 then
                        local t = f / 7.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.04, -0.02, -12.0, t)
                        LerpPart(character, "head",       0.02, -0.28,   0.0, -0.01, -0.32,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.22,  0.34,  14.0, t)
                        LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.20,  0.34, -12.0, t)
                        SetChakramPose(character, Lerp(0.0, 0.22, SmoothStep(t)), Lerp(0.0, -0.34, SmoothStep(t)), Lerp(-12.0, -58.0, SmoothStep(t)))
                    elseif f <= 13 then
                        local t = (f - 7) / 6.0
                        LerpPart(character, "body",      -0.04, -0.02, -12.0,  0.08,  0.08,  22.0, t)
                        LerpPart(character, "head",      -0.01, -0.32,  -6.0,  0.12, -0.21,  10.0, t)
                        LerpPart(character, "left_leg",  -0.22,  0.34,  14.0, -0.30,  0.35,  26.0, t)
                        LerpPart(character, "right_leg",  0.20,  0.34, -12.0,  0.28,  0.35, -24.0, t)
                        SetChakramPose(character, Lerp(0.22, 0.48, SmoothStep(t)), Lerp(-0.34, 0.28, SmoothStep(t)), Lerp(-58.0, 32.0, SmoothStep(t)))
                    else
                        local t = (f - 13) / 14.0
                        LerpPart(character, "body",       0.08,  0.08,  22.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.12, -0.21,  10.0,  0.02, -0.28,   0.0, t)
                        LerpPart(character, "left_leg",  -0.30,  0.35,  26.0, -0.19,  0.34,   8.0, t)
                        LerpPart(character, "right_leg",  0.28,  0.35, -24.0,  0.19,  0.34,  -8.0, t)
                        SetChakramPose(character, Lerp(0.48, 0.0, SmoothStep(t)), Lerp(0.28, 0.0, SmoothStep(t)), Lerp(32.0, -12.0, SmoothStep(t)))
                    end

                    if f == 3 then
                        character:SpawnAfterimage(175, 18, 42)
                    elseif f == 8 then
                        PlaySkillSfx(player, SFX.rupture_slam)
                        TriggerScreenShake(6, 8, 6)
                        SpawnBloodSlash(player, 0.07, 0.04, 1.10, 72, false)
                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "phantom_blood_ring",
                            x_offset_pct = 0.06,
                            y_offset_pct = 0.05,
                            scale        = 0.95,
                            lifetime     = 0.24,
                            color        = BLOOD_PRIMARY
                        })

                        CreateProjectile(player, {
                            x_offset_pct   = 0.065,
                            y_offset_pct   = 0.04,
                            speed_x_pct    = 0.52,
                            width_pct      = 0.075,
                            height_pct     = 0.105,
                            damage         = 11,
                            hitStun        = 0.42,
                            knockback_pct  = 0.16,
                            lifetime       = 0.85,
                            attack_height  = "low",
                            destroy_on_hit = true,
                            color          = BLOOD_PRIMARY,
                            shader         = "blood_wave"
                        })
                    end
                else
                    SetHitbox(character.ActiveSkill, 0.55, 0.65, 1.05, 0.32)

                    if f <= 4 then
                        local t = f / 4.0
                        LerpPart(character, "body",       0.00,  0.02,   8.0, -0.06,  0.12, -32.0, t)
                        LerpPart(character, "head",       0.02, -0.28,   0.0, -0.10, -0.16, -24.0, t)
                        LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.26,  0.35,  32.0, t)
                        LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.34,  0.34, -68.0, t)
                    elseif f <= 12 then
                        local t = (f - 4) / 8.0
                        LerpPart(character, "body",      -0.06,  0.12, -32.0, -0.08,  0.14, -40.0, t)
                        LerpPart(character, "head",      -0.10, -0.16, -24.0, -0.14, -0.14, -28.0, t)
                        LerpPart(character, "left_leg",  -0.26,  0.35,  32.0, -0.28,  0.35,  38.0, t)
                        LerpPart(character, "right_leg",  0.34,  0.34, -68.0,  0.40,  0.34, -76.0, t)
                    else
                        local t = (f - 12) / 15.0
                        LerpPart(character, "body",      -0.08,  0.14, -40.0,  0.00,  0.02,   8.0, t)
                        LerpPart(character, "head",      -0.14, -0.14, -28.0,  0.02, -0.28,   0.0, t)
                        LerpPart(character, "left_leg",  -0.28,  0.35,  38.0, -0.19,  0.34,   8.0, t)
                        LerpPart(character, "right_leg",  0.40,  0.34, -76.0,  0.19,  0.34,  -8.0, t)
                    end

                    if f == 4 then
                        PlaySkillSfx(player, SFX.slide_whoosh)
                    end
                    if f >= 4 and f <= 10 then
                        player:Translate(FacingDir(player) * character.WalkSpeed * 1.9 * dt, 0)
                        if f % 2 == 0 then
                            character:SpawnAfterimage(115, 35, 185)
                        end
                    end
                end
            end,
            on_hit = function(attacker, defender, skill)
                local armed = HasChakram(attacker.CurrentCharacter)
                local dmg = armed and 12 or 11
                local kb  = armed and 0.16 or 0.10
                ApplyHitForce(attacker, defender, dmg, skill.HitStun, kb)
                PlaySkillSfx(attacker, armed and SFX.rupture_hit or SFX.slide_hit)
                SetHitstop(armed and 4 or 2)
            end
        },

        chakram_cleave = {
            input_trigger   = Keys.KeyRight,
            damage          = 15,
            startup_frames  = 5,
            active_frames   = 6,
            recovery_frames = 11,
            hitbox          = { x_offset_pct = 0.65, y_offset_pct = 0.05, width_pct = 1.55, height_pct = 0.85 },
            hitStun         = 0.44,
            cooldown_time   = 1.1,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local armed = HasChakram(character)

                if armed then
                    SetHitbox(character.ActiveSkill, 0.65, 0.05, 1.55, 0.85)

                    if f <= 4 then
                        local t = f / 4.0
                        LerpPart(character, "body",       0.00,  0.02,   4.0, -0.05,  0.03, -12.0, t)
                        LerpPart(character, "head",       0.02, -0.28,   0.0, -0.01, -0.27,  -6.0, t)
                        LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.24,  0.34,  18.0, t)
                        LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.22,  0.34, -14.0, t)
                        SetChakramPose(character, Lerp(0.0, -0.20, SmoothStep(t)), 0.0, Lerp(-12.0, -28.0, SmoothStep(t)))
                    elseif f <= 11 then
                        local t = (f - 4) / 7.0
                        LerpPart(character, "body",      -0.05,  0.03, -12.0,  0.10,  0.03,  20.0, t)
                        LerpPart(character, "head",      -0.01, -0.27,  -6.0,  0.14, -0.26,   8.0, t)
                        LerpPart(character, "left_leg",  -0.24,  0.34,  18.0, -0.32,  0.34,  30.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.34, -14.0,  0.30,  0.34, -24.0, t)
                        SetChakramPose(character, Lerp(-0.20, 0.46, SmoothStep(t)), Lerp(0.0, -0.02, SmoothStep(t)), Lerp(-28.0, 24.0, SmoothStep(t)))
                    else
                        local t = (f - 11) / 11.0
                        LerpPart(character, "body",       0.10,  0.03,  20.0,  0.00,  0.02,   4.0, t)
                        LerpPart(character, "head",       0.14, -0.26,   8.0,  0.02, -0.28,   0.0, t)
                        LerpPart(character, "left_leg",  -0.32,  0.34,  30.0, -0.19,  0.34,   8.0, t)
                        LerpPart(character, "right_leg",  0.30,  0.34, -24.0,  0.19,  0.34,  -8.0, t)
                        SetChakramPose(character, Lerp(0.46, 0.0, SmoothStep(t)), Lerp(-0.02, 0.0, SmoothStep(t)), Lerp(24.0, -12.0, SmoothStep(t)))
                    end

                    if f >= 3 and f <= 8 then
                        player:Translate(FacingDir(player) * character.WalkSpeed * 1.55 * dt, 0)
                    end
                    if f == 5 then
                        PlaySkillSfx(player, SFX.cleave_slash)
                        SpawnBloodSlash(player, 0.055, -0.01, 1.05, -8, false)
                    end
                else
                    SetHitbox(character.ActiveSkill, 0.55, 0.28, 0.95, 0.45)

                    if f <= 3 then
                        local t = f / 3.0
                        LerpPart(character, "body",       0.00,  0.02,   8.0, -0.04,  0.05,  -6.0, t)
                        LerpPart(character, "head",       0.02, -0.28,   0.0, -0.01, -0.25,  -4.0, t)
                        LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.25,  0.34,  18.0, t)
                        LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.22,  0.34, -14.0, t)
                    elseif f <= 8 then
                        local t = (f - 3) / 5.0
                        LerpPart(character, "body",      -0.04,  0.05,  -6.0,  0.12,  0.04,  24.0, t)
                        LerpPart(character, "head",      -0.01, -0.25,  -4.0,  0.16, -0.24,  10.0, t)
                        LerpPart(character, "left_leg",  -0.25,  0.34,  18.0, -0.34,  0.34,  34.0, t)
                        LerpPart(character, "right_leg",  0.22,  0.34, -14.0,  0.32,  0.34, -26.0, t)
                    else
                        local t = (f - 8) / 14.0
                        LerpPart(character, "body",       0.12,  0.04,  24.0,  0.00,  0.02,   8.0, t)
                        LerpPart(character, "head",       0.16, -0.24,  10.0,  0.02, -0.28,   0.0, t)
                        LerpPart(character, "left_leg",  -0.34,  0.34,  34.0, -0.19,  0.34,   8.0, t)
                        LerpPart(character, "right_leg",  0.32,  0.34, -26.0,  0.19,  0.34,  -8.0, t)
                    end

                    if f >= 3 and f <= 7 then
                        player:Translate(FacingDir(player) * character.WalkSpeed * 2.1 * dt, 0)
                    end
                    if f == 4 then
                        PlaySkillSfx(player, SFX.jab_slash)
                        character:SpawnAfterimage(115, 35, 185)
                        SpawnVFX(player, {
                            preset       = "Shockwave",
                            shader       = "phantom_blood_ring",
                            x_offset_pct = 0.045,
                            y_offset_pct = -0.01,
                            scale        = 0.72,
                            lifetime     = 0.16,
                            color        = SHADOW_VIOLET
                        })
                    end
                end
            end,
            on_hit = function(attacker, defender, skill)
                local armed = HasChakram(attacker.CurrentCharacter)
                local dmg = armed and 15 or 10
                local kb  = armed and 0.15 or 0.06
                ApplyHitForce(attacker, defender, dmg, skill.HitStun, kb)
                PlaySkillSfx(attacker, armed and SFX.cleave_hit or SFX.jab_hit)
                SetHitstop(armed and 4 or 2)
            end
        },

        phantom_blink = {
            input_trigger   = Keys.KeyLeft,
            damage          = 0,
            startup_frames  = 4,
            active_frames   = 1,
            recovery_frames = 9,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.0,
            cooldown_time   = 2.5,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local armed = HasChakram(character)

                if f <= 4 then
                    local t = f / 4.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0,  0.04,  0.08,  20.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.08, -0.20,  10.0, t)
                    LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.26,  0.34,  24.0, t)
                    LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.26,  0.34, -24.0, t)
                    if armed then
                        SetChakramPose(character, 0.0, Lerp(0.0, 0.06, SmoothStep(t)), Lerp(-12.0, -28.0, SmoothStep(t)))
                    end
                else
                    local t = (f - 4) / 10.0
                    LerpPart(character, "body",       0.06,  0.07,  18.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.10, -0.21,   8.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "left_leg",  -0.28,  0.34,  24.0, -0.19,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.26,  0.34, -22.0,  0.19,  0.34,  -8.0, t)
                    if armed then
                        SetChakramPose(character, 0.0, Lerp(0.05, 0.0, SmoothStep(t)), Lerp(12.0, -12.0, SmoothStep(t)))
                    end
                end

                if f == 2 then
                    character:SpawnAfterimage(115, 35, 185)
                    SpawnVFX(player, {
                        preset   = "Dust",
                        shader   = "phantom_blink_rift",
                        scale    = 1.35,
                        lifetime = 0.24,
                        color    = SHADOW_VIOLET
                    })
                elseif f == 4 then
                    local target = player.TargetOpponent
                    local destX
                    local destY = player.PosY

                    if target ~= nil then
                        local behindOffset = (target.FacingRight and -TELEPORT_BEHIND_PCT or TELEPORT_BEHIND_PCT) * player.ScreenWidth
                        destX = target.PosX + behindOffset
                        destY = math.min(target.PosY, PhysicsEngine.GroundY)
                        player.FacingRight = target.FacingRight
                    else
                        destX = player.PosX + FacingDir(player) * (player.ScreenWidth * TELEPORT_FORWARD_PCT)
                    end

                    ApplyCleanTeleport(player, character, destX, destY)
                    player:SetVelocity(0, 0)
                    PlaySkillSfx(player, SFX.blink_cast)
                    SpawnVFX(player, {
                        preset   = "Shockwave",
                        shader   = "phantom_blink_rift",
                        scale    = 1.35,
                        lifetime = 0.26,
                        color    = BLOOD_PRIMARY
                    })
                    character:SpawnAfterimage(185, 24, 52)
                end
            end
        },

        kunai_fan = {
            input_trigger   = Keys.KeyTop + Keys.KeyBottom,
            damage          = 0,
            attack_height   = "overhead",
            startup_frames  = 7,
            active_frames   = 4,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.30,
            cooldown_time   = 3.0,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local armed = HasChakram(character)

                if f <= 7 then
                    local t = f / 7.0
                    local spin = Lerp(-15.0, -340.0, SmoothStep(t))
                    character:SetPartOffset("body",      0.00,  0.00, spin)
                    character:SetPartOffset("head",     -0.02, -0.26, spin)
                    character:SetPartOffset("left_leg", -0.14,  0.26, spin + 28.0)
                    character:SetPartOffset("right_leg", 0.14,  0.24, spin - 24.0)
                    if armed then
                        SetChakramPose(character, 0.0, 0.0, spin)
                    end
                elseif f <= 12 then
                    local t = (f - 7) / 5.0
                    LerpPart(character, "body",      -0.02,  0.00, -10.0,  0.06,  0.02,  16.0, t)
                    LerpPart(character, "head",      -0.01, -0.27,  -6.0,  0.10, -0.26,   6.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.28,  20.0, -0.22,  0.30,  26.0, t)
                    LerpPart(character, "right_leg",  0.18,  0.26, -18.0,  0.22,  0.28, -20.0, t)
                    if armed then
                        SetChakramPose(character, 0.0, 0.0, Lerp(-24.0, 8.0, SmoothStep(t)))
                    end
                else
                    local t = (f - 12) / 13.0
                    LerpPart(character, "body",       0.06,  0.02,  16.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.10, -0.26,   6.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.30,  26.0, -0.19,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.28, -20.0,  0.19,  0.34,  -8.0, t)
                    if armed then
                        SetChakramPose(character, 0.0, 0.0, Lerp(8.0, -12.0, SmoothStep(t)))
                    end
                end

                if f == 2 then
                    local backDir = -FacingDir(player)
                    player.IsGrounded = false
                    player:SetVelocity(backDir * character.WalkSpeed * 0.65, character.JumpForce * 0.85)
                    character:SpawnAfterimage(115, 35, 185)
                elseif f == 8 then
                    PlaySkillSfx(player, SFX.kunai_throw)
                    local angles = {
                        { sx = 0.56, sy = 0.26 },
                        { sx = 0.48, sy = 0.50 },
                        { sx = 0.38, sy = 0.74 }
                    }
                    for i = 1, 3 do
                        CreateProjectile(player, {
                            x_offset_pct       = 0.04,
                            y_offset_pct       = 0.0,
                            speed_x_pct        = angles[i].sx,
                            speed_y_pct        = angles[i].sy,
                            width_pct          = 0.024,
                            height_pct         = 0.024,
                            damage             = 6,
                            hitStun            = 0.30,
                            knockback_pct      = 0.06,
                            lifetime           = 1.2,
                            rotate_to_velocity = true,
                            color              = BLOOD_CREST,
                            shader             = "kunai"
                        })
                    end
                end
            end
        },

        crescent_ascent = {
            input_trigger   = Keys.KeyTop + Keys.KeyRight,
            damage          = 20,
            attack_height   = "overhead",
            startup_frames  = 5,
            active_frames   = 7,
            recovery_frames = 14,
            hitbox          = { x_offset_pct = 0.55, y_offset_pct = -0.35, width_pct = 1.35, height_pct = 1.25 },
            hitStun         = 0.82,
            cooldown_time   = 2.8,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame
                local armed = HasChakram(character)

                if f <= 4 then
                    local t = f / 4.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0,  0.02,  0.06,  14.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.05, -0.23,   4.0, t)
                    LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.25,  0.35,  22.0, t)
                    LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.24,  0.35, -20.0, t)
                    if armed then
                        SetChakramPose(character, Lerp(0.0, 0.20, SmoothStep(t)), Lerp(0.0, 0.16, SmoothStep(t)), Lerp(-12.0, -75.0, SmoothStep(t)))
                    end
                elseif f <= 12 then
                    local t = (f - 4) / 8.0
                    LerpPart(character, "body",       0.02,  0.06,  14.0, -0.02, -0.04, -12.0, t)
                    LerpPart(character, "head",       0.05, -0.23,   4.0,  0.00, -0.32,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.25,  0.35,  22.0, -0.18,  0.28,  20.0, t)
                    LerpPart(character, "right_leg",  0.24,  0.35, -20.0,  0.22,  0.24, -26.0, t)
                    if armed then
                        local swing = Lerp(-75.0, 55.0, SmoothStep(t))
                        SetChakramPose(character, Lerp(0.20, 0.35, SmoothStep(t)), Lerp(0.16, -0.26, SmoothStep(t)), swing)
                    end
                    if f % 2 == 1 then
                        character:SpawnAfterimage(185, 24, 52)
                    end
                else
                    local t = (f - 12) / 14.0
                    LerpPart(character, "body",      -0.02, -0.04, -12.0,  0.02,  0.02,   6.0, t)
                    LerpPart(character, "head",       0.00, -0.32,  -6.0,  0.03, -0.28,   0.0, t)
                    LerpPart(character, "left_leg",  -0.18,  0.28,  20.0, -0.20,  0.33,  12.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.24, -26.0,  0.20,  0.32, -12.0, t)
                    if armed then
                        SetChakramPose(character, Lerp(0.35, 0.0, SmoothStep(t)), Lerp(-0.26, 0.0, SmoothStep(t)), Lerp(55.0, -12.0, SmoothStep(t)))
                    end
                end

                if f == 2 then
                    player.IsGrounded = false
                    player:SetVelocity(FacingDir(player) * character.WalkSpeed * 0.85, character.JumpForce * 0.92)
                elseif f == 5 then
                    PlaySkillSfx(player, SFX.ascent_slash)
                    SpawnBloodSlash(player, 0.045, -0.06, 1.05, -62, true)
                end
            end,
            on_hit = function(attacker, defender, skill)
                ApplyLaunchForce(attacker, defender, skill.Damage, skill.HitStun, 0.07, -0.74)
                PlaySkillSfx(attacker, SFX.ascent_hit)
                SetHitstop(5)
            end
        },

        blood_eclipse_orb = {
            input_trigger   = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            damage          = 0,
            attack_height   = "overhead",
            startup_frames  = 15,
            active_frames   = 4,
            recovery_frames = 18,
            hitbox          = { x_offset_pct = 0.0, y_offset_pct = 0.0, width_pct = 0.0, height_pct = 0.0 },
            hitStun         = 0.90,
            cooldown_time   = 7.5,
            is_blockbreak   = true,
            is_customlogic  = true,
            on_customlogic  = function(player, character, dt)
                local f = character.CurrentActionFrame

                if f == 1 then
                    SetChakramEquipped(character, true)
                    character.CustomData["chakram_air_timer"] = 0.0

                    player.IsGrounded = false
                    player:SetVelocity(-FacingDir(player) * character.WalkSpeed * 0.25, player.ScreenHeight * HIGH_JUMP_VEL_PCT)
                    character:SpawnAfterimage(185, 24, 52)
                    PlaySkillSfx(player, SFX.orb_charge)
                end

                if f <= 5 then
                    local t = f / 5.0
                    LerpPart(character, "body",       0.00,  0.02,   4.0, -0.04, -0.02, -10.0, t)
                    LerpPart(character, "head",       0.02, -0.28,   0.0,  0.00, -0.30,  -4.0, t)
                    LerpPart(character, "left_leg",  -0.19,  0.34,   8.0, -0.22,  0.28,  20.0, t)
                    LerpPart(character, "right_leg",  0.19,  0.34,  -8.0,  0.22,  0.26, -22.0, t)
                    SetChakramPose(character, Lerp(0.0, 0.40, SmoothStep(t)), Lerp(0.0, -0.15, SmoothStep(t)), Lerp(-12.0, 0.0, SmoothStep(t)))
                elseif f <= ORB_CHARGE_FRAMES then
                    local t = (f - 5) / (ORB_CHARGE_FRAMES - 5)
                    player:SetVelocity(0, 0)
                    LerpPart(character, "body",      -0.04, -0.02, -10.0, -0.06, -0.01, -14.0, t)
                    LerpPart(character, "head",       0.00, -0.30,  -4.0, -0.01, -0.29,  -6.0, t)
                    LerpPart(character, "left_leg",  -0.22,  0.28,  20.0, -0.24,  0.30,  22.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.26, -22.0,  0.22,  0.29, -20.0, t)
                    local chargeSpin = (f - 6) * 45.0
                    SetChakramPose(character, 0.45, -0.15, chargeSpin)

                    if f == 7 then
                        TriggerPaletteShift(0.75, 0.05, 0.18, 0.45, 10, 0.25)
                        SpawnVFX(player, {
                            preset       = "HealGlow",
                            shader       = "phantom_eclipse_charge",
                            x_offset_pct = 0.05,
                            y_offset_pct = -0.03,
                            scale        = 1.45,
                            lifetime     = 0.34,
                            color        = BLOOD_PRIMARY
                        })
                    end
                elseif f <= 19 then
                    local t = (f - ORB_CHARGE_FRAMES) / (19 - ORB_CHARGE_FRAMES)
                    LerpPart(character, "body",      -0.06, -0.01, -14.0,  0.10,  0.03,  20.0, t)
                    LerpPart(character, "head",      -0.01, -0.29,  -6.0,  0.14, -0.26,   8.0, t)
                    LerpPart(character, "left_leg",  -0.24,  0.30,  22.0, -0.30,  0.33,  28.0, t)
                    LerpPart(character, "right_leg",  0.22,  0.29, -20.0,  0.28,  0.32, -24.0, t)
                    SetChakramPose(character, 0.48, Lerp(-0.15, 0.02, SmoothStep(t)), Lerp(0.0, 32.0, SmoothStep(t)))
                else
                    local t = (f - 19) / 18.0
                    LerpPart(character, "body",       0.10,  0.03,  20.0,  0.00,  0.02,   4.0, t)
                    LerpPart(character, "head",       0.14, -0.26,   8.0,  0.02, -0.28,   0.0, t)
                    LerpPart(character, "left_leg",  -0.30,  0.33,  28.0, -0.19,  0.34,   8.0, t)
                    LerpPart(character, "right_leg",  0.28,  0.32, -24.0,  0.19,  0.34,  -8.0, t)
                    SetChakramPose(character, Lerp(0.48, 0.0, SmoothStep(t)), Lerp(0.02, 0.0, SmoothStep(t)), Lerp(32.0, -12.0, SmoothStep(t)))
                end

                if f == 15 then
                    PlaySkillSfx(player, SFX.orb_fire)
                    TriggerScreenShake(8, 8, 8)
                    SpawnBloodSlash(player, 0.07, -0.02, 1.20, 35, false)

                    player:SetVelocity(-FacingDir(player) * character.WalkSpeed * 0.55, character.JumpForce * 0.35)

                    CreateProjectile(player, {
                        x_offset_pct   = 0.06,
                        y_offset_pct   = -0.02,
                        speed_x_pct    = 0.52,
                        speed_y_pct    = 0.44,
                        width_pct      = 0.125,
                        height_pct     = 0.21,
                        damage         = 34,
                        hitStun        = 0.90,
                        knockback_pct  = 0.24,
                        lifetime       = 1.8,
                        attack_height  = "overhead",
                        is_blockbreak  = true,
                        destroy_on_hit = true,
                        color          = BLOOD_PRIMARY,
                        shader         = "blood_eclipse_orb",
                        on_hit         = function(owner, hit_player, proj)
                            ApplyLaunchForce(owner, hit_player, 34, 0.90, 0.18, -0.62)
                            PlaySkillSfx(owner, SFX.orb_explode)
                            SetHitstop(8)
                            TriggerScreenShake(12, 12, 10)
                            TriggerImpactFrame(3, 2)
                            SpawnVFX(owner, {
                                preset          = "Explosion",
                                shader          = "phantom_eclipse_burst",
                                spawn_at_target = true,
                                scale           = 1.65,
                                lifetime        = 0.42,
                                color           = BLOOD_PRIMARY
                            })
                        end
                    })
                end
            end
        }
    }
}

return Character
