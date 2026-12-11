local GUARD_CRUSH_BASE_DAMAGE = 24
local GUARD_CRUSH_BREAK_DAMAGE = 34
local GUARD_CRUSH_BREAK_STUN = 1.15
local GUARD_CRUSH_KNOCKBACK_PCT = 0.32
local GUARD_CRUSH_LUNGE_MULT = 1.4
local HEAT_DECAY_PER_SEC = 5.5
local JAB_KNOCKBACK_PCT = 0.11
local JAB_LUNGE_SPEED_MULT = 0.9
local MAX_GAUNTLET_HEAT = 100
local METEOR_BREAK_DAMAGE = 44
local METEOR_BREAK_KNOCKBACK_PCT = 0.36
local METEOR_BREAK_STUN = 1.25
local METEOR_DIVE_VEL_X_PCT = 0.74
local METEOR_DIVE_VEL_Y_PCT = 1.28
local METEOR_IMPACT_DAMAGE = 34
local METEOR_LEAP_VEL_Y_PCT = -0.68
local OVERDRIVE_THRESHOLD = 50
local PARRY_COUNTER_DAMAGE = 26
local PARRY_COUNTER_STUN = 0.95
local PARRY_HEAL_AMOUNT = 10
local PARRY_KNOCKBACK_PCT = 0.3
local SWEEP_KNOCKBACK_PCT = 0.22
local UPPERCUT_LAUNCH_FRAME = 4
local UPPERCUT_SELF_JUMP_Y_MULT = 1.05
local UPPERCUT_SELF_SPEED_X_MULT = 0.65
local UPPERCUT_TARGET_LAUNCH_X = 0.08
local UPPERCUT_TARGET_LAUNCH_Y = -0.78

