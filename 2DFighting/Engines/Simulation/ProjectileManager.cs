using System;
using System.Collections.Generic;
using MoonSharp.Interpreter;
using Raylib_cs;

public class ProjectileManager
{
    private const int CounterProjectileHealAmount = 10;
    private const float ProjectileBlockKnockbackFactor = 0.65f;

    private readonly VFXManager? _vfx;

    public List<Projectile> ActiveProjectiles { get; } = new();

    public ProjectileManager(VFXManager? vfx = null)
    {
        _vfx = vfx;
    }

    public void Spawn(Projectile p) => ActiveProjectiles.Add(p);

    public void Clear() => ActiveProjectiles.Clear();

    public List<Projectile> CaptureSnapshot()
    {
        var copy = new List<Projectile>(ActiveProjectiles.Count);
        for (int i = 0; i < ActiveProjectiles.Count; i++)
            copy.Add(ActiveProjectiles[i].CloneForSnapshot());
        return copy;
    }

    public void RestoreSnapshot(List<Projectile> snapshot)
    {
        ActiveProjectiles.Clear();
        for (int i = 0; i < snapshot.Count; i++)
            ActiveProjectiles.Add(snapshot[i].CloneForSnapshot());
    }

    public void Update(float dt, MatchManager matchManager, SoundHandler? soundHandler = null)
    {
        foreach (var proj in ActiveProjectiles)
        {
            proj.SavePreviousState();
            proj.Update(dt);
        }

        ResolveProjectileClashes(soundHandler);
        ResolveProjectileHits(matchManager, soundHandler);

        ActiveProjectiles.RemoveAll(p => !p.IsActive);
    }

    public void Draw(float alpha, ShaderManager shaders)
    {
        foreach (var proj in ActiveProjectiles)
        {
            proj.Draw(alpha, shaders);
        }
    }

    private void ResolveProjectileClashes(SoundHandler? soundHandler)
    {
        for (int i = 0; i < ActiveProjectiles.Count; i++)
        {
            var a = ActiveProjectiles[i];
            if (!a.IsActive || !a.DestroyOnHit) continue;

            for (int j = i + 1; j < ActiveProjectiles.Count; j++)
            {
                var b = ActiveProjectiles[j];
                if (!b.IsActive || !b.DestroyOnHit || a.Owner == b.Owner) continue;

                if (Raylib.CheckCollisionRecs(a.GetHitbox(), b.GetHitbox()))
                {
                    _vfx?.SpawnPreset(VFXPreset.BlockSpark, (a.Position + b.Position) * 0.5f, true);
                    soundHandler?.PlayEx(null, "combat_block", "sfx_world", pitch: 1.35f, volumeMult: 0.70f);
                    a.Destroy();
                    b.Destroy();
                }
            }
        }
    }

    private void ResolveProjectileHits(MatchManager matchManager, SoundHandler? soundHandler)
    {
        foreach (var proj in ActiveProjectiles)
        {
            if (!proj.IsActive || proj.HasHit) continue;

            Player defender = proj.Target;
            if (defender.IsInvulnerable) continue;

            if (Raylib.CheckCollisionRecs(proj.GetHitbox(), defender.GetHurtbox()))
            {
                proj.HasHit = true;

                // Active Counter/Parry absorbs projectile and heals
                Character? defChar = defender.CurrentCharacter;
                if (defChar?.ActiveSkill != null && defChar.ActiveSkill.IsCounter && defChar.IsHitboxActive)
                {
                    proj.Destroy();
                    defender.Health = Math.Min(Player.MAX_HEALTH, defender.Health + CounterProjectileHealAmount);
                    _vfx?.SpawnPreset(VFXPreset.CounterFlash, defender.Position, defender.FacingRight);
                    soundHandler?.PlaySound(defender, SoundType.OnCounter);
                    soundHandler?.PlayEx(defender, "combat_heal", "sfx_character", pitch: 1.20f, volumeMult: 0.60f);
                    continue;
                }

                bool blocked = CombatResolver.CanBlockHeight(defender, proj.attackHeight, proj.IsBlockBreak);
                if (blocked)
                {
                    int nonLethalChip = CombatResolver.CalculateNonLethalChip(proj.Damage, defender.Health);
                    int prevCombo = proj.Owner.ComboCount;
                    CombatResolver.ApplyHitForce(
                        proj.Owner,
                        defender,
                        nonLethalChip,
                        proj.HitStun * CombatResolver.BlockStunMultiplier,
                        CombatResolver.DefaultBlockKnockbackPct * ProjectileBlockKnockbackFactor,
                        isBlocked: true
                    );
                    proj.Owner.ComboCount = prevCombo;
                    soundHandler?.PlaySound(defender, SoundType.Block);
                }
                else
                {
                    if (!PhysicsEngine.IsPresentationSuppressed)
                    {
                        matchManager.AddHitstop(CombatResolver.LightHitstopDuration);
                    }
                    if (proj.OnHit != null && proj.OnHit.Type == DataType.Function)
                    {
                        try
                        {
                            LuaEngine.CallSandboxed(proj.OnHit, LuaEngine.MaxTickInstructions, proj.Owner, defender, proj);
                        }
                        catch (ScriptRuntimeException ex)
                        {
                            DiagnosticsLogger.LogSilentIssueOnce($"lua_proj_hit_{proj.Owner.CurrentCharacter?.CharacterId}", $"Projectile OnHit error: {ex.DecoratedMessage}", LogSeverity.Error);
                        }
                    }
                    else
                    {
                        CombatResolver.ApplyHitForce(proj.Owner, defender, proj.Damage, proj.HitStun, proj.KnockbackPct);
                        soundHandler?.PlayHitSound(defender, proj.Damage);
                    }
                }

                _vfx?.SpawnPreset(blocked ? VFXPreset.BlockSpark : VFXPreset.HitSpark, proj.Position, proj.FacingRight);

                if (proj.DestroyOnHit)
                {
                    proj.Destroy();
                }
            }
        }
    }
}
