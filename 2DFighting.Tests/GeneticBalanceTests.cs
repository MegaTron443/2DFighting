using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;

public static class GeneticBalanceTests
{
    public static int RunAll()
    {
        PhysicsEngine.BindHeadlessInstance(null);

        var tests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("FitnessMetrics_BalanceCombosDiversityAndPenalties", Test1_FitnessMetrics_BalanceCombosDiversityAndPenalties),
            ("GenomeModelsAndPersistence_RoundTrip_And_HashInvalidation", Test2_GenomeModelsAndPersistence_RoundTrip_And_HashInvalidation),
            ("CharacterGenomeApply_Clamping_And_ResetToBaseStats", Test3_CharacterGenomeApply_Clamping_And_ResetToBaseStats),
            ("GeneticOperators_MutationBounds_CustomLogic_ZeroCooldown_Crossover_Tournament", Test4_GeneticOperators_MutationBounds_CustomLogic_ZeroCooldown_Crossover_Tournament),
            ("HeadlessCandidateEvaluation_RealLuaCombat_ValidMetrics_And_ZeroGpuAssets", Test5_HeadlessCandidateEvaluation_RealLuaCombat_ValidMetrics_And_ZeroGpuAssets),
            ("TelemetrySeeding_FiltersModes_And_ComputesSeedFitness", Test6_TelemetrySeeding_FiltersModes_And_ComputesSeedFitness),
            ("FullEvolutionLifecycle_MultiFighterMultiGen_SavesGenomes_RejectsDuplicate_And_CancelsCleanly", Test7_FullEvolutionLifecycle_MultiFighterMultiGen_SavesGenomes_RejectsDuplicate_And_CancelsCleanly),
        };