local SFX = {
    blast_fire = { sound = "brawler_kinetic_blast", pitch = 1, volume = 0.84, pitch_jitter = 0.05, volume_jitter = 0.05 },
    blast_hit = { sound = "brawler_thermal_burst", pitch = 0.98, volume = 0.82, pitch_jitter = 0.06, volume_jitter = 0.06 },
    blast_overdrive = { sound = "brawler_overdrive_blast", pitch = 0.95, volume = 0.92, pitch_jitter = 0.06, volume_jitter = 0.06 },
    crush_charge = { sound = "brawler_gauntlet_charge", pitch = 0.94, volume = 0.82, pitch_jitter = 0.03, volume_jitter = 0.05 },
    crush_hit = { sound = "brawler_heavy_hit", pitch = 0.93, volume = 0.94, pitch_jitter = 0.03, volume_jitter = 0.04 },
    crush_impact = { sound = "heavy_slam", pitch = 0.92, volume = 0.96, pitch_jitter = 0.06, volume_jitter = 0.06 },
    jab_hit = { sound = "brawler_jab_hit", pitch = 1.02, volume = 0.82, pitch_jitter = 0.06, volume_jitter = 0.05 },
    jab_swing = { sound = "brawler_jab_whoosh", pitch = 1.03, volume = 0.72, pitch_jitter = 0.06, volume_jitter = 0.05 },
    meteor_hit = { sound = "brawler_heavy_hit", pitch = 0.88, volume = 0.96, pitch_jitter = 0.03, volume_jitter = 0.04 },
    meteor_leap = { sound = "brawler_meteor_leap", pitch = 0.98, volume = 0.85, pitch_jitter = 0.04, volume_jitter = 0.05 },
    meteor_slam = { sound = "brawler_meteor_impact", pitch = 0.9, volume = 0.98, pitch_jitter = 0.06, volume_jitter = 0.06 },
    parry_counter = { sound = "combat_counter", pitch = 0.92, volume = 0.94, pitch_jitter = 0.03, volume_jitter = 0.04 },
    parry_heal = { sound = "combat_heal", pitch = 1.02, volume = 0.72, pitch_jitter = 0.02, volume_jitter = 0.04 },
    parry_stance = { sound = "parry_stance", pitch = 0.94, volume = 0.75, pitch_jitter = 0.03, volume_jitter = 0.05 },
    sweep_hit = { sound = "brawler_medium_hit", pitch = 0.95, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
    sweep_swing = { sound = "brawler_sweep_whoosh", pitch = 0.96, volume = 0.78, pitch_jitter = 0.05, volume_jitter = 0.05 },
    uppercut_hit = { sound = "brawler_heavy_hit", pitch = 0.96, volume = 0.92, pitch_jitter = 0.04, volume_jitter = 0.05 },
    uppercut_launch = { sound = "brawler_uppercut_whoosh", pitch = 1, volume = 0.88, pitch_jitter = 0.04, volume_jitter = 0.05 },
}

-- START ID:prelude_0 VisualBlock:RawLuaBlock
local function AddGauntletHeat(character, amount)
    local heat = Clamp((character.CustomData["heat"] or 0.0) + amount, 0.0, MAX_GAUNTLET_HEAT)
    character.CustomData["heat"] = heat
    return heat
end
-- END ID:prelude_0 VisualBlock:RawLuaBlock

-- START ID:prelude_1 VisualBlock:RawLuaBlock
local function GetHeatBonusDamage(character, baseDamage)
    local heat = character.CustomData["heat"] or 0.0
    local bonusMult = 1.0 + (heat / MAX_GAUNTLET_HEAT) * 0.25
    return math.floor(baseDamage * bonusMult), heat
end
-- END ID:prelude_1 VisualBlock:RawLuaBlock

-- START ID:prelude_2 VisualBlock:RawLuaBlock
local function ComputeTargetLiquidColor(t)
    if t < 0.5 then
        local u = t / 0.5
        return 255.0, 185.0 - (75.0 * u), 65.0 - (40.0 * u)
    else
        local u = (t - 0.5) / 0.5
        return 255.0, 110.0 - (84.0 * u), 25.0 - (9.0 * u)
    end
end
-- END ID:prelude_2 VisualBlock:RawLuaBlock

-- START ID:prelude_3 VisualBlock:RawLuaBlock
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
-- END ID:prelude_3 VisualBlock:RawLuaBlock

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
- Meteor Dive (Top+Bottom+Right): Armored skyward leap and steep downward gauntlet meteor plunge.]],

    on_passive = function(player, character, dt)
        -- START ID:passive_0 VisualBlock:IfCondition
        if character.CustomData["shader_init"] == nil then
            -- START ID:passive_0_then_0 VisualBlock:SetCustomData
            character.CustomData["shader_init"] = 1.0
            -- END ID:passive_0_then_0 VisualBlock:SetCustomData
            -- START ID:passive_0_then_1 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("left_gauntlet", "u_PartMode", 2.0)
            -- END ID:passive_0_then_1 VisualBlock:SetShaderUniform
            -- START ID:passive_0_then_2 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("right_gauntlet", "u_PartMode", 2.0)
            -- END ID:passive_0_then_2 VisualBlock:SetShaderUniform
            -- START ID:passive_0_then_3 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("left_leg", "u_PartMode", 3.0)
            -- END ID:passive_0_then_3 VisualBlock:SetShaderUniform
            -- START ID:passive_0_then_4 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("right_leg", "u_PartMode", 3.0)
            -- END ID:passive_0_then_4 VisualBlock:SetShaderUniform
            -- START ID:passive_0_then_5 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("body", "u_PartMode", 0.0)
            -- END ID:passive_0_then_5 VisualBlock:SetShaderUniform
            -- START ID:passive_0_then_6 VisualBlock:SetShaderUniform
            character:SetPartShaderFloat("head", "u_PartMode", 1.0)
            -- END ID:passive_0_then_6 VisualBlock:SetShaderUniform
        end
        -- END ID:passive_0 VisualBlock:IfCondition
        -- START ID:passive_1 VisualBlock:RawLuaBlock
        local targetArmor = character.IsHyperArmorActive and 1.0 or 0.0
        -- END ID:passive_1 VisualBlock:RawLuaBlock
        -- START ID:passive_2 VisualBlock:RawLuaBlock
        local curArmor = character.CustomData["armor_flash"] or 0.0
        -- END ID:passive_2 VisualBlock:RawLuaBlock
        -- START ID:passive_3 VisualBlock:RawLuaBlock
        curArmor = curArmor + (targetArmor - curArmor) * math.min(1.0, dt * 24.0)
        -- END ID:passive_3 VisualBlock:RawLuaBlock
        -- START ID:passive_4 VisualBlock:SetCustomData
        character.CustomData["armor_flash"] = curArmor
        -- END ID:passive_4 VisualBlock:SetCustomData
        -- START ID:passive_5 VisualBlock:SetShaderUniform
        character:SetShaderFloat("u_ArmorFlash", curArmor)
        -- END ID:passive_5 VisualBlock:SetShaderUniform
        -- START ID:passive_6 VisualBlock:RawLuaBlock
        local targetFlare = (character.ActiveSkill ~= nil) and 1.45 or 0.0
        -- END ID:passive_6 VisualBlock:RawLuaBlock
        -- START ID:passive_7 VisualBlock:RawLuaBlock
        local curFlare = character.CustomData["flare"] or 0.0
        -- END ID:passive_7 VisualBlock:RawLuaBlock
        -- START ID:passive_8 VisualBlock:RawLuaBlock
        curFlare = curFlare + (targetFlare - curFlare) * math.min(1.0, dt * 14.0)
        -- END ID:passive_8 VisualBlock:RawLuaBlock
        -- START ID:passive_9 VisualBlock:SetCustomData
        character.CustomData["flare"] = curFlare
        -- END ID:passive_9 VisualBlock:SetCustomData
        -- START ID:passive_10 VisualBlock:SetShaderUniform
        character:SetShaderFloat("u_AttackIntensity", curFlare)
        -- END ID:passive_10 VisualBlock:SetShaderUniform
        -- START ID:passive_11 VisualBlock:RawLuaBlock
        local heat = character.CustomData["heat"] or 0.0
        -- END ID:passive_11 VisualBlock:RawLuaBlock
        -- START ID:passive_12 VisualBlock:IfCondition
        if heat > 0.0 then
            -- START ID:passive_12_then_0 VisualBlock:RawLuaBlock
            heat = math.max(0.0, heat - HEAT_DECAY_PER_SEC * dt)
            -- END ID:passive_12_then_0 VisualBlock:RawLuaBlock
            -- START ID:passive_12_then_1 VisualBlock:SetCustomData
            character.CustomData["heat"] = heat
            -- END ID:passive_12_then_1 VisualBlock:SetCustomData
        end
        -- END ID:passive_12 VisualBlock:IfCondition
        -- START ID:passive_13 VisualBlock:RawLuaBlock
        UpdateGauntletVisuals(character, dt)
        -- END ID:passive_13 VisualBlock:RawLuaBlock
        -- START ID:passive_14 VisualBlock:RawLuaBlock
        local animT = (character.CustomData["anim_t"] or 0.0) + dt
        -- END ID:passive_14 VisualBlock:RawLuaBlock
        -- START ID:passive_15 VisualBlock:SetCustomData
        character.CustomData["anim_t"] = animT
        -- END ID:passive_15 VisualBlock:SetCustomData
        -- START ID:passive_16 VisualBlock:RawLuaBlock
        local bob = math.sin(animT * 5.6)
        -- END ID:passive_16 VisualBlock:RawLuaBlock
        -- START ID:passive_17 VisualBlock:RawLuaBlock
        local bounce = math.abs(bob) * 0.016
        -- END ID:passive_17 VisualBlock:RawLuaBlock
        -- START ID:passive_18 VisualBlock:RawLuaBlock
        local swayX = math.cos(animT * 2.8) * 0.012
        -- END ID:passive_18 VisualBlock:RawLuaBlock
        -- START ID:passive_19 VisualBlock:RawLuaBlock
        local speedX = math.abs(player.Velocity.X)
        -- END ID:passive_19 VisualBlock:RawLuaBlock
        -- START ID:passive_20 VisualBlock:RawLuaBlock
        local isWalking = player.IsGrounded and speedX > 15.0
        -- END ID:passive_20 VisualBlock:RawLuaBlock
        -- START ID:passive_21 VisualBlock:IfCondition
        if character.ActiveSkill == nil then
            -- START ID:passive_21_then_0 VisualBlock:IfCondition
            if player.IsCrouching then
                -- START ID:passive_21_then_0_then_0 VisualBlock:SetPartOffset
                character:SetPartOffset("body", 0.03, 0.07, 17.0)
                -- END ID:passive_21_then_0_then_0 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_then_1 VisualBlock:SetPartOffset
                character:SetPartOffset("head", 0.07, -0.22, 3.0)
                -- END ID:passive_21_then_0_then_1 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_then_2 VisualBlock:SetPartOffset
                character:SetPartOffset("left_leg", -0.27, 0.34, 24.0)
                -- END ID:passive_21_then_0_then_2 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_then_3 VisualBlock:SetPartOffset
                character:SetPartOffset("right_leg", 0.27, 0.34, -24.0)
                -- END ID:passive_21_then_0_then_3 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_then_4 VisualBlock:SetPartOffset
                character:SetPartOffset("left_gauntlet", -0.24, 0.07, -46.0)
                -- END ID:passive_21_then_0_then_4 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_then_5 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.30, 0.09, -62.0)
                -- END ID:passive_21_then_0_then_5 VisualBlock:SetPartOffset
            elseif not player.IsGrounded then
                -- START ID:passive_21_then_0_elif0_0 VisualBlock:RawLuaBlock
                local airU = SmoothStep((player.Velocity.Y + 420.0) / 840.0)
                -- END ID:passive_21_then_0_elif0_0 VisualBlock:RawLuaBlock
                -- START ID:passive_21_then_0_elif0_1 VisualBlock:LerpPartWindow
                LerpPart(character, "body", 0.02, 0.00, 4.0, 0.03, 0.03, 16.0, airU)
                -- END ID:passive_21_then_0_elif0_1 VisualBlock:LerpPartWindow
                -- START ID:passive_21_then_0_elif0_2 VisualBlock:LerpPartWindow
                LerpPart(character, "head", 0.04, -0.28, -4.0, 0.06, -0.25, 6.0, airU)
                -- END ID:passive_21_then_0_elif0_2 VisualBlock:LerpPartWindow
                -- START ID:passive_21_then_0_elif0_3 VisualBlock:LerpPartWindow
                LerpPart(character, "left_leg", -0.22, 0.29, 32.0, -0.26, 0.33, 18.0, airU)
                -- END ID:passive_21_then_0_elif0_3 VisualBlock:LerpPartWindow
                -- START ID:passive_21_then_0_elif0_4 VisualBlock:LerpPartWindow
                LerpPart(character, "right_leg", 0.14, 0.26, -36.0, 0.22, 0.32, -16.0, airU)
                -- END ID:passive_21_then_0_elif0_4 VisualBlock:LerpPartWindow
                -- START ID:passive_21_then_0_elif0_5 VisualBlock:LerpPartWindow
                LerpPart(character, "left_gauntlet", -0.30, -0.02, -58.0, -0.34, 0.02, -40.0, airU)
                -- END ID:passive_21_then_0_elif0_5 VisualBlock:LerpPartWindow
                -- START ID:passive_21_then_0_elif0_6 VisualBlock:LerpPartWindow
                LerpPart(character, "right_gauntlet", 0.32, 0.02, -72.0, 0.34, 0.07, -52.0, airU)
                -- END ID:passive_21_then_0_elif0_6 VisualBlock:LerpPartWindow
            elseif isWalking then
                -- START ID:passive_21_then_0_elif1_0 VisualBlock:RawLuaBlock
                local stride = math.sin(animT * 15.0)
                -- END ID:passive_21_then_0_elif1_0 VisualBlock:RawLuaBlock
                -- START ID:passive_21_then_0_elif1_1 VisualBlock:RawLuaBlock
                local walkBob = math.abs(math.cos(animT * 15.0)) * 0.018
                -- END ID:passive_21_then_0_elif1_1 VisualBlock:RawLuaBlock
                -- START ID:passive_21_then_0_elif1_2 VisualBlock:SetPartOffset
                character:SetPartOffset("body", 0.02, 0.02 - walkBob, 12.0 + stride * 3.0)
                -- END ID:passive_21_then_0_elif1_2 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_elif1_3 VisualBlock:SetPartOffset
                character:SetPartOffset("head", 0.06, -0.26 - walkBob, 2.0)
                -- END ID:passive_21_then_0_elif1_3 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_elif1_4 VisualBlock:SetPartOffset
                character:SetPartOffset("left_leg", -0.18 - stride * 0.20, 0.33 - math.max(0.0, -stride) * 0.04, stride * 28.0)
                -- END ID:passive_21_then_0_elif1_4 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_elif1_5 VisualBlock:SetPartOffset
                character:SetPartOffset("right_leg", 0.18 + stride * 0.20, 0.33 - math.max(0.0, stride) * 0.04, -stride * 28.0)
                -- END ID:passive_21_then_0_elif1_5 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_elif1_6 VisualBlock:SetPartOffset
                character:SetPartOffset("left_gauntlet", -0.30 + stride * 0.14, 0.02 - walkBob, -48.0 - stride * 20.0)
                -- END ID:passive_21_then_0_elif1_6 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_elif1_7 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34 - stride * 0.14, 0.05 - walkBob, -62.0 + stride * 20.0)
                -- END ID:passive_21_then_0_elif1_7 VisualBlock:SetPartOffset
            else
                -- START ID:passive_21_then_0_else_0 VisualBlock:RawLuaBlock
                local guardPump = math.sin(animT * 5.6) * 0.022
                -- END ID:passive_21_then_0_else_0 VisualBlock:RawLuaBlock
                -- START ID:passive_21_then_0_else_1 VisualBlock:SetPartOffset
                character:SetPartOffset("body", swayX, 0.02 - bounce, 6.0 + bob * 2.2)
                -- END ID:passive_21_then_0_else_1 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_else_2 VisualBlock:SetPartOffset
                character:SetPartOffset("head", 0.04 + swayX, -0.27 - bounce * 1.1, -bob * 1.5)
                -- END ID:passive_21_then_0_else_2 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_else_3 VisualBlock:SetPartOffset
                character:SetPartOffset("left_leg", -0.22, 0.34, 12.0)
                -- END ID:passive_21_then_0_else_3 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_else_4 VisualBlock:SetPartOffset
                character:SetPartOffset("right_leg", 0.22, 0.34, -12.0)
                -- END ID:passive_21_then_0_else_4 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_else_5 VisualBlock:SetPartOffset
                character:SetPartOffset("left_gauntlet", -0.34 + swayX, 0.01 + guardPump, -52.0 + bob * 6.0)
                -- END ID:passive_21_then_0_else_5 VisualBlock:SetPartOffset
                -- START ID:passive_21_then_0_else_6 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34 + swayX, 0.04 - guardPump, -64.0 - bob * 6.0)
                -- END ID:passive_21_then_0_else_6 VisualBlock:SetPartOffset
            end
            -- END ID:passive_21_then_0 VisualBlock:IfCondition
        end
        -- END ID:passive_21 VisualBlock:IfCondition
    end,

    physics = {
        width_pct = 0.052,
        height_pct = 0.2,
        walk_speed_pct = 0.27,
        jump_force_pct = -0.68,
        gravity_pct = 1.45,
        friction = 0.85,
    },

    rendering = {
        draw_offset_x_pct = 0,
        draw_offset_y_pct = 0,
        frame_width = 256,
        frame_height = 256,
        shader = "brawler_overdrive",
        body_color = { 185, 52, 48 },
        parts = {
            body = {
                sprite_sheet = "Assets/Characters/brawler/Body.png",
                shader = "brawler_overdrive",
                z_order = 4,
                x_offset_pct = 0,
                y_offset_pct = 0.02,
                width_pct = 0.82,
                height_pct = 0.44,
                rotation = 6,
                color = { 185, 52, 48 },
                secondary_color = { 75, 22, 26 },
                glow_color = { 255, 185, 70 },
            },
            head = {
                sprite_sheet = "Assets/Characters/brawler/Head.png",
                shader = "brawler_overdrive",
                z_order = 5,
                x_offset_pct = 0.04,
                y_offset_pct = -0.27,
                width_pct = 0.56,
                height_pct = 0.21,
                rotation = 0,
                color = { 228, 174, 134 },
                secondary_color = { 168, 114, 82 },
                glow_color = { 220, 48, 48 },
            },
            left_gauntlet = {
                sprite_sheet = "Assets/Characters/brawler/Left_gauntlet.png",
                shader = "brawler_overdrive",
                z_order = 1,
                x_offset_pct = -0.34,
                y_offset_pct = 0.02,
                width_pct = 0.6,
                height_pct = 0.28,
                rotation = -52,
                color = { 150, 158, 172 },
                secondary_color = { 54, 58, 68 },
                glow_color = { 255, 165, 45 },
            },
            left_leg = {
                sprite_sheet = "Assets/Characters/brawler/Left_leg.png",
                shader = "brawler_overdrive",
                z_order = 2,
                x_offset_pct = -0.22,
                y_offset_pct = 0.34,
                width_pct = 0.34,
                height_pct = 0.32,
                rotation = 12,
                color = { 48, 52, 66 },
                secondary_color = { 22, 24, 32 },
                glow_color = { 210, 65, 55 },
            },
            right_gauntlet = {
                sprite_sheet = "Assets/Characters/brawler/Right_gauntlet.png",
                shader = "brawler_overdrive",
                z_order = 6,
                x_offset_pct = 0.34,
                y_offset_pct = 0.06,
                width_pct = 0.64,
                height_pct = 0.3,
                rotation = -45,
                is_socket = true,
                color = { 165, 174, 188 },
                secondary_color = { 58, 62, 74 },
                glow_color = { 255, 165, 45 },
            },
            right_leg = {
                sprite_sheet = "Assets/Characters/brawler/Right_leg.png",
                shader = "brawler_overdrive",
                z_order = 3,
                x_offset_pct = 0.22,
                y_offset_pct = 0.34,
                width_pct = 0.34,
                height_pct = 0.32,
                rotation = -12,
                color = { 48, 52, 66 },
                secondary_color = { 22, 24, 32 },
                glow_color = { 210, 65, 55 },
            },
        },
    },

    animations = {
        Brawler_Blast = {
            keyframes = {
                { frame = 0, duration = 7, afterimage = false, weapon_x = -0.28, weapon_y = 0.02, weapon_angle = -22 },
                { frame = 0, duration = 4, afterimage = true, weapon_x = 0.54, weapon_y = -0.02, weapon_angle = 0 },
                { frame = 0, duration = 11, afterimage = false, weapon_x = 0.16, weapon_y = 0.02, weapon_angle = -12 },
            },
        },
        Brawler_Crush = {
            keyframes = {
                { frame = 0, duration = 11, afterimage = false, weapon_x = -0.22, weapon_y = -0.36, weapon_angle = -68 },
                { frame = 0, duration = 5, afterimage = true, weapon_x = 0.54, weapon_y = 0.16, weapon_angle = 58 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.22, weapon_y = 0.12, weapon_angle = 28 },
            },
        },
        Brawler_Jab = {
            keyframes = {
                { frame = 0, duration = 3, afterimage = false, weapon_x = -0.2, weapon_y = 0.03, weapon_angle = -14 },
                { frame = 0, duration = 3, afterimage = true, weapon_x = 0.66, weapon_y = -0.02, weapon_angle = 2 },
                { frame = 0, duration = 6, afterimage = false, weapon_x = 0.14, weapon_y = 0.02, weapon_angle = -10 },
            },
        },
        Brawler_Meteor = {
            keyframes = {
                { frame = 0, duration = 8, afterimage = false, weapon_x = -0.04, weapon_y = -0.34, weapon_angle = -72 },
                { frame = 0, duration = 10, afterimage = true, weapon_x = 0.44, weapon_y = 0.28, weapon_angle = 62 },
                { frame = 0, duration = 18, afterimage = false, weapon_x = 0.18, weapon_y = 0.1, weapon_angle = 18 },
            },
        },
        Brawler_Parry = {
            keyframes = {
                { frame = 0, duration = 2, afterimage = false, weapon_x = -0.12, weapon_y = -0.08, weapon_angle = -42 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = -0.04, weapon_y = -0.12, weapon_angle = -54 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.02, weapon_y = -0.02, weapon_angle = -22 },
            },
        },
        Brawler_Sweep = {
            keyframes = {
                { frame = 0, duration = 7, afterimage = false, weapon_x = -0.14, weapon_y = 0.12, weapon_angle = -18 },
                { frame = 0, duration = 4, afterimage = true, weapon_x = -0.24, weapon_y = 0.16, weapon_angle = -28 },
                { frame = 0, duration = 12, afterimage = false, weapon_x = 0.06, weapon_y = 0.1, weapon_angle = -14 },
            },
        },
        Brawler_Uppercut = {
            keyframes = {
                { frame = 0, duration = 5, afterimage = false, weapon_x = -0.04, weapon_y = 0.2, weapon_angle = 26 },
                { frame = 0, duration = 8, afterimage = true, weapon_x = 0.28, weapon_y = -0.38, weapon_angle = -88 },
                { frame = 0, duration = 14, afterimage = false, weapon_x = 0.14, weapon_y = -0.14, weapon_angle = -42 },
            },
        },
        idle = {
            start_frame = 0,
            frame_count = 1,
            speed = 8,
        },
        walk = {
            start_frame = 0,
            frame_count = 1,
            speed = 12,
        },
    },

    skills = {
        guard_crush = {
            input_trigger = Keys.KeyTop + Keys.KeyBottom,
            animation = "Brawler_Crush",
            damage = 24,
            attack_height = "overhead",
            startup_frames = 12,
            active_frames = 5,
            recovery_frames = 15,
            is_hyperframes = true,
            hyper_start_frame = 3,
            hyper_frames = 13,
            hitbox = { x_offset_pct = 0.65, y_offset_pct = 0.16, width_pct = 1.45, height_pct = 0.78 },
            hitStun = 0.7,
            cooldown_time = 3.8,
            is_blockbreak = true,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                -- START ID:skill_guard_crush_custom_0 VisualBlock:RawLuaBlock
                local f = character.CurrentActionFrame
                -- END ID:skill_guard_crush_custom_0 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_custom_1 VisualBlock:RawLuaBlock
                local dir = player.FacingRight and 1 or -1
                -- END ID:skill_guard_crush_custom_1 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_custom_2 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_guard_crush_custom_2 VisualBlock:SetPartOffset
                -- START ID:skill_guard_crush_custom_3 VisualBlock:IfCondition
                if f <= 11 then
                    -- START ID:skill_guard_crush_custom_3_then_0 VisualBlock:RawLuaBlock
                    local t = f / 11.0
                    -- END ID:skill_guard_crush_custom_3_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_guard_crush_custom_3_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.03, -0.02, -14.0, t)
                    -- END ID:skill_guard_crush_custom_3_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.00, -0.30, -8.0, t)
                    -- END ID:skill_guard_crush_custom_3_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.18, -0.36, -112.0, t)
                    -- END ID:skill_guard_crush_custom_3_then_3 VisualBlock:LerpPartWindow
                elseif f <= 16 then
                    -- START ID:skill_guard_crush_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    local t = (f - 11) / 5.0
                    -- END ID:skill_guard_crush_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_guard_crush_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.03, -0.02, -14.0, 0.07, 0.07, 24.0, t)
                    -- END ID:skill_guard_crush_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.00, -0.30, -8.0, 0.10, -0.22, 10.0, t)
                    -- END ID:skill_guard_crush_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.18, -0.36, -112.0, 0.48, 0.16, 14.0, t)
                    -- END ID:skill_guard_crush_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.28, 0.34, 26.0, t)
                    -- END ID:skill_guard_crush_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_elif0_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.28, 0.34, -22.0, t)
                    -- END ID:skill_guard_crush_custom_3_elif0_5 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_guard_crush_custom_3_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 16) / 16.0
                    -- END ID:skill_guard_crush_custom_3_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_guard_crush_custom_3_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.07, 0.07, 24.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_guard_crush_custom_3_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.10, -0.22, 10.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_guard_crush_custom_3_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", 0.48, 0.16, 14.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_guard_crush_custom_3_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.28, 0.34, 26.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_guard_crush_custom_3_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_guard_crush_custom_3_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.28, 0.34, -22.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_guard_crush_custom_3_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_guard_crush_custom_3 VisualBlock:IfCondition
                -- START ID:skill_guard_crush_custom_4 VisualBlock:IfCondition
                if f == 1 then
                    -- START ID:skill_guard_crush_custom_4_then_0 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.crush_charge)
                    -- END ID:skill_guard_crush_custom_4_then_0 VisualBlock:PlaySkillSfx
                elseif f >= 9 and f <= 13 and player.IsGrounded then
                    -- START ID:skill_guard_crush_custom_4_elif0_0 VisualBlock:Translate
                    player:Translate(dir * character.WalkSpeed * GUARD_CRUSH_LUNGE_MULT * dt, 0)
                    -- END ID:skill_guard_crush_custom_4_elif0_0 VisualBlock:Translate
                    -- START ID:skill_guard_crush_custom_4_elif0_1 VisualBlock:SpawnAfterimage
                    character:SpawnAfterimage(255, 150, 45)
                    -- END ID:skill_guard_crush_custom_4_elif0_1 VisualBlock:SpawnAfterimage
                elseif f == 12 then
                    -- START ID:skill_guard_crush_custom_4_elif1_0 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.crush_impact)
                    -- END ID:skill_guard_crush_custom_4_elif1_0 VisualBlock:PlaySkillSfx
                    -- START ID:skill_guard_crush_custom_4_elif1_1 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 155, 45 },
                        lifetime = 0.28,
                        preset = "Shockwave",
                        scale = 1.05,
                        shader = "brawler_ground_slam",
                        x_offset_pct = 0.055,
                        y_offset_pct = 0.045,
                    })
                    -- END ID:skill_guard_crush_custom_4_elif1_1 VisualBlock:SpawnVFX
                end
                -- END ID:skill_guard_crush_custom_4 VisualBlock:IfCondition
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_guard_crush_hit_0 VisualBlock:RawLuaBlock
                local ch = player.CurrentCharacter
                -- END ID:skill_guard_crush_hit_0 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_hit_1 VisualBlock:RawLuaBlock
                AddGauntletHeat(ch, 25.0)
                -- END ID:skill_guard_crush_hit_1 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_hit_2 VisualBlock:RawLuaBlock
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                -- END ID:skill_guard_crush_hit_2 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_hit_3 VisualBlock:RawLuaBlock
                local hot = heat >= OVERDRIVE_THRESHOLD
                -- END ID:skill_guard_crush_hit_3 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_hit_4 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, dmg, skill.HitStun, GUARD_CRUSH_KNOCKBACK_PCT)
                -- END ID:skill_guard_crush_hit_4 VisualBlock:ApplyHitForce
                -- START ID:skill_guard_crush_hit_5 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.crush_hit, { pitch = hot and 0.88 or 0.96, volume = hot and 0.98 or 0.90 })
                -- END ID:skill_guard_crush_hit_5 VisualBlock:PlaySkillSfx
                -- START ID:skill_guard_crush_hit_6 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 165, 45 },
                    preset = "HeavyHitSpark",
                    scale = hot and 1.30 or 1.15,
                    spawn_at_target = true,
                })
                -- END ID:skill_guard_crush_hit_6 VisualBlock:SpawnVFX
                -- START ID:skill_guard_crush_hit_7 VisualBlock:SetHitstop
                SetHitstop(hot and 7 or 6)
                -- END ID:skill_guard_crush_hit_7 VisualBlock:SetHitstop
                -- START ID:skill_guard_crush_hit_8 VisualBlock:CameraOrPostFX
                TriggerScreenShake(hot and 12 or 10, 8, 10)
                -- END ID:skill_guard_crush_hit_8 VisualBlock:CameraOrPostFX
            end,
            on_blockbreak = function(player, target)
                -- START ID:skill_guard_crush_blockbreak_0 VisualBlock:RawLuaBlock
                AddGauntletHeat(player.CurrentCharacter, 35.0)
                -- END ID:skill_guard_crush_blockbreak_0 VisualBlock:RawLuaBlock
                -- START ID:skill_guard_crush_blockbreak_1 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, GUARD_CRUSH_BREAK_DAMAGE, GUARD_CRUSH_BREAK_STUN, GUARD_CRUSH_KNOCKBACK_PCT)
                -- END ID:skill_guard_crush_blockbreak_1 VisualBlock:ApplyHitForce
                -- START ID:skill_guard_crush_blockbreak_2 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.crush_impact, { pitch = 0.85 })
                -- END ID:skill_guard_crush_blockbreak_2 VisualBlock:PlaySkillSfx
                -- START ID:skill_guard_crush_blockbreak_3 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 120, 35 },
                    preset = "BlockBreak",
                    scale = 1.25,
                    spawn_at_target = true,
                })
                -- END ID:skill_guard_crush_blockbreak_3 VisualBlock:SpawnVFX
                -- START ID:skill_guard_crush_blockbreak_4 VisualBlock:SetHitstop
                SetHitstop(8)
                -- END ID:skill_guard_crush_blockbreak_4 VisualBlock:SetHitstop
                -- START ID:skill_guard_crush_blockbreak_5 VisualBlock:CameraOrPostFX
                TriggerScreenShake(14, 10, 14)
                -- END ID:skill_guard_crush_blockbreak_5 VisualBlock:CameraOrPostFX
            end,
        },
        iron_parry = {
            input_trigger = Keys.KeyLeft,
            animation = "Brawler_Parry",
            damage = 0,
            attack_height = "mid",
            startup_frames = 2,
            active_frames = 12,
            recovery_frames = 12,
            hitbox = { x_offset_pct = 0, y_offset_pct = 0, width_pct = 0, height_pct = 0 },
            hitStun = 0.75,
            cooldown_time = 2.4,
            is_counter = true,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                local f = character.CurrentActionFrame
                -- START ID:skill_iron_parry_custom_0 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_iron_parry_custom_0 VisualBlock:SetPartOffset
                -- START ID:skill_iron_parry_custom_1 VisualBlock:IfCondition
                if f <= 13 then
                    -- START ID:skill_iron_parry_custom_1_then_0 VisualBlock:RawLuaBlock
                    local t = SmoothStep(f / 3.0)
                    -- END ID:skill_iron_parry_custom_1_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_iron_parry_custom_1_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.02, 0.04, -6.0, t)
                    -- END ID:skill_iron_parry_custom_1_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.01, -0.25, -2.0, t)
                    -- END ID:skill_iron_parry_custom_1_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.08, -0.08, -82.0, t)
                    -- END ID:skill_iron_parry_custom_1_then_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_then_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.25, 0.34, 16.0, t)
                    -- END ID:skill_iron_parry_custom_1_then_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_then_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.25, 0.34, -16.0, t)
                    -- END ID:skill_iron_parry_custom_1_then_5 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_iron_parry_custom_1_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 13) / 13.0
                    -- END ID:skill_iron_parry_custom_1_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_iron_parry_custom_1_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.02, 0.04, -6.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_iron_parry_custom_1_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.01, -0.25, -2.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_iron_parry_custom_1_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.08, -0.08, -82.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_iron_parry_custom_1_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.25, 0.34, 16.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_iron_parry_custom_1_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_iron_parry_custom_1_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.25, 0.34, -16.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_iron_parry_custom_1_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_iron_parry_custom_1 VisualBlock:IfCondition
                -- START ID:skill_iron_parry_custom_2 VisualBlock:OnFrameEquals
                if f == 2 then
                    -- START ID:skill_iron_parry_custom_2_0 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.parry_stance)
                    -- END ID:skill_iron_parry_custom_2_0 VisualBlock:PlaySkillSfx
                    -- START ID:skill_iron_parry_custom_2_1 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 185, 65 },
                        lifetime = 0.26,
                        preset = "BlockSpark",
                        scale = 1.15,
                        shader = "brawler_parry_shield",
                        x_offset_pct = 0.03,
                    })
                    -- END ID:skill_iron_parry_custom_2_1 VisualBlock:SpawnVFX
                end
                -- END ID:skill_iron_parry_custom_2 VisualBlock:OnFrameEquals
            end,
            on_counter = function(player, target)
                -- START ID:skill_iron_parry_counter_0 VisualBlock:RawLuaBlock
                AddGauntletHeat(player.CurrentCharacter, 30.0)
                -- END ID:skill_iron_parry_counter_0 VisualBlock:RawLuaBlock
                -- START ID:skill_iron_parry_counter_1 VisualBlock:RawLuaBlock
                player.Health = math.min(player.MAX_HEALTH, player.Health + PARRY_HEAL_AMOUNT)
                -- END ID:skill_iron_parry_counter_1 VisualBlock:RawLuaBlock
                -- START ID:skill_iron_parry_counter_2 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, PARRY_COUNTER_DAMAGE, PARRY_COUNTER_STUN, PARRY_KNOCKBACK_PCT)
                -- END ID:skill_iron_parry_counter_2 VisualBlock:ApplyHitForce
                -- START ID:skill_iron_parry_counter_3 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.parry_counter)
                -- END ID:skill_iron_parry_counter_3 VisualBlock:PlaySkillSfx
                -- START ID:skill_iron_parry_counter_4 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.parry_heal)
                -- END ID:skill_iron_parry_counter_4 VisualBlock:PlaySkillSfx
                -- START ID:skill_iron_parry_counter_5 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 200, 75 },
                    lifetime = 0.24,
                    preset = "Shockwave",
                    scale = 1.25,
                    shader = "brawler_punch_burst",
                    x_offset_pct = 0.05,
                })
                -- END ID:skill_iron_parry_counter_5 VisualBlock:SpawnVFX
                -- START ID:skill_iron_parry_counter_6 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 195, 70 },
                    preset = "CounterFlash",
                    scale = 1.2,
                    spawn_at_target = true,
                })
                -- END ID:skill_iron_parry_counter_6 VisualBlock:SpawnVFX
                -- START ID:skill_iron_parry_counter_7 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 210, 80 },
                    preset = "HealGlow",
                    scale = 1.0,
                })
                -- END ID:skill_iron_parry_counter_7 VisualBlock:SpawnVFX
                -- START ID:skill_iron_parry_counter_8 VisualBlock:SetHitstop
                SetHitstop(7)
                -- END ID:skill_iron_parry_counter_8 VisualBlock:SetHitstop
                -- START ID:skill_iron_parry_counter_9 VisualBlock:CameraOrPostFX
                TriggerImpactFrame(4, 1)
                -- END ID:skill_iron_parry_counter_9 VisualBlock:CameraOrPostFX
                -- START ID:skill_iron_parry_counter_10 VisualBlock:CameraOrPostFX
                TriggerScreenShake(10, 8, 12)
                -- END ID:skill_iron_parry_counter_10 VisualBlock:CameraOrPostFX
            end,
        },
        low_sweep = {
            input_trigger = Keys.KeyBottom,
            animation = "Brawler_Sweep",
            damage = 18,
            attack_height = "low",
            startup_frames = 7,
            active_frames = 4,
            recovery_frames = 12,
            hitbox = { x_offset_pct = 0.7, y_offset_pct = 0.62, width_pct = 1.2, height_pct = 0.32 },
            hitStun = 0.45,
            cooldown_time = 1.1,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                local f = character.CurrentActionFrame
                -- START ID:skill_low_sweep_custom_0 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_low_sweep_custom_0 VisualBlock:SetPartOffset
                -- START ID:skill_low_sweep_custom_1 VisualBlock:IfCondition
                if f <= 6 then
                    -- START ID:skill_low_sweep_custom_1_then_0 VisualBlock:RawLuaBlock
                    local t = f / 6.0
                    -- END ID:skill_low_sweep_custom_1_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_low_sweep_custom_1_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.03, 0.08, 10.0, t)
                    -- END ID:skill_low_sweep_custom_1_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.01, -0.21, -2.0, t)
                    -- END ID:skill_low_sweep_custom_1_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.26, 0.34, 22.0, t)
                    -- END ID:skill_low_sweep_custom_1_then_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_then_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.14, 0.33, 12.0, t)
                    -- END ID:skill_low_sweep_custom_1_then_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_then_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.34, 0.09, -22.0, t)
                    -- END ID:skill_low_sweep_custom_1_then_5 VisualBlock:LerpPartWindow
                elseif f <= 10 then
                    -- START ID:skill_low_sweep_custom_1_elif0_0 VisualBlock:RawLuaBlock
                    local t = (f - 6) / 4.0
                    -- END ID:skill_low_sweep_custom_1_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_low_sweep_custom_1_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.03, 0.08, 10.0, -0.05, 0.10, -14.0, t)
                    -- END ID:skill_low_sweep_custom_1_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.01, -0.21, -2.0, -0.03, -0.19, -8.0, t)
                    -- END ID:skill_low_sweep_custom_1_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.26, 0.34, 22.0, -0.30, 0.34, 28.0, t)
                    -- END ID:skill_low_sweep_custom_1_elif0_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_elif0_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.14, 0.33, 12.0, 0.58, 0.35, -76.0, t)
                    -- END ID:skill_low_sweep_custom_1_elif0_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_elif0_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.09, -22.0, -0.44, 0.07, -10.0, t)
                    -- END ID:skill_low_sweep_custom_1_elif0_5 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_low_sweep_custom_1_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 10) / 13.0
                    -- END ID:skill_low_sweep_custom_1_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_low_sweep_custom_1_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.05, 0.10, -14.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_low_sweep_custom_1_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", -0.03, -0.19, -8.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_low_sweep_custom_1_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.30, 0.34, 28.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_low_sweep_custom_1_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.58, 0.35, -76.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_low_sweep_custom_1_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_low_sweep_custom_1_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.44, 0.07, -10.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_low_sweep_custom_1_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_low_sweep_custom_1 VisualBlock:IfCondition
                -- START ID:skill_low_sweep_custom_2 VisualBlock:OnFrameEquals
                if f == 7 then
                    -- START ID:skill_low_sweep_custom_2_0 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.sweep_swing)
                    -- END ID:skill_low_sweep_custom_2_0 VisualBlock:PlaySkillSfx
                    -- START ID:skill_low_sweep_custom_2_1 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        preset = "Dust",
                        scale = 0.90,
                        x_offset_pct = 0.06,
                    })
                    -- END ID:skill_low_sweep_custom_2_1 VisualBlock:SpawnVFX
                    -- START ID:skill_low_sweep_custom_2_2 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 165, 50 },
                        lifetime = 0.22,
                        preset = "Shockwave",
                        scale = 0.88,
                        shader = "brawler_sweep_arc",
                        x_offset_pct = 0.045,
                        y_offset_pct = 0.055,
                    })
                    -- END ID:skill_low_sweep_custom_2_2 VisualBlock:SpawnVFX
                end
                -- END ID:skill_low_sweep_custom_2 VisualBlock:OnFrameEquals
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_low_sweep_hit_0 VisualBlock:RawLuaBlock
                AddGauntletHeat(player.CurrentCharacter, 16.0)
                -- END ID:skill_low_sweep_hit_0 VisualBlock:RawLuaBlock
                -- START ID:skill_low_sweep_hit_1 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, skill.Damage, skill.HitStun, SWEEP_KNOCKBACK_PCT)
                -- END ID:skill_low_sweep_hit_1 VisualBlock:ApplyHitForce
                -- START ID:skill_low_sweep_hit_2 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.sweep_hit)
                -- END ID:skill_low_sweep_hit_2 VisualBlock:PlaySkillSfx
                -- START ID:skill_low_sweep_hit_3 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 165, 50 },
                    preset = "HitSpark",
                    scale = 0.95,
                    spawn_at_target = true,
                })
                -- END ID:skill_low_sweep_hit_3 VisualBlock:SpawnVFX
                -- START ID:skill_low_sweep_hit_4 VisualBlock:SetHitstop
                SetHitstop(3)
                -- END ID:skill_low_sweep_hit_4 VisualBlock:SetHitstop
                -- START ID:skill_low_sweep_hit_5 VisualBlock:CameraOrPostFX
                TriggerScreenShake(5, 3, 6)
                -- END ID:skill_low_sweep_hit_5 VisualBlock:CameraOrPostFX
            end,
        },
        meteor_dive = {
            input_trigger = Keys.KeyTop + Keys.KeyBottom + Keys.KeyRight,
            animation = "Brawler_Meteor",
            damage = 34,
            attack_height = "overhead",
            startup_frames = 8,
            active_frames = 10,
            recovery_frames = 18,
            is_hyperframes = true,
            hyper_start_frame = 2,
            hyper_frames = 16,
            hitbox = { x_offset_pct = 0.55, y_offset_pct = 0.12, width_pct = 1.45, height_pct = 0.85 },
            hitStun = 0.9,
            cooldown_time = 7.5,
            is_blockbreak = true,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                -- START ID:skill_meteor_dive_custom_0 VisualBlock:RawLuaBlock
                local dir = player.FacingRight and 1 or -1
                -- END ID:skill_meteor_dive_custom_0 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_custom_1 VisualBlock:RawLuaBlock
                local f = character.CurrentActionFrame
                -- END ID:skill_meteor_dive_custom_1 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_custom_2 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_meteor_dive_custom_2 VisualBlock:SetPartOffset
                -- START ID:skill_meteor_dive_custom_3 VisualBlock:IfCondition
                if f <= 7 then
                    -- START ID:skill_meteor_dive_custom_3_then_0 VisualBlock:RawLuaBlock
                    local t = f / 7.0
                    -- END ID:skill_meteor_dive_custom_3_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_3_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.03, -0.02, -14.0, t)
                    -- END ID:skill_meteor_dive_custom_3_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.00, -0.30, -8.0, t)
                    -- END ID:skill_meteor_dive_custom_3_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.14, -0.34, -116.0, t)
                    -- END ID:skill_meteor_dive_custom_3_then_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_then_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.22, 0.29, 28.0, t)
                    -- END ID:skill_meteor_dive_custom_3_then_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_then_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.18, 0.25, -36.0, t)
                    -- END ID:skill_meteor_dive_custom_3_then_5 VisualBlock:LerpPartWindow
                elseif f <= 17 then
                    -- START ID:skill_meteor_dive_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    local t = (f - 7) / 10.0
                    -- END ID:skill_meteor_dive_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.03, -0.02, -14.0, 0.07, 0.07, 28.0, t)
                    -- END ID:skill_meteor_dive_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.00, -0.30, -8.0, 0.10, -0.22, 12.0, t)
                    -- END ID:skill_meteor_dive_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.14, -0.34, -116.0, 0.44, 0.26, 16.0, t)
                    -- END ID:skill_meteor_dive_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.29, 28.0, -0.30, 0.32, 34.0, t)
                    -- END ID:skill_meteor_dive_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_elif0_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.18, 0.25, -36.0, 0.24, 0.32, -26.0, t)
                    -- END ID:skill_meteor_dive_custom_3_elif0_5 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_meteor_dive_custom_3_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 17) / 19.0
                    -- END ID:skill_meteor_dive_custom_3_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_3_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.07, 0.07, 28.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_meteor_dive_custom_3_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.10, -0.22, 12.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_meteor_dive_custom_3_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", 0.44, 0.26, 16.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_meteor_dive_custom_3_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.30, 0.32, 34.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_meteor_dive_custom_3_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_meteor_dive_custom_3_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.24, 0.32, -26.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_meteor_dive_custom_3_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_meteor_dive_custom_3 VisualBlock:IfCondition
                -- START ID:skill_meteor_dive_custom_4 VisualBlock:IfCondition
                if f == 1 then
                    -- START ID:skill_meteor_dive_custom_4_then_0 VisualBlock:SetCustomData
                    character.CustomData["meteor_landed"] = 0
                    -- END ID:skill_meteor_dive_custom_4_then_0 VisualBlock:SetCustomData
                    -- START ID:skill_meteor_dive_custom_4_then_1 VisualBlock:RawLuaBlock
                    player.IsGrounded = false
                    -- END ID:skill_meteor_dive_custom_4_then_1 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_4_then_2 VisualBlock:RawLuaBlock
                    player:SetVelocityPct(dir * 0.28, METEOR_LEAP_VEL_Y_PCT)
                    -- END ID:skill_meteor_dive_custom_4_then_2 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_4_then_3 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.meteor_leap)
                    -- END ID:skill_meteor_dive_custom_4_then_3 VisualBlock:PlaySkillSfx
                    -- START ID:skill_meteor_dive_custom_4_then_4 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        preset = "Dust",
                        scale = 1.1,
                    })
                    -- END ID:skill_meteor_dive_custom_4_then_4 VisualBlock:SpawnVFX
                elseif f == 8 then
                    -- START ID:skill_meteor_dive_custom_4_elif0_0 VisualBlock:RawLuaBlock
                    player:SetVelocityPct(dir * METEOR_DIVE_VEL_X_PCT, METEOR_DIVE_VEL_Y_PCT)
                    -- END ID:skill_meteor_dive_custom_4_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_meteor_dive_custom_4_elif0_1 VisualBlock:SpawnAfterimage
                    character:SpawnAfterimage(255, 110, 35)
                    -- END ID:skill_meteor_dive_custom_4_elif0_1 VisualBlock:SpawnAfterimage
                    -- START ID:skill_meteor_dive_custom_4_elif0_2 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 145, 40 },
                        lifetime = 0.20,
                        preset = "Shockwave",
                        rotation = 55,
                        scale = 1.15,
                        shader = "brawler_punch_burst",
                        x_offset_pct = 0.04,
                        y_offset_pct = 0.02,
                    })
                    -- END ID:skill_meteor_dive_custom_4_elif0_2 VisualBlock:SpawnVFX
                elseif f >= 9 and f <= 18 and(character.CustomData["meteor_landed"] or 0) == 0 then
                    -- START ID:skill_meteor_dive_custom_4_elif1_0 VisualBlock:SpawnAfterimage
                    character:SpawnAfterimage(255, 130, 40)
                    -- END ID:skill_meteor_dive_custom_4_elif1_0 VisualBlock:SpawnAfterimage
                    -- START ID:skill_meteor_dive_custom_4_elif1_1 VisualBlock:IfCondition
                    if player.IsGrounded or f == 17 then
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_0 VisualBlock:SetCustomData
                        character.CustomData["meteor_landed"] = 1
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_0 VisualBlock:SetCustomData
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_1 VisualBlock:RawLuaBlock
                        player:SetVelocityPct(0, 0)
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_1 VisualBlock:RawLuaBlock
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_2 VisualBlock:PlaySkillSfx
                        PlaySkillSfx(player, SFX.meteor_slam, { duck_frames = 14, duck_recovery = 0.60, duck_world = 0.05 })
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_2 VisualBlock:PlaySkillSfx
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_3 VisualBlock:CameraOrPostFX
                        TriggerScreenShake(14, 18, 16)
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_3 VisualBlock:CameraOrPostFX
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_4 VisualBlock:SpawnVFX
                        SpawnVFX(player, {
                            color = {255, 135, 35 },
                            preset = "Explosion",
                            scale = 1.35,
                            x_offset_pct = 0.04,
                            y_offset_pct = 0.06,
                        })
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_4 VisualBlock:SpawnVFX
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_5 VisualBlock:SpawnVFX
                        SpawnVFX(player, {
                            color = {255, 160, 45 },
                            lifetime = 0.34,
                            preset = "Shockwave",
                            scale = 1.25,
                            shader = "brawler_meteor_impact",
                            x_offset_pct = 0.045,
                            y_offset_pct = 0.05,
                        })
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_5 VisualBlock:SpawnVFX
                        -- START ID:skill_meteor_dive_custom_4_elif1_1_then_6 VisualBlock:SpawnVFX
                        SpawnVFX(player, {
                            preset = "Dust",
                            scale = 1.4,
                        })
                        -- END ID:skill_meteor_dive_custom_4_elif1_1_then_6 VisualBlock:SpawnVFX
                    end
                    -- END ID:skill_meteor_dive_custom_4_elif1_1 VisualBlock:IfCondition
                end
                -- END ID:skill_meteor_dive_custom_4 VisualBlock:IfCondition
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_meteor_dive_hit_0 VisualBlock:RawLuaBlock
                local ch = player.CurrentCharacter
                -- END ID:skill_meteor_dive_hit_0 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_hit_1 VisualBlock:RawLuaBlock
                AddGauntletHeat(ch, 30.0)
                -- END ID:skill_meteor_dive_hit_1 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_hit_2 VisualBlock:RawLuaBlock
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                -- END ID:skill_meteor_dive_hit_2 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_hit_3 VisualBlock:RawLuaBlock
                local hot = heat >= OVERDRIVE_THRESHOLD
                -- END ID:skill_meteor_dive_hit_3 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_hit_4 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, dmg, skill.HitStun, METEOR_BREAK_KNOCKBACK_PCT)
                -- END ID:skill_meteor_dive_hit_4 VisualBlock:ApplyHitForce
                -- START ID:skill_meteor_dive_hit_5 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.meteor_hit, { pitch = hot and 0.80 or 0.86, volume = hot and 1.00 or 0.94 })
                -- END ID:skill_meteor_dive_hit_5 VisualBlock:PlaySkillSfx
                -- START ID:skill_meteor_dive_hit_6 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 145, 35 },
                    preset = "HeavyHitSpark",
                    scale = hot and 1.45 or 1.35,
                    spawn_at_target = true,
                })
                -- END ID:skill_meteor_dive_hit_6 VisualBlock:SpawnVFX
                -- START ID:skill_meteor_dive_hit_7 VisualBlock:SetHitstop
                SetHitstop(hot and 9 or 8)
                -- END ID:skill_meteor_dive_hit_7 VisualBlock:SetHitstop
                -- START ID:skill_meteor_dive_hit_8 VisualBlock:CameraOrPostFX
                TriggerImpactFrame(5, 1)
                -- END ID:skill_meteor_dive_hit_8 VisualBlock:CameraOrPostFX
                -- START ID:skill_meteor_dive_hit_9 VisualBlock:CameraOrPostFX
                TriggerScreenShake(14, 18, 16)
                -- END ID:skill_meteor_dive_hit_9 VisualBlock:CameraOrPostFX
            end,
            on_blockbreak = function(player, target)
                -- START ID:skill_meteor_dive_blockbreak_0 VisualBlock:RawLuaBlock
                AddGauntletHeat(player.CurrentCharacter, 40.0)
                -- END ID:skill_meteor_dive_blockbreak_0 VisualBlock:RawLuaBlock
                -- START ID:skill_meteor_dive_blockbreak_1 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, METEOR_BREAK_DAMAGE, METEOR_BREAK_STUN, METEOR_BREAK_KNOCKBACK_PCT)
                -- END ID:skill_meteor_dive_blockbreak_1 VisualBlock:ApplyHitForce
                -- START ID:skill_meteor_dive_blockbreak_2 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.meteor_slam, { pitch = 0.82 })
                -- END ID:skill_meteor_dive_blockbreak_2 VisualBlock:PlaySkillSfx
                -- START ID:skill_meteor_dive_blockbreak_3 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 110, 30 },
                    preset = "BlockBreak",
                    scale = 1.40,
                    spawn_at_target = true,
                })
                -- END ID:skill_meteor_dive_blockbreak_3 VisualBlock:SpawnVFX
                -- START ID:skill_meteor_dive_blockbreak_4 VisualBlock:SetHitstop
                SetHitstop(10)
                -- END ID:skill_meteor_dive_blockbreak_4 VisualBlock:SetHitstop
                -- START ID:skill_meteor_dive_blockbreak_5 VisualBlock:CameraOrPostFX
                TriggerImpactFrame(6, 2)
                -- END ID:skill_meteor_dive_blockbreak_5 VisualBlock:CameraOrPostFX
                -- START ID:skill_meteor_dive_blockbreak_6 VisualBlock:CameraOrPostFX
                TriggerScreenShake(16, 20, 18)
                -- END ID:skill_meteor_dive_blockbreak_6 VisualBlock:CameraOrPostFX
            end,
        },
        plasma_shot = {
            input_trigger = Keys.KeyRight,
            animation = "Brawler_Blast",
            damage = 0,
            attack_height = "mid",
            startup_frames = 7,
            active_frames = 4,
            recovery_frames = 11,
            hitStun = 0.35,
            cooldown_time = 1.4,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                local f = character.CurrentActionFrame
                -- START ID:skill_plasma_shot_custom_0 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_plasma_shot_custom_0 VisualBlock:SetPartOffset
                -- START ID:skill_plasma_shot_custom_1 VisualBlock:IfCondition
                if f <= 6 then
                    -- START ID:skill_plasma_shot_custom_1_then_0 VisualBlock:RawLuaBlock
                    local t = f / 6.0
                    -- END ID:skill_plasma_shot_custom_1_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_1_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.04, 0.03, -8.0, t)
                    -- END ID:skill_plasma_shot_custom_1_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.02, -0.27, -4.0, t)
                    -- END ID:skill_plasma_shot_custom_1_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.26, -0.02, -62.0, t)
                    -- END ID:skill_plasma_shot_custom_1_then_3 VisualBlock:LerpPartWindow
                elseif f <= 10 then
                    -- START ID:skill_plasma_shot_custom_1_elif0_0 VisualBlock:RawLuaBlock
                    local t = (f - 6) / 4.0
                    -- END ID:skill_plasma_shot_custom_1_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_1_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.04, 0.03, -8.0, 0.06, 0.03, 18.0, t)
                    -- END ID:skill_plasma_shot_custom_1_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.02, -0.27, -4.0, 0.09, -0.26, 4.0, t)
                    -- END ID:skill_plasma_shot_custom_1_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.26, -0.02, -62.0, 0.26, 0.02, -45.0, t)
                    -- END ID:skill_plasma_shot_custom_1_elif0_3 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_plasma_shot_custom_1_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 10) / 12.0
                    -- END ID:skill_plasma_shot_custom_1_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_1_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.06, 0.03, 18.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_plasma_shot_custom_1_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.09, -0.26, 4.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_plasma_shot_custom_1_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_plasma_shot_custom_1_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", 0.26, 0.02, -45.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_plasma_shot_custom_1_else_3 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_plasma_shot_custom_1 VisualBlock:IfCondition
                -- START ID:skill_plasma_shot_custom_2 VisualBlock:OnFrameEquals
                if f == 7 then
                    -- START ID:skill_plasma_shot_custom_2_0 VisualBlock:RawLuaBlock
                    local heat = character.CustomData["heat"] or 0.0
                    -- END ID:skill_plasma_shot_custom_2_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_2_1 VisualBlock:RawLuaBlock
                    local isOverdrive = heat >= OVERDRIVE_THRESHOLD
                    -- END ID:skill_plasma_shot_custom_2_1 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_2_2 VisualBlock:IfCondition
                    if isOverdrive then
                        -- START ID:skill_plasma_shot_custom_2_2_then_0 VisualBlock:PlaySkillSfx
                        PlaySkillSfx(player, SFX.blast_overdrive)
                        -- END ID:skill_plasma_shot_custom_2_2_then_0 VisualBlock:PlaySkillSfx
                        -- START ID:skill_plasma_shot_custom_2_2_then_1 VisualBlock:SpawnVFX
                        SpawnVFX(player, {
                            color = {255, 130, 35 },
                            lifetime = 0.22,
                            preset = "Shockwave",
                            scale = 1.05,
                            shader = "brawler_punch_burst",
                            x_offset_pct = 0.06,
                        })
                        -- END ID:skill_plasma_shot_custom_2_2_then_1 VisualBlock:SpawnVFX
                        -- START ID:skill_plasma_shot_custom_2_2_then_2 VisualBlock:CameraOrPostFX
                        TriggerScreenShake(5, 3, 6)
                        -- END ID:skill_plasma_shot_custom_2_2_then_2 VisualBlock:CameraOrPostFX
                    else
                        -- START ID:skill_plasma_shot_custom_2_2_else_0 VisualBlock:PlaySkillSfx
                        PlaySkillSfx(player, SFX.blast_fire)
                        -- END ID:skill_plasma_shot_custom_2_2_else_0 VisualBlock:PlaySkillSfx
                        -- START ID:skill_plasma_shot_custom_2_2_else_1 VisualBlock:SpawnVFX
                        SpawnVFX(player, {
                            color = {255, 155, 45 },
                            lifetime = 0.18,
                            preset = "HitSpark",
                            scale = 0.90,
                            shader = "brawler_punch_burst",
                            x_offset_pct = 0.06,
                        })
                        -- END ID:skill_plasma_shot_custom_2_2_else_1 VisualBlock:SpawnVFX
                    end
                    -- END ID:skill_plasma_shot_custom_2_2 VisualBlock:IfCondition
                    -- START ID:skill_plasma_shot_custom_2_3 VisualBlock:RawLuaBlock
                    local projDmg = isOverdrive and 18 or 14
                    -- END ID:skill_plasma_shot_custom_2_3 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_2_4 VisualBlock:RawLuaBlock
                    local projKb  = isOverdrive and 0.22 or 0.16
                    -- END ID:skill_plasma_shot_custom_2_4 VisualBlock:RawLuaBlock
                    -- START ID:skill_plasma_shot_custom_2_5 VisualBlock:SpawnProjectile
                    CreateProjectile(player, {
                        color = isOverdrive and {255, 105, 30 }or {255, 140, 40 },
                        damage = projDmg,
                        height_pct = isOverdrive and 0.078 or 0.062,
                        hitStun = isOverdrive and 0.40 or 0.34,
                        knockback_pct = projKb,
                        lifetime = 2.0,
                        scroll_speed = isOverdrive and 2.2 or 1.4,
                        shader = "brawler_kinetic_orb",
                        speed_x_pct = isOverdrive and 0.62 or 0.52,
                        width_pct = isOverdrive and 0.062 or 0.048,
                        x_offset_pct = 0.06,
                        y_offset_pct = -0.01,
                        on_hit = function(player, target, proj)
                            -- START ID:skill_plasma_shot_custom_2_5_onhit_0 VisualBlock:RawLuaBlock
                            AddGauntletHeat(player.CurrentCharacter, 15.0)
                            -- END ID:skill_plasma_shot_custom_2_5_onhit_0 VisualBlock:RawLuaBlock
                            -- START ID:skill_plasma_shot_custom_2_5_onhit_1 VisualBlock:ApplyHitForce
                            ApplyHitForce(player, target, projDmg, isOverdrive and 0.40 or 0.34, projKb)
                            -- END ID:skill_plasma_shot_custom_2_5_onhit_1 VisualBlock:ApplyHitForce
                            -- START ID:skill_plasma_shot_custom_2_5_onhit_2 VisualBlock:PlaySkillSfx
                            PlaySkillSfx(player, SFX.blast_hit, { pitch = isOverdrive and 0.92 or 1.00 })
                            -- END ID:skill_plasma_shot_custom_2_5_onhit_2 VisualBlock:PlaySkillSfx
                            -- START ID:skill_plasma_shot_custom_2_5_onhit_3 VisualBlock:SpawnVFX
                            SpawnVFX(player, {
                                color = isOverdrive and {255, 110, 30 }or {255, 145, 40 },
                                preset = "Explosion",
                                scale = isOverdrive and 1.05 or 0.85,
                                spawn_at_target = true,
                            })
                            -- END ID:skill_plasma_shot_custom_2_5_onhit_3 VisualBlock:SpawnVFX
                            -- START ID:skill_plasma_shot_custom_2_5_onhit_4 VisualBlock:SetHitstop
                            SetHitstop(isOverdrive and 4 or 3)
                            -- END ID:skill_plasma_shot_custom_2_5_onhit_4 VisualBlock:SetHitstop
                        end,
                    })
                    -- END ID:skill_plasma_shot_custom_2_5 VisualBlock:SpawnProjectile
                end
                -- END ID:skill_plasma_shot_custom_2 VisualBlock:OnFrameEquals
            end,
        },
        quick_jab = {
            input_trigger = Keys.KeyTop,
            animation = "Brawler_Jab",
            damage = 10,
            attack_height = "mid",
            startup_frames = 3,
            active_frames = 3,
            recovery_frames = 6,
            hitbox = { x_offset_pct = 0.65, y_offset_pct = 0.34, width_pct = 1.05, height_pct = 0.34 },
            hitStun = 0.24,
            cooldown_time = 0.34,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                local f = character.CurrentActionFrame
                -- START ID:skill_quick_jab_custom_0 VisualBlock:RawLuaBlock
                local dir = player.FacingRight and 1 or -1
                -- END ID:skill_quick_jab_custom_0 VisualBlock:RawLuaBlock
                -- START ID:skill_quick_jab_custom_1 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_quick_jab_custom_1 VisualBlock:SetPartOffset
                -- START ID:skill_quick_jab_custom_2 VisualBlock:IfCondition
                if f <= 2 then
                    -- START ID:skill_quick_jab_custom_2_then_0 VisualBlock:RawLuaBlock
                    local t = f / 2.0
                    -- END ID:skill_quick_jab_custom_2_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_quick_jab_custom_2_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, -0.03, 0.02, -4.0, t)
                    -- END ID:skill_quick_jab_custom_2_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.02, -0.27, -4.0, t)
                    -- END ID:skill_quick_jab_custom_2_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.28, 0.00, -36.0, t)
                    -- END ID:skill_quick_jab_custom_2_then_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_then_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.25, 0.34, 18.0, t)
                    -- END ID:skill_quick_jab_custom_2_then_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_then_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.24, 0.34, -14.0, t)
                    -- END ID:skill_quick_jab_custom_2_then_5 VisualBlock:LerpPartWindow
                elseif f <= 5 then
                    -- START ID:skill_quick_jab_custom_2_elif0_0 VisualBlock:RawLuaBlock
                    local t = (f - 2) / 3.0
                    -- END ID:skill_quick_jab_custom_2_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_quick_jab_custom_2_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", -0.03, 0.02, -4.0, 0.06, 0.02, 16.0, t)
                    -- END ID:skill_quick_jab_custom_2_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.02, -0.27, -4.0, 0.09, -0.26, 4.0, t)
                    -- END ID:skill_quick_jab_custom_2_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.28, 0.00, -36.0, -0.46, 0.06, -12.0, t)
                    -- END ID:skill_quick_jab_custom_2_elif0_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_elif0_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.25, 0.34, 18.0, -0.30, 0.34, 24.0, t)
                    -- END ID:skill_quick_jab_custom_2_elif0_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_elif0_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.24, 0.34, -14.0, 0.28, 0.34, -20.0, t)
                    -- END ID:skill_quick_jab_custom_2_elif0_5 VisualBlock:LerpPartWindow
                else
                    -- START ID:skill_quick_jab_custom_2_else_0 VisualBlock:RawLuaBlock
                    local t = (f - 5) / 7.0
                    -- END ID:skill_quick_jab_custom_2_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_quick_jab_custom_2_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.06, 0.02, 16.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_quick_jab_custom_2_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.09, -0.26, 4.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_quick_jab_custom_2_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.46, 0.06, -12.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_quick_jab_custom_2_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.30, 0.34, 24.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_quick_jab_custom_2_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_quick_jab_custom_2_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.28, 0.34, -20.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_quick_jab_custom_2_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_quick_jab_custom_2 VisualBlock:IfCondition
                -- START ID:skill_quick_jab_custom_3 VisualBlock:IfCondition
                if f >= 2 and f <= 4 and player.IsGrounded then
                    -- START ID:skill_quick_jab_custom_3_then_0 VisualBlock:Translate
                    player:Translate(dir * character.WalkSpeed * JAB_LUNGE_SPEED_MULT * dt, 0)
                    -- END ID:skill_quick_jab_custom_3_then_0 VisualBlock:Translate
                end
                -- END ID:skill_quick_jab_custom_3 VisualBlock:IfCondition
                -- START ID:skill_quick_jab_custom_4 VisualBlock:OnFrameEquals
                if f == 3 then
                    -- START ID:skill_quick_jab_custom_4_0 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.jab_swing)
                    -- END ID:skill_quick_jab_custom_4_0 VisualBlock:PlaySkillSfx
                    -- START ID:skill_quick_jab_custom_4_1 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 175, 55 },
                        lifetime = 0.16,
                        preset = "HitSpark",
                        scale = 0.78,
                        shader = "brawler_punch_burst",
                        x_offset_pct = 0.055,
                        y_offset_pct = 0.0,
                    })
                    -- END ID:skill_quick_jab_custom_4_1 VisualBlock:SpawnVFX
                end
                -- END ID:skill_quick_jab_custom_4 VisualBlock:OnFrameEquals
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_quick_jab_hit_0 VisualBlock:RawLuaBlock
                AddGauntletHeat(player.CurrentCharacter, 12.0)
                -- END ID:skill_quick_jab_hit_0 VisualBlock:RawLuaBlock
                -- START ID:skill_quick_jab_hit_1 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, skill.Damage, skill.HitStun, JAB_KNOCKBACK_PCT)
                -- END ID:skill_quick_jab_hit_1 VisualBlock:ApplyHitForce
                -- START ID:skill_quick_jab_hit_2 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.jab_hit)
                -- END ID:skill_quick_jab_hit_2 VisualBlock:PlaySkillSfx
                -- START ID:skill_quick_jab_hit_3 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 175, 55 },
                    preset = "HitSpark",
                    scale = 0.80,
                    spawn_at_target = true,
                })
                -- END ID:skill_quick_jab_hit_3 VisualBlock:SpawnVFX
                -- START ID:skill_quick_jab_hit_4 VisualBlock:SetHitstop
                SetHitstop(2)
                -- END ID:skill_quick_jab_hit_4 VisualBlock:SetHitstop
                -- START ID:skill_quick_jab_hit_5 VisualBlock:CameraOrPostFX
                TriggerScreenShake(3, 2, 4)
                -- END ID:skill_quick_jab_hit_5 VisualBlock:CameraOrPostFX
            end,
        },
        rising_uppercut = {
            input_trigger = Keys.KeyTop + Keys.KeyRight,
            animation = "Brawler_Uppercut",
            damage = 21,
            attack_height = "overhead",
            startup_frames = 5,
            active_frames = 8,
            recovery_frames = 14,
            hitbox = { x_offset_pct = 0.6, y_offset_pct = -0.35, width_pct = 1, height_pct = 1.05 },
            hitStun = 0.85,
            cooldown_time = 2.8,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                -- START ID:skill_rising_uppercut_custom_0 VisualBlock:RawLuaBlock
                local dir = player.FacingRight and 1 or -1
                -- END ID:skill_rising_uppercut_custom_0 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_custom_1 VisualBlock:RawLuaBlock
                local frame = character.CurrentActionFrame
                -- END ID:skill_rising_uppercut_custom_1 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_custom_2 VisualBlock:SetPartOffset
                character:SetPartOffset("right_gauntlet", 0.34, 0.06, -45.0)
                -- END ID:skill_rising_uppercut_custom_2 VisualBlock:SetPartOffset
                -- START ID:skill_rising_uppercut_custom_3 VisualBlock:IfCondition
                if frame <= 4 then
                    -- START ID:skill_rising_uppercut_custom_3_then_0 VisualBlock:RawLuaBlock
                    local t = frame / 4.0
                    -- END ID:skill_rising_uppercut_custom_3_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_rising_uppercut_custom_3_then_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.00, 0.02, 6.0, 0.02, 0.07, 16.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_then_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_then_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.04, -0.27, 0.0, 0.05, -0.22, 2.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_then_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_then_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.34, 0.02, -52.0, -0.24, 0.12, -26.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_then_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_then_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.22, 0.34, 12.0, -0.26, 0.34, 22.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_then_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_then_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.22, 0.34, -12.0, 0.26, 0.34, -22.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_then_5 VisualBlock:LerpPartWindow
                elseif frame <= 13 then
                    -- START ID:skill_rising_uppercut_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    local t = (frame - 4) / 9.0
                    -- END ID:skill_rising_uppercut_custom_3_elif0_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_rising_uppercut_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.02, 0.07, 16.0, 0.03, -0.04, -10.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_elif0_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.05, -0.22, 2.0, 0.05, -0.32, -8.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_elif0_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.24, 0.12, -26.0, -0.36, 0.14, 10.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_elif0_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.26, 0.34, 22.0, -0.20, 0.31, 26.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_elif0_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_elif0_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.26, 0.34, -22.0, 0.16, 0.22, -48.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_elif0_5 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_elif0_6 VisualBlock:IfCondition
                    if frame % 2 == 0 then
                        -- START ID:skill_rising_uppercut_custom_3_elif0_6_then_0 VisualBlock:SpawnAfterimage
                        character:SpawnAfterimage(255, 145, 42)
                        -- END ID:skill_rising_uppercut_custom_3_elif0_6_then_0 VisualBlock:SpawnAfterimage
                    end
                    -- END ID:skill_rising_uppercut_custom_3_elif0_6 VisualBlock:IfCondition
                else
                    -- START ID:skill_rising_uppercut_custom_3_else_0 VisualBlock:RawLuaBlock
                    local t = (frame - 13) / 14.0
                    -- END ID:skill_rising_uppercut_custom_3_else_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_rising_uppercut_custom_3_else_1 VisualBlock:LerpPartWindow
                    LerpPart(character, "body", 0.03, -0.04, -10.0, 0.00, 0.02, 6.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_else_1 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_else_2 VisualBlock:LerpPartWindow
                    LerpPart(character, "head", 0.05, -0.32, -8.0, 0.04, -0.27, 0.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_else_2 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_else_3 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_gauntlet", -0.36, 0.14, 10.0, -0.34, 0.02, -52.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_else_3 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_else_4 VisualBlock:LerpPartWindow
                    LerpPart(character, "left_leg", -0.20, 0.31, 26.0, -0.22, 0.34, 12.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_else_4 VisualBlock:LerpPartWindow
                    -- START ID:skill_rising_uppercut_custom_3_else_5 VisualBlock:LerpPartWindow
                    LerpPart(character, "right_leg", 0.16, 0.22, -48.0, 0.22, 0.34, -12.0, t)
                    -- END ID:skill_rising_uppercut_custom_3_else_5 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_rising_uppercut_custom_3 VisualBlock:IfCondition
                -- START ID:skill_rising_uppercut_custom_4 VisualBlock:IfCondition
                if frame == UPPERCUT_LAUNCH_FRAME then
                    -- START ID:skill_rising_uppercut_custom_4_then_0 VisualBlock:RawLuaBlock
                    player.IsGrounded = false
                    -- END ID:skill_rising_uppercut_custom_4_then_0 VisualBlock:RawLuaBlock
                    -- START ID:skill_rising_uppercut_custom_4_then_1 VisualBlock:SetVelocity
                    player:SetVelocity(dir * character.WalkSpeed * UPPERCUT_SELF_SPEED_X_MULT, character.JumpForce * UPPERCUT_SELF_JUMP_Y_MULT)
                    -- END ID:skill_rising_uppercut_custom_4_then_1 VisualBlock:SetVelocity
                    -- START ID:skill_rising_uppercut_custom_4_then_2 VisualBlock:SpawnAfterimage
                    character:SpawnAfterimage(255, 140, 40)
                    -- END ID:skill_rising_uppercut_custom_4_then_2 VisualBlock:SpawnAfterimage
                    -- START ID:skill_rising_uppercut_custom_4_then_3 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.uppercut_launch)
                    -- END ID:skill_rising_uppercut_custom_4_then_3 VisualBlock:PlaySkillSfx
                    -- START ID:skill_rising_uppercut_custom_4_then_4 VisualBlock:SpawnVFX
                    SpawnVFX(player, {
                        color = {255, 165, 45 },
                        lifetime = 0.26,
                        preset = "SlashArc",
                        scale = 0.95,
                        shader = "brawler_uppercut_arc",
                        x_offset_pct = 0.04,
                        y_offset_pct = -0.06,
                    })
                    -- END ID:skill_rising_uppercut_custom_4_then_4 VisualBlock:SpawnVFX
                end
                -- END ID:skill_rising_uppercut_custom_4 VisualBlock:IfCondition
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_rising_uppercut_hit_0 VisualBlock:RawLuaBlock
                local ch = player.CurrentCharacter
                -- END ID:skill_rising_uppercut_hit_0 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_hit_1 VisualBlock:RawLuaBlock
                AddGauntletHeat(ch, 20.0)
                -- END ID:skill_rising_uppercut_hit_1 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_hit_2 VisualBlock:RawLuaBlock
                local dmg, heat = GetHeatBonusDamage(ch, skill.Damage)
                -- END ID:skill_rising_uppercut_hit_2 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_hit_3 VisualBlock:RawLuaBlock
                local hot = heat >= OVERDRIVE_THRESHOLD
                -- END ID:skill_rising_uppercut_hit_3 VisualBlock:RawLuaBlock
                -- START ID:skill_rising_uppercut_hit_4 VisualBlock:ApplyLaunchForce
                ApplyLaunchForce(player, target, dmg, skill.HitStun, UPPERCUT_TARGET_LAUNCH_X, UPPERCUT_TARGET_LAUNCH_Y)
                -- END ID:skill_rising_uppercut_hit_4 VisualBlock:ApplyLaunchForce
                -- START ID:skill_rising_uppercut_hit_5 VisualBlock:PlaySkillSfx
                PlaySkillSfx(player, SFX.uppercut_hit, { pitch = hot and 0.92 or 1.02 })
                -- END ID:skill_rising_uppercut_hit_5 VisualBlock:PlaySkillSfx
                -- START ID:skill_rising_uppercut_hit_6 VisualBlock:SpawnVFX
                SpawnVFX(player, {
                    color = {255, 175, 50 },
                    preset = "HeavyHitSpark",
                    scale = hot and 1.30 or 1.15,
                    spawn_at_target = true,
                })
                -- END ID:skill_rising_uppercut_hit_6 VisualBlock:SpawnVFX
                -- START ID:skill_rising_uppercut_hit_7 VisualBlock:SetHitstop
                SetHitstop(hot and 7 or 6)
                -- END ID:skill_rising_uppercut_hit_7 VisualBlock:SetHitstop
                -- START ID:skill_rising_uppercut_hit_8 VisualBlock:CameraOrPostFX
                TriggerScreenShake(8, 12, 10)
                -- END ID:skill_rising_uppercut_hit_8 VisualBlock:CameraOrPostFX
            end,
        },
    },
}

return Character
