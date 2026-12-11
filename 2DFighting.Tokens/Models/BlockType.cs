namespace TwoDFighting.Tokens;

/// <summary>
/// Strictly typed imperative block categories for the Bidirectional Character IR.
/// </summary>
public enum BlockType
{
    // Flow / Gating
    OnFrameEquals,
    OnFrameRange,
    IfCondition,
    ForLoop,

    // Animation & Parts
    LerpPartWindow,
    SetPartOffset,
    SetPartVisible,
    SetShaderUniform,
    SpawnAfterimage,

    // Physics & State
    SetVelocity,
    Translate,
    TeleportClean,
    SetCustomData,

    // Combat & Spawns
    ApplyHitForce,
    ApplyLaunchForce,
    SetHitbox,
    SetHitstop,
    SpawnProjectile,
    SpawnVFX,
    PlaySkillSfx,
    CameraOrPostFX,

    // Escape Hatch
    RawLuaBlock
}