        int failed = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                var (passed, details) = run();
                if (passed)
                {
                    Console.WriteLine($"[PASS] {name}: {details}");
                }
                else
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name}: {details}");
                }
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"[FAIL] {name}: Exception: {ex}");
            }
        }

        Console.WriteLine($"\nSummary: {tests.Length - failed}/{tests.Length} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private static void FailIf(List<string> errors, bool condition, string message)
    {
        if (condition) errors.Add(message);
    }

    private sealed class IsolatedGaEnvironment : IDisposable
    {
        private readonly string _savedCacheDir;
        private readonly bool _savedEnabled;

        public string TempDir { get; }
        public EngineServices Services { get; }
        public ModManager ModManager => Services.ModManager;
        public LuaEngine HeadlessLua { get; }
        public LeaderboardDatabase LeaderboardDb { get; }
        public GeneticBalanceTrainer Trainer { get; }

        public IsolatedGaEnvironment()
        {
            _savedCacheDir = BalanceOverrideStore.CacheDir;
            _savedEnabled = BalanceOverrideStore.IsEnabled;

            TempDir = Path.Combine(Path.GetTempPath(), $"2DFighting_GA_Test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(TempDir);

            BalanceOverrideStore.Initialize(TempDir);
            BalanceOverrideStore.IsEnabled = true;

            var config = new AppConfig
            {
                AIDifficulty = AIDifficulty.Hard,
                Display = new DisplaySettings
                {
                    ScreenWidth = PhysicsEngine.HeadlessViewportWidth,
                    ScreenHeight = PhysicsEngine.HeadlessViewportHeight
                }
            };

            Services = new EngineServices(config);
            ModManager.Initialize();

            HeadlessLua = new LuaEngine(ModManager, isHeadless: true);
            HeadlessLua.Initialize();

            string dbPath = Path.Combine(TempDir, "leaderboard_db.json");
            LeaderboardDb = new LeaderboardDatabase(ModManager, Services.SteamWrapper.LeaderboardSync, dbPath);
            LeaderboardDb.Initialize();

            Trainer = new GeneticBalanceTrainer(ModManager, LeaderboardDb);
        }

        public void Dispose()
        {
            Trainer.StopAndWait(3000);
            PhysicsEngine.BindHeadlessInstance(null);
            BalanceOverrideStore.Initialize(_savedCacheDir);
            BalanceOverrideStore.IsEnabled = _savedEnabled;

            try
            {
                if (Directory.Exists(TempDir))
                    Directory.Delete(TempDir, recursive: true);
            }
            catch
            {
            }
        }
    }

    private static FighterMatchStats MakeStats(
        bool won,
        int maxCombo,
        int multiHitCombos,
        Dictionary<string, int> skillUses)
    {
        return new FighterMatchStats
        {
            CharacterId = "brawler",
            WonMatch = won,
            RoundsWon = won ? 2 : 0,
            MaxComboHits = maxCombo,
            MultiHitCombosCount = multiHitCombos,
            SkillUseCounts = new Dictionary<string, int>(skillUses, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static (bool Passed, string Details) Test1_FitnessMetrics_BalanceCombosDiversityAndPenalties()
    {
        var errors = new List<string>();
        var kit = new List<string> { "jab", "sweep", "launcher", "special" };

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>(),
            kit,
            out float emptyWin,
            out float emptyCombo,
            out float emptyDiv,
            out float emptyFit);

        FailIf(errors, MathF.Abs(emptyWin - 0.5f) > 0.0001f, $"Empty matches winRate expected 0.5, got {emptyWin}.");
        FailIf(errors, emptyCombo != 0f || emptyDiv != 0f || emptyFit != 0f, "Empty matches should yield zero combo/diversity/fitness.");

        var balancedKitUses = new Dictionary<string, int> { ["jab"] = 10, ["sweep"] = 10, ["launcher"] = 10, ["special"] = 10 };
        var spamUses = new Dictionary<string, int> { ["jab"] = 40 };

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>
            {
                MakeStats(true, 3, 1, balancedKitUses),
                MakeStats(false, 3, 1, balancedKitUses)
            },
            kit,
            out float win50,
            out float combo50,
            out float div50,
            out float fit50);

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>
            {
                MakeStats(true, 3, 1, balancedKitUses),
                MakeStats(true, 3, 1, balancedKitUses)
            },
            kit,
            out float win100,
            out _,
            out _,
            out float fit100);

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>
            {
                MakeStats(false, 3, 1, balancedKitUses),
                MakeStats(false, 3, 1, balancedKitUses)
            },
            kit,
            out float win0,
            out _,
            out _,
            out float fit0);

        FailIf(errors, MathF.Abs(win50 - 0.5f) > 0.0001f, $"Expected 0.5 winRate, got {win50}.");
        FailIf(errors, MathF.Abs(win100 - 1.0f) > 0.0001f || MathF.Abs(win0) > 0.0001f, "100%/0% win rates incorrect.");
        FailIf(errors, !(fit50 > fit100 && fit50 > fit0), $"50% winRate ({fit50:F3}) should strictly beat 100% ({fit100:F3}) and 0% ({fit0:F3}).");
        FailIf(errors, MathF.Abs(fit100 - fit0) > 0.0001f, $"100% ({fit100:F3}) and 0% ({fit0:F3}) should be symmetric.");
        FailIf(errors, MathF.Abs(div50 - 1.0f) > 0.001f, $"Uniform 4-skill usage should yield ~1.0 diversity, got {div50:F3}.");
        FailIf(errors, MathF.Abs(combo50 - 3.0f) > 0.001f, $"Expected avgMaxCombo=3.0, got {combo50:F3}.");

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>
            {
                MakeStats(true, 6, 3, balancedKitUses),
                MakeStats(false, 6, 3, balancedKitUses)
            },
            kit,
            out _,
            out _,
            out _,
            out float fitHighCombo);

        FailIf(errors, !(fitHighCombo > fit50), $"Higher combo depth/multi-hit ({fitHighCombo:F3}) should beat lower combo ({fit50:F3}).");

        GeneticBalanceTrainer.EvaluateFitnessMetrics(
            new List<FighterMatchStats>
            {
                MakeStats(true, 3, 1, spamUses),
                MakeStats(false, 3, 1, spamUses)
            },
            kit,
            out _,
            out _,
            out float divSpam,
            out float fitSpam);

        FailIf(errors, divSpam > 0.001f, $"Single-skill spam diversity expected 0, got {divSpam:F3}.");
        FailIf(errors, !(fit50 > fitSpam + 1.0f), $"Spam + dead-move penalties should sharply reduce fitness (balanced={fit50:F3}, spam={fitSpam:F3}).");

        return errors.Count == 0
            ? (true, $"fit50={fit50:F3}, fit100={fit100:F3}, fitHighCombo={fitHighCombo:F3}, fitSpam={fitSpam:F3}")
            : (false, string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test2_GenomeModelsAndPersistence_RoundTrip_And_HashInvalidation()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        var headlessPhysics = new PhysicsEngine(services: null, setAsMainInstance: false);
        PhysicsEngine.BindHeadlessInstance(headlessPhysics);

        Character brawler = env.HeadlessLua.CreateHeadlessCharacter("brawler");
        CharacterBalanceGenome genome = CharacterBalanceGenome.FromCharacter(brawler);

        FailIf(errors, !string.Equals(genome.CharacterId, "brawler", StringComparison.OrdinalIgnoreCase), $"Expected characterId 'brawler', got '{genome.CharacterId}'.");
        FailIf(errors, genome.Skills.Count == 0, "Expected brawler genome to contain skills.");
        FailIf(errors, string.IsNullOrEmpty(genome.BaseScriptHash), "BaseScriptHash should be populated.");

        string sig1 = genome.ComputeCompactSignature();
        string sig2 = genome.ComputeCompactSignature();
        FailIf(errors, !string.Equals(sig1, sig2, StringComparison.Ordinal), "ComputeCompactSignature should be deterministic.");

        CharacterBalanceGenome clone = genome.Clone();
        clone.WalkSpeedPct += 0.05f;
        clone.Generation = 4;
        clone.FitnessScore = 0.725f;
        clone.WinRate = 0.5f;
        clone.AvgMaxCombo = 3.2f;
        clone.SkillDiversity = 0.88f;

        string firstSkill = "";
        foreach (string key in clone.Skills.Keys)
        {
            firstSkill = key;
            clone.Skills[key].Damage += 5;
            break;
        }

        FailIf(errors, MathF.Abs(genome.WalkSpeedPct - clone.WalkSpeedPct) < 0.01f, "Clone WalkSpeedPct should be independent.");
        FailIf(errors, genome.Skills[firstSkill].Damage == clone.Skills[firstSkill].Damage, "Clone Skills dictionary should deep-copy gene instances.");
        FailIf(errors, string.Equals(sig1, clone.ComputeCompactSignature(), StringComparison.Ordinal), "Mutated genome signature should change.");

        BalanceOverrideStore.SaveGenome(clone);
        FailIf(errors, BalanceOverrideStore.GetSavedCount() != 1, $"Expected 1 saved balance file, got {BalanceOverrideStore.GetSavedCount()}.");

        // Re-initialize to force clearing in-memory cache and reloading from JSON on disk
        BalanceOverrideStore.Initialize(env.TempDir);

        bool loadedOk = BalanceOverrideStore.TryGetGenome("brawler", brawler.BaseScriptHash, out CharacterBalanceGenome? reloaded);
        FailIf(errors, !loadedOk || reloaded == null, "Expected TryGetGenome to reload saved genome from disk.");
        if (reloaded != null)
        {
            FailIf(errors, reloaded.Generation != 4, $"Expected Generation=4, got {reloaded.Generation}.");
            FailIf(errors, MathF.Abs(reloaded.FitnessScore - 0.725f) > 0.0001f, $"FitnessScore mismatch: {reloaded.FitnessScore}");
            FailIf(errors, MathF.Abs(reloaded.WalkSpeedPct - clone.WalkSpeedPct) > 0.0001f, $"WalkSpeedPct mismatch: {reloaded.WalkSpeedPct}");
            FailIf(errors, reloaded.Skills[firstSkill].Damage != clone.Skills[firstSkill].Damage, "Skill Damage failed disk round-trip.");
            FailIf(errors, !string.Equals(reloaded.ComputeCompactSignature(), clone.ComputeCompactSignature(), StringComparison.Ordinal), "Reloaded signature mismatch.");
        }

        bool wrongHashHit = BalanceOverrideStore.TryGetGenome("brawler", "wrong_hash_0000", out _);
        FailIf(errors, wrongHashHit, "Expected TryGetGenome to reject stale BaseScriptHash.");

        int cleared = BalanceOverrideStore.ClearAllGenomes();
        FailIf(errors, cleared != 1, $"Expected ClearAllGenomes to remove 1 file, removed {cleared}.");
        FailIf(errors, BalanceOverrideStore.GetSavedCount() != 0, "Expected 0 saved files after ClearAllGenomes.");
        FailIf(errors, BalanceOverrideStore.TryGetGenome("brawler", brawler.BaseScriptHash, out _), "TryGetGenome should return false after clear.");

        return errors.Count == 0
            ? (true, $"Signature={sig1}, disk round-trip verified, hash invalidation & cleanup verified")
            : (false, string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test3_CharacterGenomeApply_Clamping_And_ResetToBaseStats()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        var headlessPhysics = new PhysicsEngine(services: null, setAsMainInstance: false);
        PhysicsEngine.BindHeadlessInstance(headlessPhysics);

        Character brawler = env.HeadlessLua.CreateHeadlessCharacter("brawler");
        string origBaseHash = brawler.BaseScriptHash;
        float origWalk = brawler.WalkSpeedPct;
        float origJump = brawler.JumpForcePct;

        string targetSkill = "";
        int origDamage = 0;
        int origStartup = 0;
        foreach (var kvp in brawler.Skills)
        {
            if (kvp.Value.Damage > 0)
            {
                targetSkill = kvp.Key;
                origDamage = kvp.Value.Damage;
                origStartup = kvp.Value.StartupFrames;
                break;
            }
        }
        FailIf(errors, string.IsNullOrEmpty(targetSkill), "Expected at least one damaging skill on brawler.");

        CharacterBalanceGenome custom = CharacterBalanceGenome.FromCharacter(brawler);
        custom.WalkSpeedPct = 0.41f;
        custom.JumpForcePct = -0.88f;
        custom.Skills[targetSkill].Damage = origDamage + 7;
        custom.Skills[targetSkill].StartupFrames = origStartup + 2;

        CharacterLoader.ApplyGenome(brawler, custom);
        FailIf(errors, MathF.Abs(brawler.WalkSpeedPct - 0.41f) > 0.0001f, $"Applied WalkSpeedPct mismatch: {brawler.WalkSpeedPct}");
        FailIf(errors, MathF.Abs(brawler.JumpForcePct - (-0.88f)) > 0.0001f, $"Applied JumpForcePct mismatch: {brawler.JumpForcePct}");
        FailIf(errors, brawler.Skills[targetSkill].Damage != origDamage + 7, "Applied skill damage mismatch.");
        FailIf(errors, brawler.Skills[targetSkill].StartupFrames != origStartup + 2, "Applied skill startup frames mismatch.");
        FailIf(errors, !string.Equals(brawler.BaseScriptHash, origBaseHash, StringComparison.Ordinal), "ApplyGenome must preserve BaseScriptHash.");
        FailIf(errors, !brawler.ScriptHash.Equals($"{origBaseHash}_ga_{custom.ComputeCompactSignature()}", StringComparison.Ordinal), $"Unexpected ScriptHash format: '{brawler.ScriptHash}'.");

        // Verify extreme out-of-range values are clamped
        CharacterBalanceGenome outOfBounds = custom.Clone();
        outOfBounds.WalkSpeedPct = 5.0f;
        outOfBounds.JumpForcePct = -9.0f;
        CharacterLoader.ApplyGenome(brawler, outOfBounds);
        FailIf(errors, MathF.Abs(brawler.WalkSpeedPct - 0.65f) > 0.0001f, $"WalkSpeedPct upper clamp failed: {brawler.WalkSpeedPct}");
        FailIf(errors, MathF.Abs(brawler.JumpForcePct - (-1.25f)) > 0.0001f, $"JumpForcePct lower clamp failed: {brawler.JumpForcePct}");

        CharacterLoader.ResetToBaseStats(brawler);
        FailIf(errors, MathF.Abs(brawler.WalkSpeedPct - origWalk) > 0.0001f, "ResetToBaseStats did not restore WalkSpeedPct.");
        FailIf(errors, MathF.Abs(brawler.JumpForcePct - origJump) > 0.0001f, "ResetToBaseStats did not restore JumpForcePct.");
        FailIf(errors, brawler.Skills[targetSkill].Damage != origDamage, "ResetToBaseStats did not restore skill Damage.");
        FailIf(errors, brawler.Skills[targetSkill].StartupFrames != origStartup, "ResetToBaseStats did not restore StartupFrames.");
        FailIf(errors, !string.Equals(brawler.ScriptHash, origBaseHash, StringComparison.Ordinal), "ResetToBaseStats did not restore ScriptHash.");

        return errors.Count == 0
            ? (true, $"Applied/clamped/reset verified on '{targetSkill}' (ScriptHash restored to {origBaseHash[..8]}...)")
            : (false, string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_GeneticOperators_MutationBounds_CustomLogic_ZeroCooldown_Crossover_Tournament()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        var headlessPhysics = new PhysicsEngine(services: null, setAsMainInstance: false);
        PhysicsEngine.BindHeadlessInstance(headlessPhysics);

        Character brawler = env.HeadlessLua.CreateHeadlessCharacter("brawler");
        Character vesper = env.HeadlessLua.CreateHeadlessCharacter("vesper");

        CharacterBalanceGenome brawlerBase = brawler.BaseStatsSnapshot ?? CharacterBalanceGenome.FromCharacter(brawler);
        CharacterBalanceGenome vesperBase = vesper.BaseStatsSnapshot ?? CharacterBalanceGenome.FromCharacter(vesper);

        var rng = new DeterministicRng(42u);
        var brawlerSigs = new HashSet<string>(StringComparer.Ordinal);
        int customLogicSkillChecked = 0;
        int zeroDamageChecked = 0;
        int zeroCooldownChecked = 0;

        for (int i = 0; i < 200; i++)
        {
            CharacterBalanceGenome mut = GeneticBalanceTrainer.MutateGenome(brawlerBase, brawlerBase, brawler, rng);
            brawlerSigs.Add(mut.ComputeCompactSignature());

            FailIf(errors, mut.WalkSpeedPct < GeneticBalanceTrainer.MinWalkSpeedPct || mut.WalkSpeedPct > GeneticBalanceTrainer.MaxWalkSpeedPct,
                $"WalkSpeedPct out of bounds: {mut.WalkSpeedPct}");
            FailIf(errors, mut.JumpForcePct < GeneticBalanceTrainer.MinJumpForcePct || mut.JumpForcePct > GeneticBalanceTrainer.MaxJumpForcePct,
                $"JumpForcePct out of bounds: {mut.JumpForcePct}");

            foreach (var kvp in mut.Skills)
            {
                SkillBalanceGene g = kvp.Value;
                SkillBalanceGene baseG = brawlerBase.Skills[kvp.Key];
                SkillData rawSkill = brawler.Skills[kvp.Key];

                if (baseG.Damage == 0)
                {
                    zeroDamageChecked++;
                    FailIf(errors, g.Damage != 0, $"Zero-damage base skill '{kvp.Key}' mutated to {g.Damage}.");
                }
                else
                {
                    FailIf(errors, g.Damage < GeneticBalanceTrainer.MinDamage || g.Damage > GeneticBalanceTrainer.MaxDamage,
                        $"Damage out of bounds on '{kvp.Key}': {g.Damage}");
                }

                FailIf(errors, g.StartupFrames < GeneticBalanceTrainer.MinStartupFrames || g.StartupFrames > GeneticBalanceTrainer.MaxStartupFrames,
                    $"StartupFrames out of bounds on '{kvp.Key}': {g.StartupFrames}");
                FailIf(errors, g.ActiveFrames < GeneticBalanceTrainer.MinActiveFrames || g.ActiveFrames > GeneticBalanceTrainer.MaxActiveFrames,
                    $"ActiveFrames out of bounds on '{kvp.Key}': {g.ActiveFrames}");
                FailIf(errors, g.RecoveryFrames < GeneticBalanceTrainer.MinRecoveryFrames || g.RecoveryFrames > GeneticBalanceTrainer.MaxRecoveryFrames,
                    $"RecoveryFrames out of bounds on '{kvp.Key}': {g.RecoveryFrames}");

                if (baseG.HitStun <= 0.01f)
                {
                    FailIf(errors, MathF.Abs(g.HitStun - baseG.HitStun) > 0.0001f, $"Zero-hitstun skill '{kvp.Key}' should not mutate hitstun.");
                }
                else
                {
                    FailIf(errors, g.HitStun < GeneticBalanceTrainer.MinHitStun || g.HitStun > GeneticBalanceTrainer.MaxHitStun,
                        $"HitStun out of bounds on '{kvp.Key}': {g.HitStun}");
                }

                if (rawSkill.CustomLogic)
                {
                    customLogicSkillChecked++;
                    int baseTotal = baseG.StartupFrames + baseG.ActiveFrames + baseG.RecoveryFrames;
                    int minTotal = Math.Max(8, (int)MathF.Ceiling(baseTotal * 0.80f));
                    int curTotal = g.StartupFrames + g.ActiveFrames + g.RecoveryFrames;
                    FailIf(errors, curTotal < minTotal && g.RecoveryFrames != GeneticBalanceTrainer.MaxRecoveryFrames,
                        $"CustomLogic duration floor violated on '{kvp.Key}': cur={curTotal} < min={minTotal}");
                }
            }
        }

        for (int i = 0; i < 100; i++)
        {
            CharacterBalanceGenome mutV = GeneticBalanceTrainer.MutateGenome(vesperBase, vesperBase, vesper, rng);
            foreach (var kvp in mutV.Skills)
            {
                if (vesperBase.Skills[kvp.Key].CooldownTime <= 0.01f)
                {
                    zeroCooldownChecked++;
                    FailIf(errors, kvp.Value.CooldownTime != GeneticBalanceTrainer.MinCooldown,
                        $"Zero-cooldown skill '{kvp.Key}' must stay at 0, got {kvp.Value.CooldownTime}");
                }
            }
        }

        FailIf(errors, brawlerSigs.Count < 10, $"Expected high mutation diversity, saw only {brawlerSigs.Count} distinct signatures.");
        FailIf(errors, customLogicSkillChecked == 0 || zeroDamageChecked == 0 || zeroCooldownChecked == 0,
            "Expected custom-logic, zero-damage, and zero-cooldown skill cases to be exercised.");

        // Crossover verification
        CharacterBalanceGenome parentA = brawlerBase.Clone();
        CharacterBalanceGenome parentB = brawlerBase.Clone();
        parentA.WalkSpeedPct = 0.20f;
        parentA.JumpForcePct = -0.55f;
        parentA.FitnessScore = 0.85f;
        parentB.WalkSpeedPct = 0.42f;
        parentB.JumpForcePct = -0.95f;
        parentB.FitnessScore = 0.90f;
        foreach (var kvp in parentB.Skills)
        {
            kvp.Value.Damage += 10;
        }

        CharacterBalanceGenome child = GeneticBalanceTrainer.Crossover(parentA, parentB, rng);
        FailIf(errors, MathF.Abs(child.WalkSpeedPct - parentA.WalkSpeedPct) > 0.0001f && MathF.Abs(child.WalkSpeedPct - parentB.WalkSpeedPct) > 0.0001f,
            "Crossover WalkSpeedPct must match a parent.");
        FailIf(errors, MathF.Abs(child.JumpForcePct - parentA.JumpForcePct) > 0.0001f && MathF.Abs(child.JumpForcePct - parentB.JumpForcePct) > 0.0001f,
            "Crossover JumpForcePct must match a parent.");
        FailIf(errors, child.FitnessScore != 0f || child.WinRate != 0f || child.AvgMaxCombo != 0f || child.SkillDiversity != 0f,
            "Crossover must reset child evaluation metrics to zero.");

        foreach (var kvp in child.Skills)
        {
            int dmgA = parentA.Skills[kvp.Key].Damage;
            int dmgB = parentB.Skills[kvp.Key].Damage;
            FailIf(errors, kvp.Value.Damage != dmgA && kvp.Value.Damage != dmgB, $"Crossover gene damage mismatch on '{kvp.Key}'.");
        }

        // Tournament selection pressure verification
        var gradedPop = new List<CharacterBalanceGenome>();
        for (int i = 0; i < 6; i++)
        {
            CharacterBalanceGenome cand = brawlerBase.Clone();
            cand.Generation = i;
            cand.FitnessScore = i * 0.2f;
            gradedPop.Add(cand);
        }

        int highTierPicks = 0;
        int lowTierPicks = 0;
        for (int i = 0; i < 200; i++)
        {
            CharacterBalanceGenome winner = GeneticBalanceTrainer.SelectTournament(gradedPop, rng);
            if (winner.Generation >= 4) highTierPicks++;
            if (winner.Generation <= 1) lowTierPicks++;
        }
        FailIf(errors, highTierPicks <= lowTierPicks * 2, $"Tournament selection pressure weak: high={highTierPicks}, low={lowTierPicks}");

        // Opponent list & usable skills helpers
        List<string> multiOpps = GeneticBalanceTrainer.BuildOpponentList("brawler", new List<string> { "brawler", "titan", "lancer" });
        FailIf(errors, multiOpps.Count != 2 || multiOpps.Contains("brawler"), "BuildOpponentList should exclude candidate when others exist.");
        List<string> soloOpps = GeneticBalanceTrainer.BuildOpponentList("brawler", new List<string> { "brawler" });
        FailIf(errors, soloOpps.Count != 1 || soloOpps[0] != "brawler", "BuildOpponentList should fall back to self mirror on 1-fighter roster.");

        List<string> usable = GeneticBalanceTrainer.GetUsableSkillNames(brawler);
        FailIf(errors, usable.Count == 0, "Expected usable skills with TriggerMask != 0.");
        foreach (string s in usable)
        {
            FailIf(errors, brawler.Skills[s].TriggerMask == 0, $"GetUsableSkillNames included TriggerMask==0 skill '{s}'.");
        }

        return errors.Count == 0
            ? (true, $"DistinctMutations={brawlerSigs.Count}, TournamentHighVsLow={highTierPicks}/{lowTierPicks}, CustomLogicChecks={customLogicSkillChecked}")
            : (false, string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test5_HeadlessCandidateEvaluation_RealLuaCombat_ValidMetrics_And_ZeroGpuAssets()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        var headlessPhysics = new PhysicsEngine(services: null, setAsMainInstance: false);
        PhysicsEngine.BindHeadlessInstance(headlessPhysics);

        Player? p1 = null;
        Player? p2 = null;
        try
        {
            var slotChars = new Dictionary<string, Character>[2]
            {
                new(StringComparer.OrdinalIgnoreCase),
                new(StringComparer.OrdinalIgnoreCase)
            };
            slotChars[0]["brawler"] = env.HeadlessLua.CreateHeadlessCharacter("brawler");
            slotChars[0]["titan"] = env.HeadlessLua.CreateHeadlessCharacter("titan");
            slotChars[1]["brawler"] = env.HeadlessLua.CreateHeadlessCharacter("brawler");
            slotChars[1]["titan"] = env.HeadlessLua.CreateHeadlessCharacter("titan");

            var aiConfig = new AppConfig
            {
                AIDifficulty = AIDifficulty.Hard,
                Display = new DisplaySettings
                {
                    ScreenWidth = PhysicsEngine.HeadlessViewportWidth,
                    ScreenHeight = PhysicsEngine.HeadlessViewportHeight
                }
            };

            float sw = PhysicsEngine.HeadlessViewportWidth;
            p1 = Player.Create("GA Eval P1", 0, new Vector2(sw * 0.15f, PhysicsEngine.GroundY * 0.9f), aiConfig, isAI: true);
            p2 = Player.Create("GA Eval P2", 1, new Vector2(sw * 0.85f, PhysicsEngine.GroundY * 0.9f), aiConfig, isAI: true);
            p1.SetOpponent(p2);
            p2.SetOpponent(p1);
            p1.SetAIDifficulty(AIDifficulty.Hard);
            p2.SetAIDifficulty(AIDifficulty.Hard);

            var gameData = new GameData(p1, p2, new Timer(), env.HeadlessLua, aiConfig, soundHandler: null, services: null);
            var rng = new DeterministicRng(1337u);

            Character templateChar = slotChars[0]["brawler"];
            CharacterBalanceGenome candidate = CharacterBalanceGenome.FromCharacter(templateChar);
            string beforeSig = candidate.ComputeCompactSignature();

            List<string> usableSkills = GeneticBalanceTrainer.GetUsableSkillNames(templateChar);
            var opponents = new List<string> { "titan" };

            GeneticBalanceTrainer.EvaluateCandidate(
                "brawler",
                candidate,
                usableSkills,
                opponents,
                slotChars,
                headlessPhysics,
                p1,
                p2,
                gameData,
                rng,
                CancellationToken.None,
                matchesPerCandidate: 2);

            string afterSig = candidate.ComputeCompactSignature();
            FailIf(errors, !string.Equals(beforeSig, afterSig, StringComparison.Ordinal), "EvaluateCandidate should not mutate genome genes.");
            FailIf(errors, float.IsNaN(candidate.WinRate) || candidate.WinRate < 0f || candidate.WinRate > 1f, $"Invalid WinRate: {candidate.WinRate}");
            FailIf(errors, float.IsNaN(candidate.AvgMaxCombo) || candidate.AvgMaxCombo < 0f, $"Invalid AvgMaxCombo: {candidate.AvgMaxCombo}");
            FailIf(errors, float.IsNaN(candidate.SkillDiversity) || candidate.SkillDiversity < 0f || candidate.SkillDiversity > 1f, $"Invalid SkillDiversity: {candidate.SkillDiversity}");
            FailIf(errors, float.IsNaN(candidate.FitnessScore) || float.IsInfinity(candidate.FitnessScore), $"Invalid FitnessScore: {candidate.FitnessScore}");
            FailIf(errors, CharacterLoader.LoadedTextureCount != 0, $"Headless eval loaded {CharacterLoader.LoadedTextureCount} GPU textures.");

            return errors.Count == 0
                ? (true, $"WinRate={candidate.WinRate:F2}, AvgMaxCombo={candidate.AvgMaxCombo:F2}, Div={candidate.SkillDiversity:F2}, Fit={candidate.FitnessScore:F3}")
                : (false, string.Join(" | ", errors));
        }
        finally
        {
            p1?.Dispose();
            p2?.Dispose();
        }
    }

    private static (bool Passed, string Details) Test6_TelemetrySeeding_FiltersModes_And_ComputesSeedFitness()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        Character brawlerForSkills = env.HeadlessLua.CreateHeadlessCharacter("brawler");
        List<string> realSkills = GeneticBalanceTrainer.GetUsableSkillNames(brawlerForSkills);
        FailIf(errors, realSkills.Count < 2, "Expected at least 2 usable skills on brawler.");
        var evalSkills = new Dictionary<string, int>
        {
            [realSkills[0]] = 5,
            [realSkills[1]] = 5
        };
        var noiseSkills = new Dictionary<string, int> { [realSkills[0]] = 1 };

        void RecordSynthetic(string mode, bool p1Won, int maxCombo, int multiHit, Dictionary<string, int> skills)
        {
            env.LeaderboardDb.RecordMatch(new MatchTelemetryRecord
            {
                MatchId = Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTime.UtcNow,
                Mode = mode,
                ModFilter = ModFilterMode.VanillaAndMods,
                Player1 = new FighterMatchStats
                {
                    SteamId = 1UL,
                    DisplayName = "AI1",
                    CharacterId = "brawler",
                    WonMatch = p1Won,
                    RoundsWon = p1Won ? 2 : 0,
                    MaxComboHits = maxCombo,
                    MultiHitCombosCount = multiHit,
                    SkillUseCounts = new Dictionary<string, int>(skills, StringComparer.OrdinalIgnoreCase)
                },
                Player2 = new FighterMatchStats
                {
                    SteamId = 2UL,
                    DisplayName = "AI2",
                    CharacterId = "titan",
                    WonMatch = !p1Won,
                    RoundsWon = !p1Won ? 2 : 0,
                    MaxComboHits = 1,
                    MultiHitCombosCount = 0,
                    SkillUseCounts = new Dictionary<string, int> { ["slam"] = 3 }
                }
            });
        }

        // Qualifying modes: AI_GA_Eval and VS_AI (2 wins, 2 losses => 0.50 WinRate)
        RecordSynthetic("AI_GA_Eval", p1Won: true, maxCombo: 4, multiHit: 2, evalSkills);
        RecordSynthetic("AI_GA_Eval", p1Won: false, maxCombo: 2, multiHit: 1, evalSkills);
        RecordSynthetic("VS_AI", p1Won: true, maxCombo: 3, multiHit: 1, evalSkills);
        RecordSynthetic("VS_AI", p1Won: false, maxCombo: 3, multiHit: 0, evalSkills);

        // Non-qualifying mode: must be ignored
        for (int i = 0; i < 4; i++)
        {
            RecordSynthetic("1v1_Local", p1Won: false, maxCombo: 0, multiHit: 0, noiseSkills);
        }

        CharacterBalanceGenome? seed = env.Trainer.SeedFromRecentTelemetry("brawler");
        FailIf(errors, seed == null, "SeedFromRecentTelemetry returned null.");

        if (seed != null)
        {
            FailIf(errors, !string.Equals(seed.CharacterId, "brawler", StringComparison.OrdinalIgnoreCase), $"Unexpected seed CharacterId '{seed.CharacterId}'.");
            FailIf(errors, string.IsNullOrEmpty(seed.BaseScriptHash), "Seed BaseScriptHash should not be empty.");
            FailIf(errors, MathF.Abs(seed.WinRate - 0.5f) > 0.001f, $"Expected WinRate=0.50 from filtered telemetry, got {seed.WinRate:F3}.");
            FailIf(errors, MathF.Abs(seed.AvgMaxCombo - 3.0f) > 0.001f, $"Expected AvgMaxCombo=3.0, got {seed.AvgMaxCombo:F3}.");
            FailIf(errors, seed.SkillDiversity <= 0f, $"Expected positive SkillDiversity, got {seed.SkillDiversity:F3}.");
            FailIf(errors, float.IsNaN(seed.FitnessScore) || float.IsInfinity(seed.FitnessScore), "Seed FitnessScore invalid.");
        }

        FailIf(errors, PhysicsEngine.IsHeadlessThread, "SeedFromRecentTelemetry must restore IsHeadlessThread=false.");

        return errors.Count == 0 && seed != null
            ? (true, $"WinRate={seed.WinRate:F2}, AvgMaxCombo={seed.AvgMaxCombo:F2}, Div={seed.SkillDiversity:F2}, Fit={seed.FitnessScore:F3}")
            : (false, string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test7_FullEvolutionLifecycle_MultiFighterMultiGen_SavesGenomes_RejectsDuplicate_And_CancelsCleanly()
    {
        var errors = new List<string>();
        using var env = new IsolatedGaEnvironment();

        FailIf(errors, env.Trainer.StartAsync(Array.Empty<string>(), 1, 2, 1), "StartAsync on empty roster must return false.");

        var sw = Stopwatch.StartNew();
        bool started = env.Trainer.StartAsync(new[] { "brawler", "titan" }, generations: 2, populationSize: 3, matchesPerCandidate: 1);
        FailIf(errors, !started, "StartAsync failed to launch evolution task.");

        while (env.Trainer.IsRunning && sw.ElapsedMilliseconds < 180000)
        {
            Thread.Sleep(25);
        }

        FailIf(errors, env.Trainer.IsRunning, "Evolution run timed out after 180s.");
        FailIf(errors, !env.Trainer.StatusMessage.Contains("GA COMPLETE", StringComparison.Ordinal), $"Unexpected completion status: '{env.Trainer.StatusMessage}'.");
        FailIf(errors, env.Trainer.CompletedVersion < 4, $"Expected at least 4 version updates across 2x2 run, got {env.Trainer.CompletedVersion}.");

        Character brawlerBase = env.HeadlessLua.CreateHeadlessCharacter("brawler");
        Character titanBase = env.HeadlessLua.CreateHeadlessCharacter("titan");

        bool gotBrawler = BalanceOverrideStore.TryGetGenome("brawler", brawlerBase.BaseScriptHash, out CharacterBalanceGenome? evolvedBrawler);
        bool gotTitan = BalanceOverrideStore.TryGetGenome("titan", titanBase.BaseScriptHash, out CharacterBalanceGenome? evolvedTitan);
        FailIf(errors, !gotBrawler || evolvedBrawler == null, "Expected saved evolved genome for 'brawler'.");
        FailIf(errors, !gotTitan || evolvedTitan == null, "Expected saved evolved genome for 'titan'.");

        if (evolvedBrawler != null)
        {
            FailIf(errors, evolvedBrawler.Generation != 2, $"Expected brawler Generation=2, got {evolvedBrawler.Generation}.");
            FailIf(errors, float.IsNaN(evolvedBrawler.FitnessScore), "Brawler evolved FitnessScore is NaN.");
        }
        if (evolvedTitan != null)
        {
            FailIf(errors, evolvedTitan.Generation != 2, $"Expected titan Generation=2, got {evolvedTitan.Generation}.");
            FailIf(errors, float.IsNaN(evolvedTitan.FitnessScore), "Titan evolved FitnessScore is NaN.");
        }

        FailIf(errors, CharacterLoader.LoadedTextureCount != 0, $"Expected 0 loaded GPU textures after headless GA run, got {CharacterLoader.LoadedTextureCount}.");
        FailIf(errors, PhysicsEngine.IsHeadlessThread, "Calling thread should not remain marked IsHeadlessThread.");

        // Verify duplicate-start rejection & clean cancellation
        bool startedLong = env.Trainer.StartAsync(new[] { "brawler", "titan" }, generations: 20, populationSize: 8, matchesPerCandidate: 4);
        FailIf(errors, !startedLong, "Failed to start long GA run for cancellation test.");

        if (startedLong)
        {
            bool duplicateStart = env.Trainer.StartAsync(new[] { "brawler" }, 1, 2, 1);
            FailIf(errors, duplicateStart, "StartAsync should return false while evolution is already running.");

            Thread.Sleep(50);
            env.Trainer.Cancel();
            env.Trainer.StopAndWait(10000);

            FailIf(errors, env.Trainer.IsRunning, "Trainer still running after Cancel + StopAndWait.");
            string cancelStatus = env.Trainer.StatusMessage;
            FailIf(errors,
                !cancelStatus.Contains("CANCELLED", StringComparison.Ordinal) &&
                !cancelStatus.Contains("STOPPED", StringComparison.Ordinal),
                $"Expected CANCELLED or STOPPED status after cancel, got '{cancelStatus}'.");

            env.Trainer.ResetStatus();
            FailIf(errors, env.Trainer.StatusMessage.Length != 0 || env.Trainer.CurrentGeneration != 0 || env.Trainer.BestFitness != 0f,
                "ResetStatus failed to clear trainer status fields.");
        }

        return errors.Count == 0
            ? (true, $"Completed in {sw.ElapsedMilliseconds}ms; saved brawler(Gen={evolvedBrawler?.Generation}, Fit={evolvedBrawler?.FitnessScore:F3}) & titan(Gen={evolvedTitan?.Generation}, Fit={evolvedTitan?.FitnessScore:F3}); cancel/reset OK")
            : (false, string.Join(" | ", errors));
    }
}
