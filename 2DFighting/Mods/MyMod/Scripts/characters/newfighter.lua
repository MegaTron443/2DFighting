local LUNGE_SPEED = 240

local SFX = {
    slash_hit = { sound = "blade_thrust", pitch = 1, volume = 0.85, pitch_jitter = 0.04, volume_jitter = 0.05 },
}

local Character = {
    name = "NewFighter",
    description = "Custom fighter created with 2DFighting Character Studio.",

    physics = {
        width_pct = 0.05,
        height_pct = 0.2,
        walk_speed_pct = 0.26,
        jump_force_pct = -0.66,
        gravity_pct = 1.4,
        friction = 0.85,
    },

    rendering = {
        draw_offset_x_pct = 0,
        draw_offset_y_pct = 0,
        frame_width = 128,
        frame_height = 128,
        body_color = { 90, 175, 255 },
        parts = {
            body = {
                z_order = 2,
                x_offset_pct = 0,
                y_offset_pct = 0.02,
                width_pct = 0.65,
                height_pct = 0.45,
                rotation = 0,
                color = { 80, 165, 250 },
            },
            head = {
                z_order = 3,
                x_offset_pct = 0.02,
                y_offset_pct = -0.27,
                width_pct = 0.36,
                height_pct = 0.22,
                rotation = 0,
                color = { 220, 235, 255 },
            },
            weapon = {
                z_order = 4,
                x_offset_pct = 0.36,
                y_offset_pct = -0.02,
                width_pct = 0.55,
                height_pct = 0.14,
                rotation = -18,
                is_socket = true,
                color = { 255, 190, 80 },
            },
        },
    },

    animations = {
        idle = {
            start_frame = 0,
            frame_count = 1,
            speed = 6,
        },
        quick_slash = {
            keyframes = {
                { frame = 0, duration = 4, afterimage = false, weapon_x = -0.15, weapon_y = -0.12, weapon_angle = -55 },
                { frame = 0, duration = 4, afterimage = true, weapon_x = 0.48, weapon_y = 0, weapon_angle = 12 },
                { frame = 0, duration = 6, afterimage = false, weapon_x = 0.25, weapon_y = 0.02, weapon_angle = -10 },
            },
        },
    },

    skills = {
        quick_slash = {
            input_trigger = Keys.KeyRight,
            animation = "quick_slash",
            damage = 12,
            attack_height = "mid",
            startup_frames = 4,
            active_frames = 4,
            recovery_frames = 6,
            hitbox = { x_offset_pct = 0.8223, y_offset_pct = 0.0104, width_pct = 2.458, height_pct = 0.7063 },
            hitStun = 0.28,
            cooldown_time = 0.45,
            is_customlogic = true,
            on_customlogic = function(player, character, dt)
                local f = character.CurrentActionFrame
                -- START ID:skill_quick_slash_custom_0 VisualBlock:OnFrameRange
                if f >= 0 and f <= 4 then
                    -- START ID:skill_quick_slash_custom_0_0 VisualBlock:LerpPartWindow
                    LerpPart(character, "weapon", 0.20, -0.12, -55, 0.52, 0.0, 18, f / 4.0)
                    -- END ID:skill_quick_slash_custom_0_0 VisualBlock:LerpPartWindow
                end
                -- END ID:skill_quick_slash_custom_0 VisualBlock:OnFrameRange
                -- START ID:skill_quick_slash_custom_1 VisualBlock:OnFrameEquals
                if f == 4 then
                    -- START ID:skill_quick_slash_custom_1_0 VisualBlock:SetVelocity
                    player:SetVelocity(LUNGE_SPEED, 0)
                    -- END ID:skill_quick_slash_custom_1_0 VisualBlock:SetVelocity
                    -- START ID:skill_quick_slash_custom_1_1 VisualBlock:PlaySkillSfx
                    PlaySkillSfx(player, SFX.slash_hit)
                    -- END ID:skill_quick_slash_custom_1_1 VisualBlock:PlaySkillSfx
                end
                -- END ID:skill_quick_slash_custom_1 VisualBlock:OnFrameEquals
            end,
            on_hit = function(player, target, skill)
                -- START ID:skill_quick_slash_hit_0 VisualBlock:ApplyHitForce
                ApplyHitForce(player, target, 12, 0.28, 0.14)
                -- END ID:skill_quick_slash_hit_0 VisualBlock:ApplyHitForce
                -- START ID:skill_quick_slash_hit_1 VisualBlock:SetHitstop
                SetHitstop(3)
                -- END ID:skill_quick_slash_hit_1 VisualBlock:SetHitstop
            end,
        },
    },
}

return Character
