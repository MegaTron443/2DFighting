using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

/// <summary>
/// Assigns deterministic structural IDs to any ActionBlock whose Id is unset,
/// preserving user- or parser-provided IDs across round-trips.
/// </summary>
public static class BlockIdAssigner
{
    public static void EnsureDeterministicIds(CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);

        for (int i = 0; i < ir.PreludeBlocks.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(ir.PreludeBlocks[i].Id))
            {
                ir.PreludeBlocks[i].Id = $"prelude_{i}";
            }
        }

        AssignList(ir.OnPassive, "passive");

        var skillKeys = new List<string>(ir.Skills.Keys);
        skillKeys.Sort(StringComparer.Ordinal);
        foreach (string skillName in skillKeys)
        {
            SkillIr skill = ir.Skills[skillName];
            string safeSkill = SanitizeIdSegment(skillName);
            AssignList(skill.OnCustomLogic, $"skill_{safeSkill}_custom");
            AssignList(skill.OnHit, $"skill_{safeSkill}_hit");
            AssignList(skill.OnCounter, $"skill_{safeSkill}_counter");
            AssignList(skill.OnBlockBreak, $"skill_{safeSkill}_blockbreak");
        }
    }

    private static void AssignList(List<ActionBlock> blocks, string prefix)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            ActionBlock block = blocks[i];
            string slotId = $"{prefix}_{i}";
            if (string.IsNullOrWhiteSpace(block.Id))
            {
                block.Id = slotId;
            }

            string childBase = block.Id;
            switch (block)
            {
                case OnFrameEqualsBlock eq:
                    AssignList(eq.Body, childBase);
                    break;
                case OnFrameRangeBlock rng:
                    AssignList(rng.Body, childBase);
                    break;
                case IfConditionBlock ifb:
                    AssignList(ifb.ThenBody, $"{childBase}_then");
                    for (int b = 0; b < ifb.ElseIfBranches.Count; b++)
                    {
                        AssignList(ifb.ElseIfBranches[b].Body, $"{childBase}_elif{b}");
                    }
                    AssignList(ifb.ElseBody, $"{childBase}_else");
                    break;
                case ForLoopBlock fl:
                    AssignList(fl.Body, childBase);
                    break;
                case SpawnProjectileBlock sp:
                    AssignList(sp.Trajectory, $"{childBase}_traj");
                    AssignList(sp.OnHit, $"{childBase}_onhit");
                    break;
            }
        }
    }

    private static string SanitizeIdSegment(string raw)
    {
        Span<char> buf = stackalloc char[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            buf[i] = (char.IsLetterOrDigit(c) || c == '_' || c == '-') ? c : '_';
        }
        return new string(buf);
    }
}
