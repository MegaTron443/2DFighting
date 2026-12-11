// =============================================================================
// ARCHIVED / UNUSED AT RUNTIME
// =============================================================================
// DISCLAIMER: ProceduralSoundBank is no longer compiled or used at runtime.
// It was used once as an offline synthesis generator to bake all 119 SFX
// presets x 3 variants (357 mono 44.1kHz PCM WAV files) into:
//     Assets/Sounds/SFX/
// Runtime audio playback now loads those pre-baked WAV files directly from disk
// via BakedSoundBank (Engines/Audio/BakedSoundBank.cs) and SoundHandler.
//
// Keeping this implementation commented out for archival/documentation only.
// =============================================================================

// using System;
// using System.Collections.Concurrent;
// using System.Collections.Generic;
// using System.IO;
// using Raylib_cs;
// 
// public class ProceduralSoundBank : IDisposable
// {
//     public const int SampleRate = 44100;
//     public const int VariantCount = 3;
//     private const float AttackFraction = 0.05f;
// 
//     [ThreadStatic]
//     private static uint t_seedSalt;
// 
//     private static readonly ConcurrentDictionary<(string Key, int Variant), short[]> s_pcmCache = new();
// 
//     public enum Waveform
//     {
//         Sine,
//         Triangle,
//         SoftSaw,
//         Square
//     }
// 
//     public enum NoiseFilterMode
//     {
//         LowPass,
//         BandPass,
//         HighPass
//     }
// 
//     private struct Svf
//     {
//         public float Lp;
//         public float Bp;
// 
//         public void Step(float x, float cutoffHz, float q, out float lowOut, out float bandOut, out float highOut)
//         {
//             float safeCutoff = Math.Clamp(cutoffHz, 20f, SampleRate * 0.42f);
//             float f = MathF.Min(0.95f, 2f * MathF.Sin(MathF.PI * safeCutoff / (SampleRate * 2f)));
//             float safeQ = MathF.Max(0.5f, q);
//             float damp = Math.Clamp(1f / safeQ, 0.16f, 2.0f);
//             float bpScale = 1f / MathF.Max(1f, safeQ * 0.45f);
// 
//             float hp = 0f;
//             for (int os = 0; os < 2; os++)
//             {
//                 hp = x - Lp - damp * Bp;
//                 Bp = Math.Clamp(Bp + f * hp, -4f, 4f);
//                 Lp = Math.Clamp(Lp + f * Bp, -4f, 4f);
//             }
// 
//             lowOut = Lp;
//             bandOut = Bp * bpScale;
//             highOut = hp * 0.85f;
//         }
//     }
// 
//     public static readonly string[] DefaultSoundNames =
//     {
//         // Backward-compatible core presets
//         "default",
//         "cosmic_sub_drop",
//         "cosmic_heavy_slash",
//         "cosmic_light_slash",
//         "cosmic_recall",
//         "prism_chime",
// 
//         // Core combat & movement feedback
//         "combat_hurt_light",
//         "combat_hurt",
//         "combat_hurt_heavy",
//         "combat_block",
//         "combat_block_break",
//         "combat_counter",
//         "combat_ko",
//         "combat_tag_in",
//         "combat_heal",
//         "combat_tech",
//         "parry_stance",
// 
//         // Fighter archetype & shared signature SFX
//         "punch_whoosh",
//         "punch_impact",
//         "heavy_slam",
//         "blade_thrust",
//         "blade_cleave",
//         "wind_gale",
//         "cyber_bow_twang",
//         "cyber_shotgun",
//         "cyber_laser_charge",
//         "cyber_laser_fire",
//         "shadow_blink",
//         "chakram_spin",
//         "holy_bell",
//         "fire_whoosh",
//         "fire_explode",
//         "void_rumble",
//         "time_stop",
//         "time_tick",
//         "stone_heave",
// 
//         // Brawler
//         "brawler_jab_whoosh",
//         "brawler_jab_hit",
//         "brawler_sweep_whoosh",
//         "brawler_medium_hit",
//         "brawler_heavy_hit",
//         "brawler_gauntlet_charge",
//         "brawler_kinetic_blast",
//         "brawler_overdrive_blast",
//         "brawler_thermal_burst",
//         "brawler_uppercut_whoosh",
//         "brawler_meteor_leap",
//         "brawler_meteor_impact",
// 
//         // Chronos
//         "chronos_rapier_thrust",
//         "chronos_rapier_hit",
//         "chronos_echo_strike",
//         "chronos_overclock_on",
//         "chronos_overclock_off",
//         "chronos_overclock_charge",
//         "chronos_stasis_stance",
//         "chronos_time_resume",
//         "chronos_phase_dash",
//         "chronos_rift_slash",
//         "chronos_rift_tear",
//         "chronos_burnout",
// 
//         // GravitySamurai
//         "gravity_heavy_hit",
//         "gravity_light_hit",
//         "gravity_upper_hit",
//         "gravity_parry_stance",
//         "gravity_slam_impact",
//         "gravity_anchor_drop",
//         "gravity_orb_cast",
//         "gravity_pull_hit",
//         "gravity_to_light",
//         "gravity_to_heavy",
//         "gravity_collapse_execute",
// 
//         // Lancer
//         "lancer_spear_whoosh",
//         "lancer_pierce_hit",
//         "lancer_wind_hit",
//         "lancer_heavy_hit",
//         "lancer_deflect_reflect",
//         "lancer_tornado_rise",
//         "lancer_dragoon_slam",
//         "lancer_vortex_tick",
// 
//         // Phantom
//         "phantom_blade_hit",
//         "phantom_heavy_hit",
//         "phantom_chakram_catch",
//         "phantom_blood_slam",
//         "phantom_shadow_slide",
//         "phantom_shadow_whoosh",
//         "phantom_shadow_hit",
//         "phantom_kunai_fan",
//         "phantom_eclipse_charge",
//         "phantom_eclipse_explode",
// 
//         // ChromaticPriest
//         "priest_sanctified_hit",
//         "priest_fire_hit",
//         "priest_water_slash",
//         "priest_chromatic_hit",
//         "priest_abyss_lash",
//         "priest_lux_telegraph",
//         "priest_lux_beam",
//         "priest_lux_tick",
// 
//         // Titan
//         "titan_vacuum_clap",
//         "titan_heavy_hit",
//         "titan_boulder_throw",
//         "titan_aegis_stance",
//         "titan_tackle_charge",
//         "titan_heavy_whoosh",
//         "titan_cataclysm_slam",
// 
//         // Vesper
//         "vesper_bow_overwound",
//         "vesper_ricochet_ping",
//         "vesper_pylon_deploy",
//         "vesper_pylon_lock",
//         "vesper_shotgun_hit",
//         "vesper_snare_fire",
//         "vesper_snare_hit",
//         "vesper_orrery_charge",
//         "vesper_orrery_hit",
//         "vesper_orrery_hit_charged",
//         "vesper_orrery_beam",
//         "vesper_orrery_beam_charged",
// 
//         // UI & menu feedback
//         "ui_click",
//         "ui_hit",
//         "ui_locked"
//     };
// 
//     private readonly Dictionary<string, NativeSound> _sounds = new(StringComparer.OrdinalIgnoreCase);
//     private readonly Dictionary<string, NativeSound[]> _variants = new(StringComparer.OrdinalIgnoreCase);
// 
//     public int LoadedCount => _sounds.Count;
// 
//     public int VariantCountFor(string name) => _variants.TryGetValue(name, out var arr) ? arr.Length : 0;
// 
//     public static bool IsSoundValid(NativeSound sound) => NativeAudio.IsSoundValid(sound);
// 
//     private static DeterministicRng Rng(uint seed)
//     {
//         uint s = seed ^ t_seedSalt;
//         if (s == 0u) s = 0x1234567u;
//         return new DeterministicRng(s);
//     }
// 
//     private static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
// 
//     public void GenerateDefaults()
//     {
//         if (!Raylib.IsAudioDeviceReady())
//         {
//             DiagnosticsLogger.LogSilentIssueOnce(
//                 "audio_device_not_ready",
//                 "Audio device is not ready; procedural sounds were not generated.",
//                 LogSeverity.Warning
//             );
//             return;
//         }
// 
//         for (int i = 0; i < DefaultSoundNames.Length; i++)
//         {
//             string name = DefaultSoundNames[i];
//             var loaded = new List<NativeSound>(VariantCount);
//             for (int v = 0; v < VariantCount; v++)
//             {
//                 short[] pcm = GeneratePresetPcm(name, v);
//                 NativeSound snd = CreateSoundFromPcm(pcm);
//                 if (IsSoundValid(snd))
//                 {
//                     loaded.Add(snd);
//                 }
//                 else
//                 {
//                     DiagnosticsLogger.LogSilentIssueOnce(
//                         $"proc_sound_failed_{name}_v{v}",
//                         $"Failed to generate procedural sound '{name}' variant {v}.",
//                         LogSeverity.Error
//                     );
//                 }
//             }
// 
//             if (loaded.Count > 0)
//             {
//                 _variants[name] = loaded.ToArray();
//                 _sounds[name] = loaded[0];
//             }
//         }
//     }
// 
//     public static short[] GeneratePresetPcm(string name) => GeneratePresetPcm(name, 0);
// 
//     public static short[] GeneratePresetPcm(string name, int variant)
//     {
//         string key = string.IsNullOrWhiteSpace(name) ? "default" : name.Trim().ToLowerInvariant();
//         int safeVar = Math.Abs(variant) % VariantCount;
//         return s_pcmCache.GetOrAdd((key, safeVar), static tuple => SynthesizePresetPcm(tuple.Key, tuple.Variant));
//     }
// 
//     private static short[] SynthesizePresetPcm(string key, int variant)
//     {
//         uint prevSalt = t_seedSalt;
//         t_seedSalt = variant == 0 ? 0u : unchecked((uint)variant * 0x9E3779B9u);
//         try
//         {
//             float durationSec = GetPresetDurationSeconds(key);
//             float[] buf = new float[Math.Max(1, (int)(SampleRate * durationSec))];
//             BuildPresetLayers(buf, key, durationSec);
//             return FinalizePcm(buf, drive: 0.92f, ceiling: 0.84f);
//         }
//         finally
//         {
//             t_seedSalt = prevSalt;
//         }
//     }
// 
//     private static void BuildPresetLayers(float[] buf, string key, float dur)
//     {
//         switch (key)
//         {
//             // --- Core ---
//             case "default":
//                 RecipeFleshHit(buf, 0x101u, 0.20f, dur);
//                 break;
// 
//             case "cosmic_sub_drop":
//                 MixGravityVacuum(buf, 0x200u, 900f, 160f, 95f, 38f, 3.8f, 0.90f, 0.36f, 0f, 0.16f);
//                 RecipeExplosion(buf, 0x201u, 0.34f, brightness: 0.70f);
//                 MixGravityAfterframes(buf, 0x202u, 36f, 64f, 420f, 110f, 9f, 2.2f, 0.42f, delaySec: 0.12f);
//                 break;
// 
//             case "cosmic_heavy_slash":
//                 RecipeBladeSwing(buf, 0x301u, 0.85f, 0.85f);
//                 MixWobbleSub(buf, 0x311u, 70f, 40f, 0.15f, 6f, 0.25f, 0.008f, 2.2f, 1.3f);
//                 MixGravityVacuum(buf, 0x312u, 780f, 190f, 75f, 34f, 3.4f, 0.85f, 0.28f, 0f, 0.15f);
//                 MixGravityAfterframes(buf, 0x313u, 34f, 58f, 380f, 100f, 10f, 2.4f, 0.34f, delaySec: 0.10f);
//                 break;
// 
//             case "cosmic_light_slash":
//                 RecipeBladeSwing(buf, 0x401u, 0.20f, 1.00f);
//                 MixGravityAfterframes(buf, 0x402u, 48f, 76f, 520f, 140f, 11f, 3.5f, 0.22f, delaySec: 0.04f);
//                 break;
// 
//             case "cosmic_recall":
//                 MixGravityVacuum(buf, 0x500u, 1100f, 170f, 95f, 35f, 4.2f, 0.95f, 0.55f, 0f, 0.24f);
//                 MixDopplerNoise(buf, 0x501u, 300f, 1400f, 600f, 0.75f, 0.80f, 0.42f, 0.015f, 2.0f, delaySec: 0.04f);
//                 MixToneSweep(buf, 140f, 240f, 0.25f, 0.15f, 1.6f, Waveform.Triangle);
//                 MixGravityAfterframes(buf, 0x502u, 35f, 68f, 450f, 120f, 10f, 2.0f, 0.38f, delaySec: 0.20f);
//                 break;
// 
//             case "prism_chime":
//                 MixArpeggio(buf, new[] { 523.3f, 659.3f, 784.0f, 1046.5f }, 0.028f, 0.30f, 2.4f);
//                 break;
// 
//             case "combat_hurt_light":
//                 RecipeFleshHit(buf, 0x1100u, 0.15f, dur);
//                 break;
// 
//             case "combat_hurt":
//                 RecipeFleshHit(buf, 0x1120u, 0.50f, dur);
//                 break;
// 
//             case "combat_hurt_heavy":
//                 RecipeFleshHit(buf, 0x1140u, 0.90f, dur);
//                 break;
// 
//             case "combat_block":
//                 RecipeBlock(buf, 0x1160u, metal: false);
//                 break;
// 
//             case "combat_block_break":
//                 MixNoiseBurst(buf, 0x1181u, 1550f, 0.58f, 0.008f);
//                 MixToneSweep(buf, 115f, 42f, 0.52f, 0.001f, 2.2f, Waveform.Sine, 0f, 0.15f, drive: 1.3f);
//                 MixGlassShards(buf, 0x1191u, shardCount: 24, minHz: 560f, maxHz: 1850f, spreadSec: 0.28f, gain: 0.82f);
//                 MixDebris(buf, 0x11A0u, 130f, 2.1f, 3f, 13f, 550f, 1850f, 0.26f, delaySec: 0.015f);
//                 break;
// 
//             case "combat_counter":
//                 RecipeGauntletHit(buf, 0x11B0u, 0.60f, dur);
//                 MixModalStrike(buf, 620f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.25f, 0.17f, 0.11f, 0.07f }, 0.18f, detuneHz: 2.0f);
//                 break;
// 
//             case "combat_ko":
//                 RecipeExplosion(buf, 0x11D0u, 0.50f, brightness: 0.60f);
//                 break;
// 
//             case "combat_tag_in":
//                 MixDopplerNoise(buf, 0x11E0u, 400f, 1800f, 700f, 0.40f, 0.80f, 0.45f, 0.005f, 2.2f);
//                 RecipeFistWhoosh(buf, 0x11F0u, 0.30f);
//                 break;
// 
//             case "combat_heal":
//                 MixArpeggio(buf, new[] { 440.0f, 554.4f, 659.3f, 880.0f }, 0.040f, 0.30f, 2.1f);
//                 break;
// 
//             case "combat_tech":
//                 RecipeFistWhoosh(buf, 0x1200u, 0.20f);
//                 MixNoiseBurst(buf, 0x1210u, 2000f, 0.30f, 0.008f);
//                 break;
// 
//             case "parry_stance":
//                 RecipeBlock(buf, 0x1220u, metal: true);
//                 MixDopplerNoise(buf, 0x1230u, 300f, 900f, 500f, 0.40f, 0.85f, 0.25f, 0.006f, 2.4f);
//                 break;
// 
//             // --- Shared Fighter Archetype & Signature ---
//             case "punch_whoosh":
//                 RecipeFistWhoosh(buf, 0x2001u, 0.50f);
//                 break;
// 
//             case "punch_impact":
//                 RecipeFleshHit(buf, 0x2011u, 0.55f, dur);
//                 break;
// 
//             case "heavy_slam":
//                 RecipeBluntHit(buf, 0x2021u, 0.95f, wood: false, dur);
//                 RecipeExplosion(buf, 0x2031u, 0.40f, brightness: 0.60f);
//                 break;
// 
//             case "blade_thrust":
//                 RecipeBladeSwing(buf, 0x2041u, 0.15f, 1.10f, peakAtOverride: 0.25f);
//                 break;
// 
//             case "blade_cleave":
//                 RecipeBladeSwing(buf, 0x2051u, 0.60f, 0.95f);
//                 break;
// 
//             case "wind_gale":
//                 MixVortex(buf, 0x2061u, 280f, 1450f, 13f, 5f, 0.90f, 0.58f, 0.012f, 1.55f);
//                 MixDopplerNoise(buf, 0x2071u, 380f, 1650f, 520f, 0.35f, 0.85f, 0.52f, 0.010f, 1.75f);
//                 MixWindAfterframe(buf, 0x2075u, 950f, 260f, 4.2f, 0.78f, 0.36f, attackSec: 0.035f, decayExp: 1.25f, delaySec: 0.10f);
//                 break;
// 
//             case "cyber_bow_twang":
//                 MixNoiseBurst(buf, 0x2081u, 2200f, 0.45f, 0.008f);
//                 MixBitCrushedSweep(buf, 520f, 180f, 6, 0.30f, 0.001f, 3.0f, Waveform.Square);
//                 MixToneSweep(buf, 240f, 110f, 0.35f, 0.001f, 3.0f, Waveform.Triangle);
//                 MixDopplerNoise(buf, 0x2091u, 1200f, 2600f, 1500f, 0.30f, 0.90f, 0.30f, 0.002f, 2.6f);
//                 break;
// 
//             case "cyber_shotgun":
//                 RecipeExplosion(buf, 0x20A1u, 0.15f, brightness: 1.00f);
//                 MixBitCrushedSweep(buf, 600f, 120f, 6, 0.20f, 0.001f, 3.2f, Waveform.Square, 0f, 0.12f);
//                 break;
// 
//             case "cyber_laser_charge":
//                 RecipeCharge(buf, 0x20B1u, 0.50f, dur);
//                 MixBitCrushedSweep(buf, 180f, 620f, 5, 0.18f, 0.20f, 0.8f, Waveform.SoftSaw);
//                 break;
// 
//             case "cyber_laser_fire":
//                 RecipeExplosion(buf, 0x20C1u, 0.30f, brightness: 1.10f);
//                 MixBitCrushedSweep(buf, 900f, 160f, 4, 0.25f, 0.001f, 2.4f, Waveform.Square, 0f, 0.25f);
//                 MixToneSweep(buf, 240f, 90f, 0.30f, 0.001f, 2.2f, Waveform.SoftSaw, 0f, 0.25f, drive: 1.5f);
//                 break;
// 
//             case "shadow_blink":
//                 MixDopplerNoise(buf, 0x20D1u, 2000f, 600f, 300f, 0.15f, 0.80f, 0.55f, 0.002f, 2.4f);
//                 MixCombNoise(buf, 0x20E1u, 4.0f, 1.0f, 0.60f, 4500f, 0.20f, 0.002f, 2.4f);
//                 MixToneSweep(buf, 160f, 60f, 0.30f, 0.002f, 2.6f, Waveform.Sine);
//                 break;
// 
//             case "chakram_spin":
//                 RecipeBladeSwing(buf, 0x20F1u, 0.40f, 1.00f);
//                 MixVortex(buf, 0x2101u, 900f, 2400f, 16f, 14f, 0.90f, 0.35f, 0.005f, 2.0f);
//                 MixModalStrike(buf, 760f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.20f, 0.14f, 0.09f, 0.06f }, 0.10f, detuneHz: 6.0f);
//                 break;
// 
//             case "holy_bell":
//                 MixFmBell(buf, 440f, 2.00f, 1.5f, 0.46f, 1.6f, 0f, 0.002f);
//                 MixFmBell(buf, 660f, 1.50f, 1.1f, 0.28f, 1.9f, 0.008f, 0.002f);
//                 MixToneSweep(buf, 220f, 220f, 0.25f, 0.003f, 1.8f, Waveform.Sine);
//                 break;
// 
//             case "fire_whoosh":
//                 MixDopplerNoise(buf, 0x2111u, 300f, 1300f, 500f, 0.40f, 0.75f, 0.60f, 0.008f, 2.0f, crackleChance: 0.05f);
//                 MixRumble(buf, 0x2121u, 400f, 0.30f, 0.010f, 1.9f, 5f, 14f, 0.45f, 1.6f);
//                 break;
// 
//             case "fire_explode":
//                 RecipeExplosion(buf, 0x2131u, 0.45f, brightness: 0.90f, crackle: 0.07f);
//                 break;
// 
//             case "void_rumble":
//                 MixRumble(buf, 0x2141u, 260f, 0.70f, 0.015f, 1.4f, 3f, 9f, 0.50f, 1.8f);
//                 MixWobbleSub(buf, 0x2151u, 60f, 34f, 0.18f, 5f, 0.60f, 0.015f, 1.5f, 1.35f);
//                 break;
// 
//             case "time_stop":
//                 RecipeExplosion(buf, 0x2161u, 0.30f, brightness: 0.60f);
//                 MixCombNoise(buf, 0x2171u, 10.0f, 1.0f, 0.75f, 4000f, 0.30f, 0.003f, 1.6f);
//                 MixFmBell(buf, 523.3f, 2.66f, 2.0f, 0.22f, 1.8f, 0.002f, 0.002f);
//                 break;
// 
//             case "time_tick":
//                 MixNoiseBurst(buf, 0x2181u, 2600f, 0.40f, 0.006f);
//                 MixTick(buf, 1400f, 0.35f, 0f);
//                 break;
// 
//             case "stone_heave":
//                 MixRumble(buf, 0x2191u, 350f, 0.60f, 0.040f, 1.6f, 4f, 10f, 0.40f, 1.6f);
//                 MixToneSweep(buf, 90f, 55f, 0.50f, 0.025f, 1.7f, Waveform.SoftSaw, drive: 1.4f);
//                 MixDebris(buf, 0x21A1u, 40f, 1.5f, 5f, 22f, 200f, 900f, 0.20f);
//                 break;
// 
//             // --- Brawler (Gauntlets + Fire) ---
//             case "brawler_jab_whoosh":
//                 RecipeFistWhoosh(buf, 0x4101u, 0.10f);
//                 break;
// 
//             case "brawler_jab_hit":
//                 RecipeGauntletHit(buf, 0x4111u, 0.15f, dur);
//                 break;
// 
//             case "brawler_sweep_whoosh":
//                 RecipeFistWhoosh(buf, 0x4121u, 0.55f);
//                 break;
// 
//             case "brawler_medium_hit":
//                 RecipeGauntletHit(buf, 0x4131u, 0.50f, dur);
//                 break;
// 
//             case "brawler_heavy_hit":
//                 RecipeGauntletHit(buf, 0x4141u, 0.90f, dur);
//                 MixFilteredNoise(buf, 0x4151u, 2400f, 600f, 0.70f, 0.18f, 0.002f, 2.4f, NoiseFilterMode.LowPass, pinkNoise: true, delaySec: 0.03f, crackleChance: 0.06f);
//                 break;
// 
//             case "brawler_gauntlet_charge":
//                 RecipeCharge(buf, 0x4161u, 0.50f, dur);
//                 MixFilteredNoise(buf, 0x4171u, 2200f, 1200f, 0.75f, 0.25f, 0.20f, 0.8f, NoiseFilterMode.LowPass, pinkNoise: true, crackleChance: 0.05f);
//                 MixFilteredNoise(buf, 0x4181u, 3000f, 3200f, 0.80f, 0.12f, 0.25f, 0.9f, NoiseFilterMode.HighPass, pinkNoise: false);
//                 break;
// 
//             case "brawler_kinetic_blast":
//                 RecipeExplosion(buf, 0x4191u, 0.15f, brightness: 0.80f);
//                 break;
// 
//             case "brawler_overdrive_blast":
//                 RecipeExplosion(buf, 0x41A1u, 0.35f, brightness: 0.90f, crackle: 0.07f);
//                 break;
// 
//             case "brawler_thermal_burst":
//                 RecipeExplosion(buf, 0x41B1u, 0.25f, brightness: 0.85f, crackle: 0.08f);
//                 break;
// 
//             case "brawler_uppercut_whoosh":
//                 RecipeFistWhoosh(buf, 0x41C1u, 0.60f);
//                 MixDopplerNoise(buf, 0x41D1u, 250f, 900f, 1200f, 0.60f, 0.80f, 0.25f, 0.008f, 2.0f, crackleChance: 0.04f);
//                 break;
// 
//             case "brawler_meteor_leap":
//                 MixNoiseBurst(buf, 0x41E1u, 1800f, 0.35f, 0.008f);
//                 MixDopplerNoise(buf, 0x41F1u, 250f, 1100f, 700f, 0.30f, 0.75f, 0.60f, 0.005f, 2.1f, crackleChance: 0.04f);
//                 MixToneSweep(buf, 70f, 110f, 0.30f, 0.010f, 2.2f, Waveform.Sine);
//                 break;
// 
//             case "brawler_meteor_impact":
//                 RecipeExplosion(buf, 0x41F9u, 1.00f, brightness: 0.85f, crackle: 0.06f);
//                 break;
// 
//             // --- Chronos (Thin Rapier + Clockwork + Comb Time-Warp) ---
//             case "chronos_rapier_thrust":
//                 RecipeBladeSwing(buf, 0x4201u, 0.10f, 0.95f, peakAtOverride: 0.22f);
//                 break;
// 
//             case "chronos_rapier_hit":
//                 RecipeBladeHit(buf, 0x4211u, 0.15f, 1.20f, ringScale: 0.70f);
//                 MixTick(buf, 1400f, 0.18f, 0.035f);
//                 break;
// 
//             case "chronos_echo_strike":
//                 RecipeBladeSwing(buf, 0x4221u, 0.10f, 0.95f);
//                 MixCombNoise(buf, 0x4231u, 6.0f, 6.0f, 0.55f, 3800f, 0.20f, 0.002f, 2.6f);
//                 break;
// 
//             case "chronos_overclock_on":
//                 MixCombNoise(buf, 0x4241u, 8.0f, 1.0f, 0.70f, 4800f, 0.35f, 0.003f, 2.0f);
//                 for (int i = 0; i < 6; i++)
//                 {
//                     MixTick(buf, 1200f + i * 80f, 0.22f, i * 0.028f);
//                 }
//                 MixToneSweep(buf, 150f, 240f, 0.22f, 0.006f, 2.1f, Waveform.Triangle);
//                 break;
// 
//             case "chronos_overclock_off":
//                 MixCombNoise(buf, 0x4251u, 1.0f, 8.0f, 0.70f, 4500f, 0.35f, 0.003f, 2.0f);
//                 {
//                     float[] delays = { 0f, 0.02f, 0.05f, 0.095f, 0.16f };
//                     for (int i = 0; i < delays.Length; i++)
//                     {
//                         MixTick(buf, 1200f - i * 60f, 0.22f, delays[i]);
//                     }
//                 }
//                 MixToneSweep(buf, 240f, 110f, 0.22f, 0.008f, 2.0f, Waveform.Triangle);
//                 break;
// 
//             case "chronos_overclock_charge":
//                 RecipeCharge(buf, 0x4261u, 0.40f, dur);
//                 {
//                     float acc = 0f;
//                     for (int i = 0; i < 12; i++)
//                     {
//                         MixTick(buf, 1300f + i * 35f, 0.18f, acc);
//                         float interval = Lerp(0.05f, 0.015f, i / 11f);
//                         acc += interval;
//                     }
//                 }
//                 break;
// 
//             case "chronos_stasis_stance":
//                 RecipeBlock(buf, 0x4271u, metal: true);
//                 MixCombNoise(buf, 0x4281u, 2.0f, 6.0f, 0.60f, 4500f, 0.20f, 0.002f, 2.6f);
//                 break;
// 
//             case "chronos_time_resume":
//                 MixCombNoise(buf, 0x4291u, 12.0f, 1.0f, 0.75f, 4800f, 0.40f, 0.060f, 1.8f);
//                 MixDopplerNoise(buf, 0x42A1u, 300f, 1500f, 900f, 0.70f, 0.85f, 0.40f, 0.015f, 2.0f);
//                 MixTick(buf, 1400f, 0.25f, 0.20f);
//                 break;
// 
//             case "chronos_phase_dash":
//                 MixDopplerNoise(buf, 0x42B1u, 600f, 2200f, 700f, 0.30f, 0.85f, 0.55f, 0.002f, 2.5f);
//                 MixBitCrushedSweep(buf, 240f, 90f, 10, 0.15f, 0.002f, 3.0f, Waveform.Square, 0f, 0.11f);
//                 MixCombNoise(buf, 0x42C1u, 1.0f, 5.0f, 0.50f, 4500f, 0.15f, 0.002f, 2.6f);
//                 break;
// 
//             case "chronos_rift_slash":
//                 RecipeBladeSwing(buf, 0x42D1u, 0.50f, 1.10f);
//                 MixCombNoise(buf, 0x42E1u, 2.0f, 9.0f, 0.70f, 4500f, 0.25f, 0.003f, 2.1f);
//                 break;
// 
//             case "chronos_rift_tear":
//                 RecipeBladeHit(buf, 0x42F1u, 0.50f, 1.10f);
//                 MixCombNoise(buf, 0x42F9u, 1.5f, 10.0f, 0.72f, 4000f, 0.30f, 0.002f, 1.6f, delaySec: 0.01f);
//                 break;
// 
//             case "chronos_burnout":
//                 MixToneSweep(buf, 240f, 40f, 0.55f, 0.006f, 1.3f, Waveform.SoftSaw, drive: 1.4f);
//                 MixBitCrushedSweep(buf, 200f, 50f, 8, 0.20f, 0.008f, 1.8f, Waveform.Square);
//                 MixRumble(buf, 0x42FAu, 500f, 0.35f, 0.008f, 1.8f, 4f, 10f, 0.45f, 1.5f);
//                 {
//                     float[] slowDelays = { 0f, 0.05f, 0.12f, 0.22f };
//                     for (int i = 0; i < slowDelays.Length; i++)
//                     {
//                         MixTick(buf, 1400f - i * 110f, 0.18f, slowDelays[i]);
//                     }
//                 }
//                 break;
// 
//             // --- GravitySamurai (Odachi + Gravity Vacuum & Afterframes) ---
//             case "gravity_heavy_hit":
//                 RecipeBladeHit(buf, 0x4301u, 0.90f, 0.80f, ringScale: 1.25f);
//                 MixWobbleSub(buf, 0x4311u, 60f, 30f, 0.20f, 5f, 0.35f, 0.002f, 1.8f, 1.3f);
//                 MixGravityAfterframes(buf, 0x4312u, 32f, 56f, 360f, 95f, 9f, 2.0f, 0.42f, delaySec: 0.06f);
//                 break;
// 
//             case "gravity_light_hit":
//                 RecipeBladeHit(buf, 0x4321u, 0.20f, 1.00f, ringScale: 0.60f);
//                 MixGravityAfterframes(buf, 0x4322u, 45f, 75f, 500f, 130f, 11f, 3.2f, 0.24f, delaySec: 0.03f);
//                 break;
// 
//             case "gravity_upper_hit":
//                 RecipeBladeHit(buf, 0x4331u, 0.75f, 0.85f);
//                 MixGravityVacuum(buf, 0x4340u, 850f, 180f, 80f, 36f, 3.5f, 0.90f, 0.34f, 0.01f, 0.16f);
//                 MixWobbleSub(buf, 0x4341u, 40f, 75f, 0.12f, 6f, 0.30f, 0.030f, 1.9f, 1.2f);
//                 MixGravityAfterframes(buf, 0x4342u, 38f, 72f, 440f, 115f, 10f, 2.2f, 0.36f, delaySec: 0.12f);
//                 break;
// 
//             case "gravity_parry_stance":
//                 RecipeBlock(buf, 0x4351u, metal: true);
//                 MixGravityVacuum(buf, 0x4360u, 960f, 200f, 85f, 38f, 3.8f, 0.92f, 0.36f, 0.01f, 0.16f);
//                 MixWobbleSub(buf, 0x4361u, 70f, 50f, 0.10f, 5f, 0.30f, 0.004f, 2.4f, 1.2f);
//                 MixGravityAfterframes(buf, 0x4362u, 38f, 62f, 390f, 105f, 9f, 2.3f, 0.32f, delaySec: 0.12f);
//                 break;
// 
//             case "gravity_slam_impact":
//                 RecipeExplosion(buf, 0x4371u, 0.55f, brightness: 0.60f);
//                 MixWobbleSub(buf, 0x4381u, 50f, 24f, 0.25f, 4f, 0.45f, 0.002f, 1.5f, 1.4f);
//                 MixGravityAfterframes(buf, 0x4382u, 28f, 52f, 340f, 85f, 8f, 1.6f, 0.48f, delaySec: 0.08f);
//                 break;
// 
//             case "gravity_anchor_drop":
//                 MixDopplerNoise(buf, 0x4391u, 1800f, 900f, 250f, 0.15f, 0.85f, 0.55f, 0.003f, 2.1f);
//                 MixToneSweep(buf, 220f, 70f, 0.25f, 0.004f, 2.4f, Waveform.Triangle);
//                 MixGravityVacuum(buf, 0x4392u, 900f, 140f, 85f, 32f, 3.6f, 0.90f, 0.40f, 0.01f, 0.18f);
//                 MixGravityAfterframes(buf, 0x4393u, 32f, 56f, 350f, 90f, 9f, 2.0f, 0.38f, delaySec: 0.14f);
//                 break;
// 
//             case "gravity_orb_cast":
//                 MixGravityVacuum(buf, 0x43A0u, 1050f, 160f, 92f, 34f, 4.2f, 0.95f, 0.52f, 0f, 0.24f);
//                 MixVortex(buf, 0x43A1u, 200f, 900f, 7f, 5f, 1.00f, 0.46f, 0.015f, 1.6f, delaySec: 0.04f);
//                 MixWobbleSub(buf, 0x43B1u, 55f, 70f, 0.20f, 5f, 0.42f, 0.012f, 1.8f, 1.3f, delaySec: 0.08f);
//                 MixCombNoise(buf, 0x43C1u, 3.0f, 6.0f, 0.60f, 2800f, 0.16f, 0.010f, 1.8f, delaySec: 0.12f);
//                 MixGravityAfterframes(buf, 0x43C2u, 36f, 64f, 420f, 105f, 9f, 1.9f, 0.40f, delaySec: 0.18f);
//                 break;
// 
//             case "gravity_pull_hit":
//                 RecipeFleshHit(buf, 0x43D1u, 0.55f, dur * 0.45f);
//                 MixGravityVacuum(buf, 0x43D2u, 1200f, 150f, 105f, 34f, 4.4f, 0.96f, 0.60f, 0.01f, 0.20f);
//                 MixDopplerNoise(buf, 0x43E1u, 300f, 1200f, 200f, 0.65f, 0.85f, 0.34f, 0.005f, 2.0f);
//                 MixWobbleSub(buf, 0x43F1u, 45f, 80f, 0.15f, 6f, 0.30f, 0.005f, 2.1f, 1.2f);
//                 MixGravityAfterframes(buf, 0x43F2u, 34f, 66f, 400f, 100f, 10f, 2.0f, 0.42f, delaySec: 0.16f);
//                 break;
// 
//             case "gravity_to_light":
//                 RecipeBlock(buf, 0x43F5u, metal: true);
//                 MixGravityVacuum(buf, 0x43F4u, 420f, 1400f, 44f, 92f, 3.4f, 0.85f, 0.34f, 0f, 0.15f);
//                 MixDopplerNoise(buf, 0x43F6u, 500f, 2000f, 1200f, 0.40f, 0.85f, 0.35f, 0.004f, 2.2f);
//                 MixModalStrike(buf, 820f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.18f, 0.12f, 0.08f, 0.05f }, 0.12f);
//                 MixGravityAfterframes(buf, 0x43ECu, 62f, 95f, 580f, 160f, 12f, 3.0f, 0.28f, delaySec: 0.12f);
//                 break;
// 
//             case "gravity_to_heavy":
//                 RecipeBluntHit(buf, 0x43F7u, 0.75f, wood: false, dur * 0.55f);
//                 MixWobbleSub(buf, 0x43F8u, 60f, 32f, 0.14f, 5f, 0.40f, 0.002f, 1.9f, 1.35f);
//                 MixGravityAfterframes(buf, 0x43EDu, 34f, 54f, 360f, 90f, 8f, 2.1f, 0.40f, delaySec: 0.06f);
//                 break;
// 
//             case "gravity_collapse_execute":
//                 RecipeExplosion(buf, 0x43F9u, 1.00f, brightness: 0.60f);
//                 MixGravityVacuum(buf, 0x43FCu, 1150f, 130f, 100f, 26f, 4.5f, 0.96f, 0.56f, 0.02f, 0.22f);
//                 MixWobbleSub(buf, 0x43FAu, 45f, 20f, 0.30f, 3f, 0.52f, 0.002f, 1.25f, 1.55f);
//                 MixCombNoise(buf, 0x43FBu, 20.0f, 2.0f, 0.78f, 2600f, 0.30f, 0.020f, 1.35f);
//                 MixGravityAfterframes(buf, 0x43FDu, 24f, 50f, 380f, 80f, 9f, 1.3f, 0.54f, delaySec: 0.16f);
//                 break;
// 
//             // --- Lancer (Spear + Real Wind Whooshes & Afterframes) ---
//             case "lancer_spear_whoosh":
//                 RecipeBladeSwing(buf, 0x43FEu, 0.25f, 1.05f, peakAtOverride: 0.28f);
//                 MixDopplerNoise(buf, 0x43FFu, 420f, 1750f, 480f, 0.32f, 0.85f, 0.52f, 0.005f, 1.85f);
//                 MixWindAfterframe(buf, 0x4400u, 880f, 240f, 4.5f, 0.78f, 0.34f, attackSec: 0.022f, decayExp: 1.30f, delaySec: 0.06f);
//                 break;
// 
//             case "lancer_pierce_hit":
//                 RecipeBladeHit(buf, 0x4401u, 0.25f, 1.00f, ringScale: 0.45f);
//                 MixDopplerNoise(buf, 0x4402u, 480f, 1550f, 450f, 0.30f, 0.80f, 0.32f, 0.003f, 2.2f);
//                 MixVortex(buf, 0x4411u, 550f, 1500f, 14f, 12f, 0.90f, 0.22f, 0.003f, 2.4f, delaySec: 0.01f);
//                 MixWindAfterframe(buf, 0x4412u, 760f, 220f, 4.8f, 0.76f, 0.26f, attackSec: 0.018f, decayExp: 1.40f, delaySec: 0.04f);
//                 break;
// 
//             case "lancer_wind_hit":
//                 RecipeBladeHit(buf, 0x4421u, 0.50f, 0.95f, ringScale: 0.50f);
//                 MixDopplerNoise(buf, 0x4422u, 400f, 1650f, 420f, 0.34f, 0.85f, 0.40f, 0.005f, 1.9f);
//                 MixVortex(buf, 0x4431u, 380f, 1380f, 12f, 7f, 0.90f, 0.34f, 0.004f, 2.0f);
//                 MixWindAfterframe(buf, 0x4432u, 860f, 240f, 4.0f, 0.78f, 0.34f, attackSec: 0.025f, decayExp: 1.25f, delaySec: 0.06f);
//                 break;
// 
//             case "lancer_heavy_hit":
//                 RecipeBladeHit(buf, 0x4441u, 0.80f, 0.90f, ringScale: 0.60f);
//                 MixDopplerNoise(buf, 0x4442u, 360f, 1500f, 380f, 0.35f, 0.85f, 0.44f, 0.005f, 1.8f);
//                 MixVortex(buf, 0x4451u, 360f, 1350f, 10f, 5f, 0.90f, 0.38f, 0.004f, 1.85f);
//                 MixWindAfterframe(buf, 0x4452u, 820f, 200f, 3.5f, 0.80f, 0.38f, attackSec: 0.028f, decayExp: 1.20f, delaySec: 0.08f);
//                 break;
// 
//             case "lancer_deflect_reflect":
//                 RecipeBlock(buf, 0x4461u, metal: true);
//                 MixModalStrike(buf, 700f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.20f, 0.14f, 0.09f, 0.06f }, 0.16f);
//                 MixDopplerNoise(buf, 0x4471u, 500f, 1800f, 720f, 0.35f, 0.85f, 0.44f, 0.004f, 2.0f);
//                 MixWindAfterframe(buf, 0x4472u, 900f, 260f, 4.2f, 0.78f, 0.32f, attackSec: 0.022f, decayExp: 1.35f, delaySec: 0.07f);
//                 break;
// 
//             case "lancer_tornado_rise":
//                 MixVortex(buf, 0x4481u, 250f, 1500f, 16f, 8f, 0.90f, 0.60f, 0.010f, 1.55f, riseFactor: 1.55f);
//                 MixDopplerNoise(buf, 0x4482u, 320f, 1600f, 520f, 0.45f, 0.85f, 0.48f, 0.012f, 1.65f);
//                 MixRumble(buf, 0x4491u, 400f, 0.30f, 0.012f, 1.8f, 5f, 12f, 0.40f, 1.5f);
//                 MixWindAfterframe(buf, 0x4492u, 1050f, 240f, 3.8f, 0.82f, 0.42f, attackSec: 0.035f, decayExp: 1.20f, delaySec: 0.12f);
//                 break;
// 
//             case "lancer_dragoon_slam":
//                 RecipeExplosion(buf, 0x44A1u, 0.55f, brightness: 0.70f);
//                 MixDopplerNoise(buf, 0x44A2u, 420f, 1550f, 320f, 0.25f, 0.85f, 0.46f, 0.004f, 1.65f);
//                 MixVortex(buf, 0x44B1u, 300f, 1300f, 10f, 4f, 0.95f, 0.42f, 0.015f, 1.45f, delaySec: 0.03f);
//                 MixWindAfterframe(buf, 0x44B2u, 850f, 190f, 3.2f, 0.80f, 0.44f, attackSec: 0.040f, decayExp: 1.15f, delaySec: 0.14f);
//                 break;
// 
//             case "lancer_vortex_tick":
//                 RecipeBladeSwing(buf, 0x44C1u, 0.15f, 0.90f);
//                 MixVortex(buf, 0x44D1u, 420f, 1250f, 14f, 10f, 0.85f, 0.26f, 0.002f, 2.4f);
//                 MixWindAfterframe(buf, 0x44D2u, 780f, 260f, 5.0f, 0.76f, 0.24f, attackSec: 0.015f, decayExp: 1.45f, delaySec: 0.03f);
//                 break;
// 
//             // --- Phantom (Blood Chakram + Blood Splat + Shadow Comb) ---
//             case "phantom_blade_hit":
//                 RecipeBladeHit(buf, 0x4501u, 0.40f, 0.95f, ringScale: 0.80f);
//                 MixSplat(buf, 0x4511u, 400f, 0.25f, 0.06f);
//                 break;
// 
//             case "phantom_heavy_hit":
//                 RecipeBladeHit(buf, 0x4521u, 0.80f, 0.85f);
//                 MixSplat(buf, 0x4531u, 400f, 0.30f, 0.08f);
//                 MixWobbleSub(buf, 0x4541u, 55f, 30f, 0.15f, 5f, 0.25f, 0.002f, 2.0f, 1.3f);
//                 break;
// 
//             case "phantom_chakram_catch":
//                 RecipeBlock(buf, 0x4551u, metal: true);
//                 MixModalStrike(buf, 760f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.14f, 0.10f, 0.06f, 0.04f }, 0.14f, detuneHz: 5.0f);
//                 break;
// 
//             case "phantom_blood_slam":
//                 RecipeExplosion(buf, 0x4561u, 0.30f, brightness: 0.60f);
//                 MixSplat(buf, 0x4571u, 300f, 0.35f, 0.12f);
//                 break;
// 
//             case "phantom_shadow_slide":
//                 RecipeFistWhoosh(buf, 0x4581u, 0.35f);
//                 MixCombNoise(buf, 0x4591u, 1.0f, 4.0f, 0.50f, 4000f, 0.15f, 0.004f, 2.5f);
//                 break;
// 
//             case "phantom_shadow_whoosh":
//                 RecipeFistWhoosh(buf, 0x45A1u, 0.10f);
//                 MixCombNoise(buf, 0x45B1u, 1.0f, 4.0f, 0.50f, 4000f, 0.12f, 0.002f, 3.0f);
//                 break;
// 
//             case "phantom_shadow_hit":
//                 RecipeFleshHit(buf, 0x45C1u, 0.20f, dur);
//                 MixSplat(buf, 0x45D1u, 400f, 0.15f, 0.05f);
//                 break;
// 
//             case "phantom_kunai_fan":
//                 for (int k = 0; k < 3; k++)
//                 {
//                     float d = k * 0.028f;
//                     MixDopplerNoise(buf, (uint)(0x45E1 + k), 950f, 2100f, 1200f, 0.30f, 0.90f, 0.40f, 0.002f, 2.8f, subDurationSec: 0.07f, delaySec: d);
//                     MixModalStrike(buf, 1050f, new[] { 1f, 2.76f, 5.40f, 8.93f }, new[] { 1f, 0.55f, 0.30f, 0.15f }, new[] { 0.05f, 0.035f, 0.02f, 0.015f }, 0.07f, delaySec: d);
//                 }
//                 break;
// 
//             case "phantom_eclipse_charge":
//                 RecipeCharge(buf, 0x45F1u, 0.70f, dur);
//                 MixWobbleSub(buf, 0x45F2u, 40f, 70f, 0.25f, 5f, 0.35f, 0.20f, 0.8f, 1.4f);
//                 break;
// 
//             case "phantom_eclipse_explode":
//                 RecipeExplosion(buf, 0x45F5u, 1.00f, brightness: 0.70f);
//                 MixSplat(buf, 0x45F6u, 200f, 0.25f, 0.18f);
//                 break;
// 
//             // --- ChromaticPriest (Wood Staff + Elements) ---
//             case "priest_sanctified_hit":
//                 RecipeBluntHit(buf, 0x4601u, 0.30f, wood: true, dur);
//                 MixFmBell(buf, 330f, 2.00f, 1.0f, 0.18f, 2.5f, 0.002f, 0.001f);
//                 break;
// 
//             case "priest_fire_hit":
//                 RecipeExplosion(buf, 0x4611u, 0.10f, brightness: 0.85f, crackle: 0.08f);
//                 RecipeFleshHit(buf, 0x4621u, 0.40f, dur);
//                 break;
// 
//             case "priest_water_slash":
//                 MixDopplerNoise(buf, 0x4631u, 400f, 1500f, 600f, 0.40f, 0.80f, 0.55f, 0.005f, 2.2f);
//                 MixDebris(buf, 0x4641u, 120f, 1.4f, 8f, 25f, 300f, 900f, 0.18f);
//                 break;
// 
//             case "priest_chromatic_hit":
//                 RecipeBluntHit(buf, 0x4651u, 0.50f, wood: true, dur);
//                 MixDebris(buf, 0x4661u, 250f, 1.8f, 4f, 18f, 400f, 1800f, 0.30f);
//                 break;
// 
//             case "priest_abyss_lash":
//                 MixNoiseBurst(buf, 0x4671u, 1800f, 0.45f, 0.008f);
//                 MixDopplerNoise(buf, 0x4681u, 1500f, 1500f, 400f, 0.10f, 0.80f, 0.45f, 0.002f, 2.3f);
//                 RecipeFleshHit(buf, 0x4691u, 0.50f, dur);
//                 MixWobbleSub(buf, 0x46A1u, 60f, 35f, 0.15f, 5f, 0.30f, 0.002f, 2.2f, 1.35f);
//                 break;
// 
//             case "priest_lux_telegraph":
//                 MixFmBell(buf, 130.8f, 2.00f, 2.2f, 0.56f, 0.95f, 0f, 0.003f);
//                 MixFmBell(buf, 261.6f, 2.00f, 1.6f, 0.42f, 1.15f, 0.008f, 0.003f);
//                 MixFmBell(buf, 392.0f, 1.50f, 1.3f, 0.26f, 1.35f, 0.025f, 0.003f);
//                 MixFmBell(buf, 523.3f, 2.00f, 1.0f, 0.16f, 1.55f, 0.045f, 0.003f);
//                 MixToneSweep(buf, 65.4f, 62.0f, 0.45f, 0.006f, 1.10f, Waveform.Sine, drive: 1.35f);
//                 MixVortex(buf, 0x46B1u, 220f, 880f, 3f, 6f, 0.85f, 0.24f, 0.08f, 1.2f);
//                 break;
// 
//             case "priest_lux_beam":
//                 RecipeExplosion(buf, 0x46C1u, 1.00f, brightness: 0.86f, crackle: 0.06f);
//                 MixRumble(buf, 0x46C2u, 400f, 0.82f, 0.005f, 0.95f, 8f, 28f, 0.74f, 2.2f, delaySec: 0.01f);
//                 MixToneSweep(buf, 210f, 86f, 0.46f, 0.003f, 1.15f, Waveform.SoftSaw, 0f, 1.15f, drive: 1.55f);
//                 MixFmBell(buf, 130.8f, 2.00f, 1.4f, 0.24f, 0.95f, 0.015f, 0.004f);
//                 MixVortex(buf, 0x46D1u, 360f, 1650f, 14f, 3f, 0.95f, 0.44f, 0.015f, 0.95f);
//                 MixElectricZaps(buf, 0x46D2u, zapCount: 12, minHz: 420f, maxHz: 1550f, spanSec: 1.15f, gain: 0.36f, delaySec: 0.03f);
//                 MixGravityAfterframes(buf, 0x46D3u, 88f, 48f, 580f, 130f, 8f, 1.6f, 0.44f, delaySec: 0.20f);
//                 break;
// 
//             case "priest_lux_tick":
//                 RecipeFleshHit(buf, 0x46E1u, 0.25f, dur);
//                 MixDebris(buf, 0x46F1u, 180f, 2.2f, 4f, 16f, 400f, 1600f, 0.20f);
//                 break;
// 
//             // --- Titan (Iron Hammer / Shield + Earth + Gravel) ---
//             case "titan_vacuum_clap":
//                 MixNoiseBurst(buf, 0x4701u, 2200f, 0.60f, 0.010f);
//                 MixCombNoise(buf, 0x4711u, 15.0f, 1.0f, 0.75f, 3200f, 0.40f, 0.0005f, 2.2f, subDurationSec: 0.08f);
//                 RecipeBluntHit(buf, 0x4721u, 0.80f, wood: false, dur);
//                 MixRumble(buf, 0x4731u, 500f, 0.40f, 0.004f, 1.7f, 4f, 12f, 0.50f, 1.8f);
//                 break;
// 
//             case "titan_heavy_hit":
//                 RecipeBluntHit(buf, 0x4741u, 0.95f, wood: false, dur);
//                 break;
// 
//             case "titan_boulder_throw":
//                 RecipeFistWhoosh(buf, 0x4751u, 1.00f);
//                 MixRumble(buf, 0x4761u, 350f, 0.45f, 0.015f, 1.7f, 4f, 10f, 0.45f, 1.6f);
//                 MixDebris(buf, 0x4771u, 60f, 1.6f, 5f, 20f, 200f, 900f, 0.20f);
//                 break;
// 
//             case "titan_aegis_stance":
//                 RecipeBluntHit(buf, 0x4781u, 0.50f, wood: false, dur);
//                 MixRumble(buf, 0x4791u, 300f, 0.30f, 0.010f, 1.9f, 4f, 10f, 0.40f, 1.5f);
//                 break;
// 
//             case "titan_tackle_charge":
//                 MixRumble(buf, 0x47A1u, 380f, 0.65f, 0.020f, 1.6f, 6f, 14f, 0.50f, 2.0f);
//                 RecipeFistWhoosh(buf, 0x47B1u, 0.90f);
//                 MixDebris(buf, 0x47C1u, 50f, 1.6f, 5f, 20f, 200f, 900f, 0.20f);
//                 break;
// 
//             case "titan_heavy_whoosh":
//                 RecipeFistWhoosh(buf, 0x47D1u, 1.00f);
//                 break;
// 
//             case "titan_cataclysm_slam":
//                 RecipeExplosion(buf, 0x47E1u, 1.00f, brightness: 0.60f);
//                 RecipeBluntHit(buf, 0x47F1u, 1.00f, wood: false, dur * 0.4f);
//                 MixDebris(buf, 0x47F9u, 120f, 1.5f, 5f, 30f, 150f, 1500f, 0.30f);
//                 break;
// 
//             // --- Vesper (Cyber Ballistics — low tonal + bit-crush) ---
//             case "vesper_bow_overwound":
//                 MixNoiseBurst(buf, 0x4801u, 3000f, 0.50f, 0.008f);
//                 MixBitCrushedSweep(buf, 700f, 140f, 4, 0.30f, 0.001f, 2.8f, Waveform.Square);
//                 MixToneSweep(buf, 110f, 45f, 0.50f, 0.001f, 2.4f, Waveform.Sine, drive: 1.3f);
//                 MixDopplerNoise(buf, 0x4811u, 1200f, 2600f, 1500f, 0.30f, 0.90f, 0.30f, 0.002f, 2.6f);
//                 break;
// 
//             case "vesper_ricochet_ping":
//                 MixNoiseBurst(buf, 0x4821u, 3000f, 0.45f, 0.008f);
//                 MixModalStrike(buf, 900f, new[] { 1f, 2.76f, 5.40f }, new[] { 1f, 0.55f, 0.30f }, new[] { 0.12f, 0.08f, 0.04f }, 0.28f, detuneHz: 4.0f);
//                 MixDopplerNoise(buf, 0x4831u, 2000f, 3000f, 1500f, 0.30f, 0.90f, 0.25f, 0.001f, 2.8f);
//                 break;
// 
//             case "vesper_pylon_deploy":
//                 RecipeFistWhoosh(buf, 0x4841u, 0.30f);
//                 MixBitCrushedSweep(buf, 140f, 380f, 6, 0.25f, 0.003f, 2.6f, Waveform.Triangle);
//                 break;
// 
//             case "vesper_pylon_lock":
//                 RecipeBlock(buf, 0x4851u, metal: true);
//                 MixArpeggio(buf, new[] { 392.0f, 587.3f }, 0.032f, 0.22f, 3.0f, Waveform.Square);
//                 break;
// 
//             case "vesper_shotgun_hit":
//                 RecipeFleshHit(buf, 0x4861u, 0.50f, dur);
//                 MixBitCrushedSweep(buf, 500f, 120f, 6, 0.20f, 0.001f, 3.0f, Waveform.Square);
//                 MixDebris(buf, 0x4871u, 400f, 3.5f, 2f, 6f, 1000f, 3000f, 0.25f, subDurationSec: 0.04f);
//                 break;
// 
//             case "vesper_snare_fire":
//                 RecipeFistWhoosh(buf, 0x4881u, 0.30f);
//                 MixBitCrushedSweep(buf, 220f, 440f, 5, 0.20f, 0.002f, 2.6f, Waveform.Triangle);
//                 MixVortex(buf, 0x4891u, 600f, 1400f, 20f, 16f, 0.90f, 0.20f, 0.002f, 2.5f);
//                 break;
// 
//             case "vesper_snare_hit":
//                 MixNoiseBurst(buf, 0x48A1u, 2600f, 0.45f, 0.008f);
//                 RecipeFleshHit(buf, 0x48B1u, 0.35f, dur);
//                 MixBitCrushedSweep(buf, 900f, 200f, 3, 0.25f, 0.001f, 2.6f, Waveform.Square);
//                 MixDebris(buf, 0x48C1u, 500f, 3.0f, 1f, 4f, 1500f, 4000f, 0.20f, subDurationSec: 0.12f);
//                 break;
// 
//             case "vesper_orrery_charge":
//                 RecipeCharge(buf, 0x48C5u, 0.70f, dur);
//                 MixDopplerNoise(buf, 0x48C6u, 220f, 1450f, 700f, 0.78f, 0.90f, 0.52f, 0.040f, 1.5f);
//                 MixDopplerNoise(buf, 0x48C7u, 340f, 1850f, 900f, 0.85f, 0.95f, 0.45f, 0.060f, 1.4f, delaySec: 0.14f);
//                 MixBitCrushedSweep(buf, 140f, 580f, 5, 0.24f, 0.12f, 0.9f, Waveform.SoftSaw);
//                 break;
// 
//             case "vesper_orrery_hit":
//                 RecipeExplosion(buf, 0x48D1u, 1.00f, brightness: 0.88f, crackle: 0.06f);
//                 MixRumble(buf, 0x48D2u, 320f, 0.65f, 0.005f, 1.15f, 6f, 22f, 0.65f, 2.0f, delaySec: 0.02f);
//                 MixBitCrushedSweep(buf, 560f, 52f, 4, 0.28f, 0.001f, 1.8f, Waveform.Square, 0f, 0.42f);
//                 MixDebris(buf, 0x48E1u, 380f, 2.4f, 2f, 7f, 800f, 2400f, 0.26f, subDurationSec: 0.28f);
//                 break;
// 
//             case "vesper_orrery_hit_charged":
//                 RecipeExplosion(buf, 0x4911u, 1.00f, brightness: 0.92f, crackle: 0.08f);
//                 MixNoiseBurst(buf, 0x4912u, 1800f, 0.70f, 0.014f);
//                 MixRumble(buf, 0x4913u, 360f, 0.85f, 0.004f, 1.00f, 7f, 28f, 0.75f, 2.2f, delaySec: 0.015f);
//                 MixWobbleSub(buf, 0x4914u, 75f, 24f, 0.26f, 8f, 0.65f, 0.002f, 1.10f, 1.7f);
//                 MixElectricZaps(buf, 0x4915u, zapCount: 10, minHz: 380f, maxHz: 1500f, spanSec: 0.75f, gain: 0.42f, delaySec: 0.03f);
//                 MixBitCrushedSweep(buf, 700f, 38f, 4, 0.34f, 0.001f, 1.5f, Waveform.Square, 0f, 0.65f);
//                 MixDebris(buf, 0x4916u, 420f, 2.0f, 2f, 10f, 650f, 2200f, 0.32f, subDurationSec: 0.45f);
//                 break;
// 
//             case "vesper_orrery_beam":
//                 MixNoiseBurst(buf, 0x48F1u, 1900f, 0.50f, 0.010f);
//                 MixToneSweep(buf, 220f, 75f, 0.45f, 0.002f, 1.7f, Waveform.SoftSaw, 0f, 0.40f, drive: 1.4f);
//                 MixVortex(buf, 0x48F2u, 360f, 1650f, 12f, 4f, 0.92f, 0.42f, 0.010f, 1.25f);
//                 MixElectricZaps(buf, 0x48F3u, zapCount: 10, minHz: 420f, maxHz: 1650f, spanSec: 0.95f, gain: 0.48f, delaySec: 0.015f);
//                 MixBitCrushedSweep(buf, 340f, 95f, 5, 0.26f, 0.004f, 1.6f, Waveform.SoftSaw, 0f, 0.65f);
//                 break;
// 
//             case "vesper_orrery_beam_charged":
//                 MixNoiseBurst(buf, 0x4901u, 2000f, 0.58f, 0.012f);
//                 MixToneSweep(buf, 260f, 58f, 0.62f, 0.002f, 1.4f, Waveform.SoftSaw, 0f, 0.65f, drive: 1.6f);
//                 MixWobbleSub(buf, 0x4902u, 85f, 45f, 0.16f, 9f, 0.42f, 0.004f, 1.4f, 1.45f);
//                 MixVortex(buf, 0x4903u, 420f, 1850f, 16f, 6f, 0.95f, 0.50f, 0.010f, 1.15f);
//                 MixElectricZaps(buf, 0x4904u, zapCount: 16, minHz: 500f, maxHz: 1950f, spanSec: 1.15f, gain: 0.58f, delaySec: 0.010f);
//                 MixBitCrushedSweep(buf, 520f, 110f, 4, 0.34f, 0.003f, 1.35f, Waveform.Square, 0f, 0.85f);
//                 break;
// 
//             // --- UI & Feedback ---
//             case "ui_click":
//                 MixToneSweep(buf, 880f, 1320f, 0.40f, 0.0015f, 4.2f, Waveform.Sine);
//                 MixFmBell(buf, 1760f, 1.50f, 0.8f, 0.20f, 5.0f, 0f, 0.001f);
//                 break;
// 
//             case "ui_hit":
//                 MixNoiseBurst(buf, 0x3000u, 3000f, 0.46f, 0.010f);
//                 MixToneSweep(buf, 310f, 92f, 0.66f, 0.001f, 3.5f, Waveform.Sine);
//                 MixFilteredNoise(buf, 0x3001u, 2800f, 640f, 1.1f, 0.44f, 0.001f, 4.4f, NoiseFilterMode.LowPass, pinkNoise: true);
//                 MixFmBell(buf, 1240f, 2.00f, 1.2f, 0.22f, 4.2f, 0f, 0.001f);
//                 break;
// 
//             case "ui_locked":
//                 MixToneSweep(buf, 260f, 180f, 0.42f, 0.002f, 3.2f, Waveform.Square, 0f, 0.055f);
//                 MixToneSweep(buf, 200f, 130f, 0.44f, 0.002f, 3.0f, Waveform.Square, 0.065f, 0.08f);
//                 break;
// 
//             default:
//                 RecipeFleshHit(buf, 0x101u, 0.20f, dur);
//                 break;
//         }
//     }
// 
//     private static float GetPresetDurationSeconds(string key) => key switch
//     {
//         "default" => 0.11f,
//         "cosmic_sub_drop" => 0.70f,
//         "cosmic_heavy_slash" => 0.50f,
//         "cosmic_light_slash" => 0.28f,
//         "cosmic_recall" => 0.56f,
//         "prism_chime" => 0.30f,
// 
//         "combat_hurt_light" => 0.09f,
//         "combat_hurt" => 0.15f,
//         "combat_hurt_heavy" => 0.30f,
//         "combat_block" => 0.11f,
//         "combat_block_break" => 0.42f,
//         "combat_counter" => 0.30f,
//         "combat_ko" => 0.90f,
//         "combat_tag_in" => 0.22f,
//         "combat_heal" => 0.34f,
//         "combat_tech" => 0.15f,
//         "parry_stance" => 0.18f,
// 
//         "punch_whoosh" => 0.15f,
//         "punch_impact" => 0.17f,
//         "heavy_slam" => 0.75f,
//         "blade_thrust" => 0.13f,
//         "blade_cleave" => 0.26f,
//         "wind_gale" => 0.54f,
//         "cyber_bow_twang" => 0.17f,
//         "cyber_shotgun" => 0.30f,
//         "cyber_laser_charge" => 0.40f,
//         "cyber_laser_fire" => 0.45f,
//         "shadow_blink" => 0.18f,
//         "chakram_spin" => 0.24f,
//         "holy_bell" => 0.40f,
//         "fire_whoosh" => 0.26f,
//         "fire_explode" => 0.80f,
//         "void_rumble" => 0.40f,
//         "time_stop" => 0.55f,
//         "time_tick" => 0.08f,
//         "stone_heave" => 0.30f,
// 
//         // Brawler
//         "brawler_jab_whoosh" => 0.09f,
//         "brawler_jab_hit" => 0.09f,
//         "brawler_sweep_whoosh" => 0.16f,
//         "brawler_medium_hit" => 0.17f,
//         "brawler_heavy_hit" => 0.32f,
//         "brawler_gauntlet_charge" => 0.40f,
//         "brawler_kinetic_blast" => 0.30f,
//         "brawler_overdrive_blast" => 0.55f,
//         "brawler_thermal_burst" => 0.45f,
//         "brawler_uppercut_whoosh" => 0.20f,
//         "brawler_meteor_leap" => 0.22f,
//         "brawler_meteor_impact" => 1.60f,
// 
//         // Chronos
//         "chronos_rapier_thrust" => 0.11f,
//         "chronos_rapier_hit" => 0.12f,
//         "chronos_echo_strike" => 0.12f,
//         "chronos_overclock_on" => 0.24f,
//         "chronos_overclock_off" => 0.22f,
//         "chronos_overclock_charge" => 0.45f,
//         "chronos_stasis_stance" => 0.18f,
//         "chronos_time_resume" => 0.25f,
//         "chronos_phase_dash" => 0.16f,
//         "chronos_rift_slash" => 0.26f,
//         "chronos_rift_tear" => 0.34f,
//         "chronos_burnout" => 0.40f,
// 
//         // GravitySamurai
//         "gravity_heavy_hit" => 0.62f,
//         "gravity_light_hit" => 0.26f,
//         "gravity_upper_hit" => 0.55f,
//         "gravity_parry_stance" => 0.42f,
//         "gravity_slam_impact" => 1.05f,
//         "gravity_anchor_drop" => 0.50f,
//         "gravity_orb_cast" => 0.62f,
//         "gravity_pull_hit" => 0.52f,
//         "gravity_to_light" => 0.40f,
//         "gravity_to_heavy" => 0.52f,
//         "gravity_collapse_execute" => 2.10f,
// 
//         // Lancer
//         "lancer_spear_whoosh" => 0.32f,
//         "lancer_pierce_hit" => 0.26f,
//         "lancer_wind_hit" => 0.38f,
//         "lancer_heavy_hit" => 0.50f,
//         "lancer_deflect_reflect" => 0.42f,
//         "lancer_tornado_rise" => 0.58f,
//         "lancer_dragoon_slam" => 1.10f,
//         "lancer_vortex_tick" => 0.20f,
// 
//         // Phantom
//         "phantom_blade_hit" => 0.18f,
//         "phantom_heavy_hit" => 0.32f,
//         "phantom_chakram_catch" => 0.16f,
//         "phantom_blood_slam" => 0.55f,
//         "phantom_shadow_slide" => 0.15f,
//         "phantom_shadow_whoosh" => 0.09f,
//         "phantom_shadow_hit" => 0.09f,
//         "phantom_kunai_fan" => 0.18f,
//         "phantom_eclipse_charge" => 0.50f,
//         "phantom_eclipse_explode" => 1.60f,
// 
//         // ChromaticPriest
//         "priest_sanctified_hit" => 0.20f,
//         "priest_fire_hit" => 0.30f,
//         "priest_water_slash" => 0.20f,
//         "priest_chromatic_hit" => 0.24f,
//         "priest_abyss_lash" => 0.20f,
//         "priest_lux_telegraph" => 0.85f,
//         "priest_lux_beam" => 2.20f,
//         "priest_lux_tick" => 0.12f,
// 
//         // Titan
//         "titan_vacuum_clap" => 0.45f,
//         "titan_heavy_hit" => 0.36f,
//         "titan_boulder_throw" => 0.30f,
//         "titan_aegis_stance" => 0.26f,
//         "titan_tackle_charge" => 0.30f,
//         "titan_heavy_whoosh" => 0.24f,
//         "titan_cataclysm_slam" => 1.70f,
// 
//         // Vesper
//         "vesper_bow_overwound" => 0.24f,
//         "vesper_ricochet_ping" => 0.18f,
//         "vesper_pylon_deploy" => 0.18f,
//         "vesper_pylon_lock" => 0.20f,
//         "vesper_shotgun_hit" => 0.20f,
//         "vesper_snare_fire" => 0.18f,
//         "vesper_snare_hit" => 0.24f,
//         "vesper_orrery_charge" => 0.55f,
//         "vesper_orrery_hit" => 1.50f,
//         "vesper_orrery_hit_charged" => 1.85f,
//         "vesper_orrery_beam" => 1.35f,
//         "vesper_orrery_beam_charged" => 1.50f,
// 
//         "ui_click" => 0.07f,
//         "ui_hit" => 0.14f,
//         "ui_locked" => 0.16f,
//         _ => 0.12f
//     };
// 
//     // =========================================================================
//     // Material Recipes
//     // =========================================================================
// 
//     private static void RecipeFistWhoosh(float[] buf, uint seed, float w)
//     {
//         MixDopplerNoise(
//             buf, seed,
//             startHz: Lerp(700f, 350f, w),
//             peakHz: Lerp(1500f, 700f, w),
//             endHz: Lerp(400f, 180f, w),
//             peakAt: 0.35f,
//             q: 0.75f,
//             gain: Lerp(0.55f, 0.72f, w),
//             attackSec: Lerp(0.006f, 0.015f, w),
//             decayExp: 2.2f
//         );
//         MixToneSweep(
//             buf,
//             startHz: Lerp(110f, 80f, w),
//             endHz: Lerp(70f, 45f, w),
//             gain: 0.10f + 0.18f * w,
//             attackSec: 0.012f,
//             decayExp: 2.4f,
//             wave: Waveform.Sine
//         );
//     }
// 
//     private static void RecipeFleshHit(float[] buf, uint seed, float w, float dur)
//     {
//         MixNoiseBurst(buf, seed, Lerp(3000f, 2000f, w), Lerp(0.42f, 0.55f, w), Lerp(0.008f, 0.014f, w));
//         MixToneSweep(
//             buf,
//             startHz: Lerp(170f, 120f, w),
//             endHz: Lerp(75f, 36f, w),
//             gain: Lerp(0.70f, 0.90f, w),
//             attackSec: 0.0008f,
//             decayExp: Lerp(3.4f, 1.8f, w),
//             wave: Waveform.Sine,
//             drive: 1.2f + 0.5f * w
//         );
//         MixFilteredNoise(
//             buf, seed + 1u,
//             startCutoffHz: Lerp(2200f, 1400f, w),
//             endCutoffHz: Lerp(500f, 180f, w),
//             qResonance: 0.7f,
//             gain: Lerp(0.40f, 0.60f, w),
//             attackSec: 0.0008f,
//             decayExp: Lerp(3.8f, 2.2f, w),
//             mode: NoiseFilterMode.LowPass,
//             pinkNoise: true
//         );
//         if (w > 0.6f)
//         {
//             MixToneSweep(buf, 190f, 110f, 0.30f, 0.0008f, 2.4f, Waveform.SoftSaw, 0f, dur * 0.5f, drive: 1.4f);
//         }
//     }
// 
//     private static void RecipeGauntletHit(float[] buf, uint seed, float w, float dur)
//     {
//         RecipeFleshHit(buf, seed, w, dur);
//         // Dull metal knuckle clunk (no long steel ring)
//         MixModalStrike(
//             buf,
//             baseHz: Lerp(430f, 250f, w),
//             ratios: new[] { 1f, 1.47f, 2.09f, 2.56f },
//             gains: new[] { 1f, 0.70f, 0.50f, 0.35f },
//             decaySec: new[] { Lerp(0.030f, 0.060f, w), 0.025f, 0.018f, 0.012f },
//             gain: 0.20f
//         );
//     }
// 
//     private static void RecipeBladeSwing(float[] buf, uint seed, float w, float b, float peakAtOverride = -1f)
//     {
//         float peakAt = peakAtOverride > 0f ? peakAtOverride : Lerp(0.30f, 0.45f, w);
//         MixDopplerNoise(
//             buf, seed,
//             startHz: Lerp(900f, 600f, w) * b,
//             peakHz: Lerp(2600f, 1500f, w) * b,
//             endHz: Lerp(1100f, 500f, w) * b,
//             peakAt: peakAt,
//             q: 0.90f,
//             gain: Lerp(0.58f, 0.70f, w),
//             attackSec: 0.004f,
//             decayExp: 2.4f
//         );
//         float dMs = Lerp(0.45f, 0.90f, w);
//         MixCombNoise(buf, seed + 1u, dMs, dMs * 1.25f, 0.45f, 6000f, 0.10f, 0.010f, 2.6f);
//         MixToneSweep(buf, Lerp(120f, 85f, w), Lerp(80f, 50f, w), 0.08f + 0.12f * w, 0.010f, 2.5f, Waveform.Sine);
//     }
// 
//     private static void RecipeBladeHit(float[] buf, uint seed, float w, float b, float ringScale = 1.0f)
//     {
//         MixNoiseBurst(buf, seed, Lerp(3600f, 2600f, w) * MathF.Min(b, 1.1f), 0.50f, 0.006f);
// 
//         float combMs = Lerp(0.55f, 1.05f, w) / MathF.Max(0.5f, b);
//         MixCombNoise(buf, seed + 1u, combMs, combMs * 1.15f, 0.60f, 6500f, Lerp(0.30f, 0.36f, w), 0.0008f, 3.0f, subDurationSec: Lerp(0.06f, 0.10f, w));
// 
//         MixToneSweep(buf, Lerp(160f, 115f, w), Lerp(70f, 38f, w), Lerp(0.60f, 0.82f, w), 0.0008f, Lerp(3.2f, 1.9f, w), Waveform.Sine, drive: 1.2f + 0.4f * w);
//         MixFilteredNoise(buf, seed + 2u, 1600f, 300f, 0.7f, 0.32f, 0.0008f, 3.4f, NoiseFilterMode.LowPass, pinkNoise: true);
// 
//         float d = Lerp(0.12f, 0.32f, w) * ringScale;
//         MixModalStrike(
//             buf,
//             baseHz: Lerp(1100f, 520f, w) * b,
//             ratios: new[] { 1f, 2.76f, 5.40f, 8.93f },
//             gains: new[] { 1f, 0.55f, 0.30f, 0.15f },
//             decaySec: new[] { d, 0.70f * d, 0.45f * d, 0.30f * d },
//             gain: 0.15f,
//             detuneHz: 2.5f,
//             delaySec: 0.002f
//         );
//     }
// 
//     private static void RecipeBluntHit(float[] buf, uint seed, float w, bool wood, float dur)
//     {
//         MixNoiseBurst(buf, seed, Lerp(2600f, 1800f, w), 0.50f, 0.010f);
//         MixToneSweep(buf, Lerp(150f, 105f, w), Lerp(62f, 30f, w), Lerp(0.75f, 0.95f, w), 0.0008f, Lerp(2.8f, 1.6f, w), Waveform.Sine, drive: 1.3f + 0.5f * w);
//         MixToneSweep(buf, Lerp(240f, 190f, w), Lerp(130f, 95f, w), 0.25f + 0.20f * w, 0.0008f, 2.3f, Waveform.SoftSaw, 0f, dur * 0.45f, drive: 1.4f);
// 
//         float baseHz = Lerp(300f, 170f, w);
//         if (wood)
//         {
//             MixModalStrike(buf, baseHz * 1.3f, new[] { 1f, 2.57f, 4.21f }, new[] { 1f, 0.50f, 0.25f }, new[] { 0.03f, 0.02f, 0.012f }, 0.22f);
//         }
//         else
//         {
//             MixModalStrike(buf, baseHz, new[] { 1f, 1.59f, 2.14f, 2.83f }, new[] { 1f, 0.60f, 0.40f, 0.25f }, new[] { Lerp(0.08f, 0.16f, w), 0.06f, 0.04f, 0.03f }, 0.22f);
//         }
// 
//         MixFilteredNoise(buf, seed + 1u, 1800f, 150f, 0.7f, 0.55f, 0.0008f, 2.2f, NoiseFilterMode.LowPass, pinkNoise: true);
//         if (w > 0.7f)
//         {
//             MixDebris(buf, seed + 2u, 90f, 2.0f, 4f, 25f, 250f, 2200f, 0.25f, subDurationSec: dur * 0.6f);
//         }
//     }
// 
//     private static void RecipeBlock(float[] buf, uint seed, bool metal)
//     {
//         MixNoiseBurst(buf, seed, 2400f, 0.55f, 0.006f);
//         if (metal)
//         {
//             MixModalStrike(buf, 520f, new[] { 1f, 2.76f, 5.40f }, new[] { 1f, 0.50f, 0.25f }, new[] { 0.045f, 0.03f, 0.018f }, 0.40f);
//         }
//         else
//         {
//             MixModalStrike(buf, 340f, new[] { 1f, 2.32f, 4.25f }, new[] { 1f, 0.50f, 0.25f }, new[] { 0.045f, 0.03f, 0.018f }, 0.40f);
//         }
//         MixToneSweep(buf, 240f, 150f, 0.32f, 0.0008f, 4.2f, Waveform.Square, 0f, 0.05f);
//     }
// 
//     private static void RecipeExplosion(float[] buf, uint seed, float s, float brightness = 1.0f, float crackle = 0f)
//     {
//         float dur = buf.Length / (float)SampleRate;
// 
//         // 1. Immediate Crack
//         MixNoiseBurst(buf, seed, 4500f * brightness, 0.65f, 0.012f);
//         MixFilteredNoise(buf, seed + 1u, 6000f, 900f, 0.7f, 0.45f, 0.0005f, 6.0f, NoiseFilterMode.LowPass, pinkNoise: false, subDurationSec: 0.05f);
// 
//         // 2. Wobbling Sub-Boom
//         MixWobbleSub(buf, seed + 2u, Lerp(95f, 75f, s), Lerp(40f, 26f, s), 0.08f, 7f, 0.85f, 0.001f, Lerp(1.8f, 1.1f, s), 1.6f);
// 
//         // 3. Chaotic Random-Walk Brown Roar
//         MixRumble(buf, seed + 3u, Lerp(700f, 420f, s), Lerp(0.60f, 0.78f, s), 0.003f, Lerp(1.6f, 1.0f, s), 5f, 22f, 0.55f, 2.2f);
// 
//         // 4. Low-Passed Pink Fire/Blast Body
//         MixFilteredNoise(buf, seed + 4u, 2400f * brightness, 220f, 0.7f, 0.50f, 0.001f, 2.0f, NoiseFilterMode.LowPass, pinkNoise: true, crackleChance: crackle);
// 
//         // 5. Granular Debris
//         MixDebris(buf, seed + 5u, Lerp(140f, 260f, s), 1.6f, 3f, 35f, 180f, 3200f * brightness, Lerp(0.30f, 0.40f, s), delaySec: 0.01f);
// 
//         // 6. Enuma Elish Tier Layers (space tear, swirling vortex, rolling aftershocks)
//         if (s >= 0.7f)
//         {
//             MixCombNoise(buf, seed + 6u, 1.5f, 12.0f, 0.72f, 3500f, 0.30f, 0.040f, 1.3f, delaySec: 0.03f);
//             MixVortex(buf, seed + 7u, 250f, 1400f * brightness, 9.0f, 2.5f, 1.1f, 0.38f, 0.080f, 1.2f, delaySec: 0.05f);
//             MixWobbleSub(buf, seed + 8u, 70f, 30f, 0.12f, 5f, 0.45f, 0.002f, 2.0f, 1.5f, delaySec: dur * 0.18f, subDurationSec: dur * 0.35f);
//             MixWobbleSub(buf, seed + 9u, 70f, 30f, 0.12f, 5f, 0.32f, 0.002f, 2.0f, 1.5f, delaySec: dur * 0.38f, subDurationSec: dur * 0.35f);
//         }
//     }
// 
//     private static void RecipeCharge(float[] buf, uint seed, float w, float dur)
//     {
//         MixVortex(buf, seed, 200f, Lerp(800f, 1100f, w), 4f, 14f, 1.0f, 0.50f, dur * 0.6f, 0.6f, riseFactor: 1.8f);
//         MixRumble(buf, seed + 1u, 400f, 0.45f, dur * 0.5f, 0.6f, 4f, 12f, 0.4f, 1.8f);
//         MixWobbleSub(buf, seed + 2u, 45f, 70f, 0.10f, 4f, 0.40f, dur * 0.4f, 0.7f, 1.3f);
//     }
// 
//     private static void MixTick(float[] buf, float baseHz, float gain, float delaySec)
//     {
//         MixModalStrike(buf, baseHz, new[] { 1f, 2.4f }, new[] { 1f, 0.5f }, new[] { 0.020f, 0.012f }, gain, delaySec: delaySec);
//     }
// 
//     private static void MixSplat(float[] buf, uint seed, float grainsPerSec, float gain, float subDurationSec)
//     {
//         MixDebris(buf, seed, grainsPerSec, 4.0f, 2f, 10f, 300f, 1200f, gain, subDurationSec: subDurationSec);
//     }
// 
//     // =========================================================================
//     // Core DSP Synthesis Primitives
//     // =========================================================================
// 
//     private static float SampleWaveform(Waveform wave, float phase)
//     {
//         float wrapped = phase / MathF.Tau;
//         wrapped -= MathF.Floor(wrapped);
// 
//         return wave switch
//         {
//             Waveform.Sine => MathF.Sin(phase),
//             Waveform.Triangle => 1f - 4f * MathF.Abs(wrapped - 0.5f),
//             Waveform.SoftSaw => MathF.Sin(phase) + 0.48f * MathF.Sin(phase * 2f) + 0.24f * MathF.Sin(phase * 3f),
//             Waveform.Square => MathF.Tanh(2.2f * MathF.Sin(phase)),
//             _ => MathF.Sin(phase)
//         };
//     }
// 
//     private static void MixToneSweep(
//         float[] buf,
//         float startHz,
//         float endHz,
//         float gain,
//         float attackSec,
//         float decayExp,
//         Waveform wave,
//         float delaySec = 0f,
//         float subDurationSec = 0f,
//         float drive = 1.0f)
//     {
//         startHz = MathF.Max(1f, startHz);
//         endHz = MathF.Max(1f, endHz);
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         float phase = 0f;
//         float ratio = endHz / startHz;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float normDrive = drive > 1.01f ? MathF.Tanh(drive) : 1f;
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float freq = startHz * MathF.Pow(ratio, t);
//             phase += (MathF.Tau * freq) / SampleRate;
// 
//             float sample = SampleWaveform(wave, phase);
//             if (drive > 1.01f)
//             {
//                 sample = MathF.Tanh(sample * drive) / normDrive;
//             }
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += sample * attack * decay * gain;
//         }
//     }
// 
//     private static void MixFilteredNoise(
//         float[] buf,
//         uint seed,
//         float startCutoffHz,
//         float endCutoffHz,
//         float qResonance,
//         float gain,
//         float attackSec,
//         float decayExp,
//         NoiseFilterMode mode,
//         bool pinkNoise = false,
//         float delaySec = 0f,
//         float subDurationSec = 0f,
//         float lfoHz = 0f,
//         float lfoDepth = 0f,
//         float crackleChance = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float safeStartHz = MathF.Max(20f, startCutoffHz);
//         float hzRatio = MathF.Max(20f, endCutoffHz) / safeStartHz;
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             float src = white;
// 
//             if (pinkNoise)
//             {
//                 b0 = 0.99765f * b0 + white * 0.0990460f;
//                 b1 = 0.96300f * b1 + white * 0.2965164f;
//                 b2 = 0.57000f * b2 + white * 1.0526913f;
//                 src = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
//             }
// 
//             if (crackleChance > 0f && rng.NextFloat() < crackleChance)
//             {
//                 src += ((rng.NextFloat() * 2f) - 1f) * 1.65f;
//             }
// 
//             float cutoff = safeStartHz * MathF.Pow(hzRatio, t);
//             svf.Step(src, cutoff, qResonance, out float lp, out float bp, out float hp);
// 
//             float shaped = mode switch
//             {
//                 NoiseFilterMode.BandPass => bp,
//                 NoiseFilterMode.HighPass => hp,
//                 _ => lp
//             };
// 
//             float lfoMod = 1f;
//             if (lfoHz > 0f && lfoDepth > 0f)
//             {
//                 float timeSec = i / (float)SampleRate;
//                 lfoMod = 1f - (lfoDepth * 0.5f) + (lfoDepth * 0.5f) * MathF.Sin(MathF.Tau * lfoHz * timeSec);
//             }
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += shaped * lfoMod * attack * decay * gain;
//         }
//     }
// 
//     private static void MixNoiseBurst(
//         float[] buf,
//         uint seed,
//         float centerHz,
//         float gain,
//         float durSec = 0.008f,
//         float delaySec = 0f)
//     {
//         float safeCenter = Math.Clamp(centerHz, 120f, 4500f);
//         MixFilteredNoise(
//             buf,
//             seed,
//             startCutoffHz: safeCenter,
//             endCutoffHz: safeCenter * 0.6f,
//             qResonance: 0.7f,
//             gain: gain,
//             attackSec: 0.0005f,
//             decayExp: 3.0f,
//             mode: NoiseFilterMode.LowPass,
//             pinkNoise: false,
//             delaySec: delaySec,
//             subDurationSec: durSec
//         );
//     }
// 
//     private static void MixModalStrike(
//         float[] buf,
//         float baseHz,
//         float[] ratios,
//         float[] gains,
//         float[] decaySec,
//         float gain,
//         float detuneHz = 0f,
//         float delaySec = 0f,
//         float attackSec = 0.0005f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int maxLen = buf.Length - startIdx;
//         if (maxLen <= 0) return;
// 
//         int modeCount = Math.Min(ratios.Length, Math.Min(gains.Length, decaySec.Length));
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float maxFreq = SampleRate * 0.45f;
//         float detuneNorm = detuneHz > 0f ? (1f / 1.5f) : 1f;
// 
//         for (int k = 0; k < modeCount; k++)
//         {
//             float freq1 = baseHz * ratios[k];
//             if (freq1 <= 0f || freq1 > maxFreq) continue;
// 
//             float g = gains[k] * gain * detuneNorm;
//             float tau = MathF.Max(0.002f, decaySec[k]);
//             float decayPerSample = MathF.Exp(-1f / (tau * SampleRate));
// 
//             float freq2 = freq1 + detuneHz * ratios[k];
//             bool hasDetune = detuneHz > 0f && freq2 <= maxFreq;
// 
//             float phase1 = 0f;
//             float phase2 = 0f;
//             float dPhase1 = (MathF.Tau * freq1) / SampleRate;
//             float dPhase2 = (MathF.Tau * freq2) / SampleRate;
//             float env = 1f;
// 
//             for (int i = 0; i < maxLen && env >= 0.001f; i++)
//             {
//                 phase1 += dPhase1;
//                 float s = MathF.Sin(phase1);
//                 if (hasDetune)
//                 {
//                     phase2 += dPhase2;
//                     s += 0.5f * MathF.Sin(phase2);
//                 }
// 
//                 float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//                 buf[startIdx + i] += s * env * attack * g;
//                 env *= decayPerSample;
//             }
//         }
//     }
// 
//     private static void MixCombNoise(
//         float[] buf,
//         uint seed,
//         float delayStartMs,
//         float delayEndMs,
//         float feedback,
//         float lpHz,
//         float gain,
//         float attackSec,
//         float decayExp,
//         float delaySec = 0f,
//         float subDurationSec = 0f,
//         bool pink = true)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         float fb = Math.Clamp(feedback, 0f, 0.79f);
//         float maxMs = MathF.Max(0.1f, MathF.Max(delayStartMs, delayEndMs));
//         float minMs = MathF.Max(0.1f, MathF.Min(delayStartMs, delayEndMs));
//         int ringLen = (int)MathF.Ceiling(maxMs * SampleRate / 1000f) + 4;
//         float[] ring = new float[ringLen];
//         int writeIdx = 0;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         float lpState = 0f;
//         float rc = 1f / (MathF.Tau * Math.Clamp(lpHz, 60f, SampleRate * 0.42f));
//         float dt = 1f / SampleRate;
//         float lpAlpha = dt / (rc + dt);
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float startMsSafe = MathF.Max(minMs, delayStartMs);
//         float msRatio = MathF.Max(minMs, delayEndMs) / startMsSafe;
//         float outScale = 1f - fb;
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             float x = white;
//             if (pink)
//             {
//                 b0 = 0.99765f * b0 + white * 0.0990460f;
//                 b1 = 0.96300f * b1 + white * 0.2965164f;
//                 b2 = 0.57000f * b2 + white * 1.0526913f;
//                 x = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
//             }
// 
//             float curDelayMs = startMsSafe * MathF.Pow(msRatio, t);
//             float delaySamples = Math.Clamp(curDelayMs * SampleRate / 1000f, 1f, ringLen - 2f);
//             float readPos = writeIdx - delaySamples;
//             if (readPos < 0f) readPos += ringLen;
//             int idx0 = (int)readPos;
//             int idx1 = (idx0 + 1) % ringLen;
//             float frac = readPos - idx0;
//             float delayed = ring[idx0] + (ring[idx1] - ring[idx0]) * frac;
// 
//             float y = x + fb * delayed;
//             lpState += lpAlpha * (y - lpState);
//             ring[writeIdx] = Math.Clamp(lpState, -4f, 4f);
//             writeIdx = (writeIdx + 1) % ringLen;
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += lpState * outScale * attack * decay * gain;
//         }
//     }
// 
//     private static void MixDopplerNoise(
//         float[] buf,
//         uint seed,
//         float startHz,
//         float peakHz,
//         float endHz,
//         float peakAt,
//         float q,
//         float gain,
//         float attackSec,
//         float decayExp,
//         NoiseFilterMode mode = NoiseFilterMode.BandPass,
//         bool pink = true,
//         float delaySec = 0f,
//         float subDurationSec = 0f,
//         float crackleChance = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float pAt = Math.Clamp(peakAt, 0.05f, 0.95f);
//         float sHz = MathF.Max(20f, startHz);
//         float pkHz = MathF.Max(20f, peakHz);
//         float eHz = MathF.Max(20f, endHz);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             float src = white;
// 
//             if (pink)
//             {
//                 b0 = 0.99765f * b0 + white * 0.0990460f;
//                 b1 = 0.96300f * b1 + white * 0.2965164f;
//                 b2 = 0.57000f * b2 + white * 1.0526913f;
//                 src = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
//             }
// 
//             if (crackleChance > 0f && rng.NextFloat() < crackleChance)
//             {
//                 src += ((rng.NextFloat() * 2f) - 1f) * 1.65f;
//             }
// 
//             float cutoff;
//             float shapeEnv;
//             if (t < pAt)
//             {
//                 float u = t / pAt;
//                 cutoff = sHz * MathF.Pow(pkHz / sHz, u);
//                 shapeEnv = MathF.Pow(u, 1.5f);
//             }
//             else
//             {
//                 float u = (t - pAt) / (1f - pAt);
//                 cutoff = pkHz * MathF.Pow(eHz / pkHz, u);
//                 shapeEnv = MathF.Pow(Math.Max(0f, 1f - u), decayExp);
//             }
// 
//             float attackLimit = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float env = MathF.Min(attackLimit, shapeEnv);
//             // Allow peak shape to reach full amplitude once past attackSec
//             if (i >= safeAttackSamples)
//             {
//                 env = shapeEnv;
//             }
// 
//             svf.Step(src, cutoff, q, out float lp, out float bp, out float hp);
//             float shaped = mode switch
//             {
//                 NoiseFilterMode.BandPass => bp,
//                 NoiseFilterMode.HighPass => hp,
//                 _ => lp
//             };
// 
//             buf[startIdx + i] += shaped * env * gain;
//         }
//     }
// 
//     private static void MixDebris(
//         float[] buf,
//         uint seed,
//         float grainsPerSec,
//         float densityDecayExp,
//         float minGrainMs,
//         float maxGrainMs,
//         float minHz,
//         float maxHz,
//         float gain,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float safeMinHz = MathF.Max(40f, minHz);
//         float hzRatio = MathF.Max(safeMinHz, maxHz) / safeMinHz;
//         float attackSamples = MathF.Max(1f, 0.0003f * SampleRate);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float density = MathF.Pow(Math.Max(0f, 1f - t), densityDecayExp);
//             float prob = (grainsPerSec * density) / SampleRate;
//             if (rng.NextFloat() >= prob)
//                 continue;
// 
//             float durMs = Lerp(minGrainMs, maxGrainMs, rng.NextFloat());
//             int grainLen = Math.Min(length - i, Math.Max(4, (int)(durMs * SampleRate / 1000f)));
//             float grainHz = safeMinHz * MathF.Pow(hzRatio, rng.NextFloat());
//             float grainGain = gain * (0.3f + 0.7f * rng.NextFloat()) * MathF.Sqrt(MathF.Max(0.05f, density));
// 
//             Svf grainSvf = default;
//             for (int g = 0; g < grainLen; g++)
//             {
//                 float w = (rng.NextFloat() * 2f) - 1f;
//                 grainSvf.Step(w, grainHz, 0.8f, out _, out float bp, out _);
//                 float gAttack = Math.Clamp(g / attackSamples, 0f, 1f);
//                 float gEnv = gAttack * MathF.Exp(-6f * (g / (float)grainLen));
//                 buf[startIdx + i + g] += bp * gEnv * grainGain;
//             }
//         }
//     }
// 
//     private static void MixRumble(
//         float[] buf,
//         uint seed,
//         float lpHz,
//         float gain,
//         float attackSec,
//         float decayExp,
//         float amRateMin,
//         float amRateMax,
//         float amDepth,
//         float drive,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         Svf svf = default;
//         float brown = 0f;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
// 
//         int holdLeft = 0;
//         float amTarget = 1f;
//         float amSmooth = 1f;
//         float rcAm = 1f / (MathF.Tau * 30f);
//         float dt = 1f / SampleRate;
//         float amAlpha = dt / (rcAm + dt);
//         float normDrive = drive > 1.01f ? MathF.Tanh(drive) : 1f;
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             brown = Math.Clamp(0.995f * brown + white * 0.1f, -1.5f, 1.5f);
// 
//             svf.Step(brown * 3f, lpHz, 0.7f, out float lp, out _, out _);
// 
//             if (holdLeft <= 0)
//             {
//                 float rate = Lerp(amRateMin, amRateMax, rng.NextFloat());
//                 holdLeft = Math.Max(1, (int)(SampleRate / MathF.Max(0.5f, rate)));
//                 amTarget = 1f - amDepth * rng.NextFloat();
//             }
//             holdLeft--;
//             amSmooth += amAlpha * (amTarget - amSmooth);
// 
//             float driven = drive > 1.01f ? MathF.Tanh(drive * lp) / normDrive : lp;
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += driven * amSmooth * attack * decay * gain;
//         }
//     }
// 
//     private static void MixWobbleSub(
//         float[] buf,
//         uint seed,
//         float startHz,
//         float endHz,
//         float wobbleDepth,
//         float wobbleRate,
//         float gain,
//         float attackSec,
//         float decayExp,
//         float drive,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         startHz = MathF.Max(1f, startHz);
//         endHz = MathF.Max(1f, endHz);
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float phase = 0f;
//         float ratio = endHz / startHz;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
//         float normDrive = drive > 1.01f ? MathF.Tanh(drive) : 1f;
// 
//         int holdLeft = 0;
//         float wTarget = 0f;
//         float wSmooth = 0f;
//         float rcW = 1f / (MathF.Tau * MathF.Max(1f, wobbleRate * 2.5f));
//         float dt = 1f / SampleRate;
//         float wAlpha = dt / (rcW + dt);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             if (holdLeft <= 0)
//             {
//                 holdLeft = Math.Max(1, (int)(SampleRate / MathF.Max(0.5f, wobbleRate)));
//                 wTarget = (rng.NextFloat() * 2f) - 1f;
//             }
//             holdLeft--;
//             wSmooth += wAlpha * (wTarget - wSmooth);
// 
//             float freq = startHz * MathF.Pow(ratio, t) * (1f + wobbleDepth * wSmooth);
//             phase += (MathF.Tau * MathF.Max(5f, freq)) / SampleRate;
// 
//             float s = MathF.Sin(phase);
//             if (drive > 1.01f)
//             {
//                 s = MathF.Tanh(s * drive) / normDrive;
//             }
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += s * attack * decay * gain;
//         }
//     }
// 
//     private static void MixVortex(
//         float[] buf,
//         uint seed,
//         float minHz,
//         float maxHz,
//         float swirlStartHz,
//         float swirlEndHz,
//         float q,
//         float gain,
//         float attackSec,
//         float decayExp,
//         float riseFactor = 1.0f,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
// 
//         float swirlPhase = 0f;
//         float sStart = MathF.Max(0.2f, swirlStartHz);
//         float sRatio = MathF.Max(0.2f, swirlEndHz) / sStart;
//         float safeMin = MathF.Max(20f, minHz);
//         float safeMax = MathF.Max(safeMin, maxHz);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             b0 = 0.99765f * b0 + white * 0.0990460f;
//             b1 = 0.96300f * b1 + white * 0.2965164f;
//             b2 = 0.57000f * b2 + white * 1.0526913f;
//             float pink = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
// 
//             float swirlRate = sStart * MathF.Pow(sRatio, t);
//             swirlPhase += (MathF.Tau * swirlRate) / SampleRate;
// 
//             float rise = MathF.Pow(MathF.Max(0.2f, riseFactor), t);
//             float lo = safeMin * rise;
//             float hi = safeMax * rise;
//             float lfoU = 0.5f + 0.5f * MathF.Sin(swirlPhase);
//             float cutoff = lo * MathF.Pow(hi / MathF.Max(20f, lo), lfoU);
// 
//             svf.Step(pink, cutoff, q, out _, out float bp, out _);
// 
//             float spinAmp = 0.75f + 0.25f * MathF.Cos(swirlPhase);
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += bp * spinAmp * attack * decay * gain;
//         }
//     }
// 
//     private static void MixFmBell(
//         float[] buf,
//         float baseHz,
//         float modRatio,
//         float modIndex,
//         float gain,
//         float decayExp,
//         float delaySec = 0f,
//         float attackSec = 0.002f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         float carrierPhase = 0f;
//         float modPhase = 0f;
//         float modHz = baseHz * modRatio;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             carrierPhase += (MathF.Tau * baseHz) / SampleRate;
//             modPhase += (MathF.Tau * modHz) / SampleRate;
// 
//             float modEnv = MathF.Pow(Math.Max(0f, 1f - t), decayExp * 1.4f);
//             float carrierEnv = Math.Clamp(i / safeAttackSamples, 0f, 1f) * MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             float sample = MathF.Sin(carrierPhase + (modIndex * modEnv * MathF.Sin(modPhase)));
//             buf[startIdx + i] += sample * carrierEnv * gain;
//         }
//     }
// 
//     private static void MixRingMod(
//         float[] buf,
//         float startCarrierHz,
//         float endCarrierHz,
//         float modHz,
//         float gain,
//         float attackSec,
//         float decayExp,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         startCarrierHz = MathF.Max(1f, startCarrierHz);
//         endCarrierHz = MathF.Max(1f, endCarrierHz);
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         float carrierPhase = 0f;
//         float modPhase = 0f;
//         float ratio = endCarrierHz / startCarrierHz;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float freq = startCarrierHz * MathF.Pow(ratio, t);
//             carrierPhase += (MathF.Tau * freq) / SampleRate;
//             modPhase += (MathF.Tau * modHz) / SampleRate;
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             float sample = MathF.Sin(carrierPhase) * MathF.Sin(modPhase);
//             buf[startIdx + i] += sample * attack * decay * gain;
//         }
//     }
// 
//     private static void MixBitCrushedSweep(
//         float[] buf,
//         float startHz,
//         float endHz,
//         int holdSamples,
//         float gain,
//         float attackSec,
//         float decayExp,
//         Waveform wave,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         startHz = MathF.Max(1f, startHz);
//         endHz = MathF.Max(1f, endHz);
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         int step = Math.Max(2, holdSamples);
//         float phase = 0f;
//         float held = 0f;
//         float ratio = endHz / startHz;
//         float safeAttackSamples = MathF.Max(1f, attackSec * SampleRate);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float t = i / (float)length;
//             float freq = startHz * MathF.Pow(ratio, t);
//             phase += (MathF.Tau * freq) / SampleRate;
// 
//             if (i % step == 0)
//             {
//                 held = SampleWaveform(wave, phase);
//             }
// 
//             float attack = Math.Clamp(i / safeAttackSamples, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - t), decayExp);
//             buf[startIdx + i] += held * attack * decay * gain;
//         }
//     }
// 
//     private static void MixArpeggio(
//         float[] buf,
//         float[] freqsHz,
//         float stepSec,
//         float gain,
//         float decayExp,
//         Waveform wave = Waveform.Sine)
//     {
//         for (int n = 0; n < freqsHz.Length; n++)
//         {
//             MixToneSweep(
//                 buf,
//                 startHz: freqsHz[n],
//                 endHz: freqsHz[n] * 1.005f,
//                 gain: gain * (1f - n * 0.08f),
//                 attackSec: 0.003f,
//                 decayExp: decayExp,
//                 wave: wave,
//                 delaySec: n * stepSec
//             );
//         }
//     }
// 
//     /// <summary>
//     /// Layered glassy fractures and cascading shard tinkles for block-break shattering.
//     /// </summary>
//     private static void MixGlassShards(
//         float[] buf,
//         uint seed,
//         int shardCount,
//         float minHz,
//         float maxHz,
//         float spreadSec,
//         float gain,
//         float delaySec = 0f)
//     {
//         int baseIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         if (baseIdx >= buf.Length || shardCount <= 0) return;
// 
//         var rng = Rng(seed);
//         float safeMin = MathF.Max(180f, minHz);
//         float safeMax = MathF.Max(safeMin + 40f, maxHz);
// 
//         for (int s = 0; s < shardCount; s++)
//         {
//             // First 3 shards trigger at 0-3ms so the break has a crisp <5ms glass fracture onset.
//             float tNorm = s / (float)Math.Max(1, shardCount - 1);
//             float offsetSec = s < 3
//                 ? s * 0.0012f
//                 : MathF.Pow(tNorm, 1.55f) * spreadSec + rng.NextFloat() * 0.014f;
// 
//             int idx = Math.Clamp(baseIdx + (int)(offsetSec * SampleRate), 0, buf.Length - 1);
//             float f1 = safeMin * MathF.Pow(safeMax / safeMin, rng.NextFloat());
//             float inharm = Lerp(2.18f, 2.67f, rng.NextFloat());
//             float f2 = MathF.Min(f1 * inharm, 4200f);
//             float shardDur = Lerp(0.032f, 0.095f, rng.NextFloat());
//             int len = Math.Min(buf.Length - idx, Math.Max(8, (int)(shardDur * SampleRate)));
// 
//             float shardGain = (s < 3 ? 1.0f : Lerp(0.35f, 0.85f, 1f - tNorm * 0.65f)) * gain / MathF.Sqrt(MathF.Max(1f, shardCount * 0.28f));
//             float ph1 = 0f, ph2 = 0f;
//             float crackEnvSamples = MathF.Max(1f, 0.002f * SampleRate);
// 
//             for (int i = 0; i < len; i++)
//             {
//                 float u = i / (float)len;
//                 ph1 += (MathF.Tau * f1) / SampleRate;
//                 ph2 += (MathF.Tau * f2) / SampleRate;
// 
//                 float env1 = MathF.Exp(-u * 5.2f);
//                 float env2 = MathF.Exp(-u * 8.5f);
//                 float click = i < crackEnvSamples ? ((rng.NextFloat() * 2f) - 1f) * (1f - i / crackEnvSamples) * 0.55f : 0f;
//                 float ping = MathF.Sin(ph1) * env1 * 0.72f + MathF.Sin(ph2) * env2 * 0.28f;
//                 float fadeIn = Math.Clamp(i / (0.0005f * SampleRate), 0f, 1f);
//                 buf[idx + i] += (ping + click) * fadeIn * shardGain;
//             }
//         }
//     }
// 
//     /// <summary>
//     /// Rapid snapping high-voltage arcs for beam travel and overdrive discharges.
//     /// </summary>
//     private static void MixElectricZaps(
//         float[] buf,
//         uint seed,
//         int zapCount,
//         float minHz,
//         float maxHz,
//         float spanSec,
//         float gain,
//         float delaySec = 0f)
//     {
//         int baseIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         if (baseIdx >= buf.Length || zapCount <= 0) return;
// 
//         var rng = Rng(seed);
//         float safeMin = MathF.Max(120f, minHz);
//         float safeMax = MathF.Max(safeMin + 50f, maxHz);
// 
//         for (int z = 0; z < zapCount; z++)
//         {
//             float baseT = z / (float)Math.Max(1, zapCount);
//             float jitter = z == 0 ? 0f : rng.NextFloat() * (spanSec / MathF.Max(1f, zapCount));
//             int idx = Math.Clamp(baseIdx + (int)((baseT * spanSec + jitter) * SampleRate), 0, buf.Length - 1);
// 
//             float zapDur = Lerp(0.022f, 0.052f, rng.NextFloat());
//             int len = Math.Min(buf.Length - idx, Math.Max(8, (int)(zapDur * SampleRate)));
//             float zStartHz = Lerp(safeMin * 1.4f, safeMax, rng.NextFloat());
//             float zEndHz = zStartHz * Lerp(0.28f, 0.52f, rng.NextFloat());
//             float modHz = Lerp(95f, 240f, rng.NextFloat());
// 
//             float phase = 0f, modPhase = 0f;
//             Svf svf = default;
//             float amp = gain * Lerp(0.65f, 1.0f, rng.NextFloat());
// 
//             for (int i = 0; i < len; i++)
//             {
//                 float u = i / (float)len;
//                 float freq = zStartHz * MathF.Pow(zEndHz / zStartHz, u);
//                 phase += (MathF.Tau * freq) / SampleRate;
//                 modPhase += (MathF.Tau * modHz) / SampleRate;
// 
//                 float raw = SampleWaveform(Waveform.SoftSaw, phase + 1.15f * MathF.Sin(modPhase));
//                 float noise = (rng.NextFloat() * 2f) - 1f;
//                 svf.Step(noise, Lerp(1900f, 700f, u), 0.90f, out _, out float bp, out _);
// 
//                 float attack = Math.Clamp(i / (0.0008f * SampleRate), 0f, 1f);
//                 float env = MathF.Pow(Math.Max(0f, 1f - u), 1.9f);
//                 buf[idx + i] += (raw * 0.65f + bp * 0.45f) * attack * env * amp;
//             }
//         }
//     }
// 
//     /// <summary>
//     /// Exponential inward gravity suction ("vacuum" effect) surging from quiet into a dense pull.
//     /// </summary>
//     private static void MixGravityVacuum(
//         float[] buf,
//         uint seed,
//         float startCutoffHz,
//         float endCutoffHz,
//         float startSubHz,
//         float endSubHz,
//         float expCurve,
//         float q,
//         float gain,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float subPhase = 0f;
//         float safeStartCut = MathF.Max(40f, startCutoffHz);
//         float safeEndCut = MathF.Max(40f, endCutoffHz);
//         float safeStartSub = MathF.Max(18f, startSubHz);
//         float safeEndSub = MathF.Max(18f, endSubHz);
//         float k = MathF.Max(1.0f, expCurve);
//         float expDenom = MathF.Exp(k) - 1f;
//         int tailFade = Math.Min(length, Math.Max(8, (int)(0.006f * SampleRate)));
// 
//         for (int i = 0; i < length; i++)
//         {
//             float u = i / (float)length;
//             float expEnv = (MathF.Exp(k * u) - 1f) / expDenom;
//             float endFade = i >= length - tailFade ? (length - i) / (float)tailFade : 1f;
//             float env = expEnv * endFade;
// 
//             float white = (rng.NextFloat() * 2f) - 1f;
//             b0 = 0.99765f * b0 + white * 0.0990460f;
//             b1 = 0.96300f * b1 + white * 0.2965164f;
//             b2 = 0.57000f * b2 + white * 1.0526913f;
//             float pink = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
// 
//             float cutoff = safeStartCut * MathF.Pow(safeEndCut / safeStartCut, MathF.Pow(u, 0.85f));
//             svf.Step(pink, cutoff, q, out float lp, out float bp, out _);
// 
//             float subFreq = safeStartSub * MathF.Pow(safeEndSub / safeStartSub, u * u);
//             subPhase += (MathF.Tau * subFreq) / SampleRate;
//             float sub = MathF.Sin(subPhase);
// 
//             buf[startIdx + i] += (bp * 0.65f + lp * 0.35f + sub * 0.70f) * env * gain;
//         }
//     }
// 
//     /// <summary>
//     /// Long gravitational distortion tail with square-root pitch recovery and quadratic pulse deceleration.
//     /// </summary>
//     private static void MixGravityAfterframes(
//         float[] buf,
//         uint seed,
//         float startSubHz,
//         float endSubHz,
//         float lpStartHz,
//         float lpEndHz,
//         float pulseStartHz,
//         float pulseEndHz,
//         float gain,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float subPhase = 0f, pulsePhase = 0f;
//         float safeStartSub = MathF.Max(18f, startSubHz);
//         float safeEndSub = MathF.Max(18f, endSubHz);
//         float safeLpStart = MathF.Max(50f, lpStartHz);
//         float safeLpEnd = MathF.Max(50f, lpEndHz);
//         int attackSamples = Math.Max(1, (int)(0.020f * SampleRate));
// 
//         for (int i = 0; i < length; i++)
//         {
//             float u = i / (float)length;
//             float sqrtU = MathF.Sqrt(u);
//             float quadU = u * u;
// 
//             float subHz = safeStartSub + (safeEndSub - safeStartSub) * sqrtU;
//             subPhase += (MathF.Tau * subHz) / SampleRate;
// 
//             float pulseHz = pulseStartHz + (pulseEndHz - pulseStartHz) * quadU;
//             pulsePhase += (MathF.Tau * MathF.Max(0.4f, pulseHz)) / SampleRate;
//             float pulse = 0.65f + 0.35f * MathF.Sin(pulsePhase);
// 
//             float white = (rng.NextFloat() * 2f) - 1f;
//             b0 = 0.99765f * b0 + white * 0.0990460f;
//             b1 = 0.96300f * b1 + white * 0.2965164f;
//             b2 = 0.57000f * b2 + white * 1.0526913f;
//             float pink = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
// 
//             float lpHz = safeLpStart * MathF.Pow(safeLpEnd / safeLpStart, sqrtU);
//             svf.Step(pink, lpHz, 0.95f, out float lp, out float bp, out _);
// 
//             float attack = Math.Clamp(i / (float)attackSamples, 0f, 1f);
//             float tail = MathF.Pow(Math.Max(0f, 1f - quadU * 0.96f), 1.35f) * (1f - u * 0.45f);
//             float sig = MathF.Sin(subPhase) * 0.62f + (lp * 0.50f + bp * 0.35f);
//             buf[startIdx + i] += sig * pulse * attack * tail * gain;
//         }
//     }
// 
//     /// <summary>
//     /// Long turbulent airflow eddy tail ("afterframes") for wind and spear motions.
//     /// </summary>
//     private static void MixWindAfterframe(
//         float[] buf,
//         uint seed,
//         float startHz,
//         float endHz,
//         float gustRateHz,
//         float q,
//         float gain,
//         float attackSec = 0.025f,
//         float decayExp = 1.35f,
//         float delaySec = 0f,
//         float subDurationSec = 0f)
//     {
//         int startIdx = Math.Clamp((int)(delaySec * SampleRate), 0, buf.Length);
//         int length = subDurationSec > 0f
//             ? Math.Min(buf.Length - startIdx, Math.Max(1, (int)(subDurationSec * SampleRate)))
//             : buf.Length - startIdx;
//         if (length <= 0) return;
// 
//         var rng = Rng(seed);
//         float b0 = 0f, b1 = 0f, b2 = 0f;
//         Svf svf = default;
//         float gustPhase = 0f;
//         float safeStart = MathF.Max(40f, startHz);
//         float safeEnd = MathF.Max(40f, endHz);
//         float safeAttack = MathF.Max(1f, attackSec * SampleRate);
// 
//         for (int i = 0; i < length; i++)
//         {
//             float u = i / (float)length;
//             float white = (rng.NextFloat() * 2f) - 1f;
//             b0 = 0.99765f * b0 + white * 0.0990460f;
//             b1 = 0.96300f * b1 + white * 0.2965164f;
//             b2 = 0.57000f * b2 + white * 1.0526913f;
//             float pink = (b0 + b1 + b2 + white * 0.1848f) * 0.24f;
// 
//             float rate = gustRateHz * (1f - 0.55f * u);
//             gustPhase += (MathF.Tau * MathF.Max(0.4f, rate)) / SampleRate;
//             float eddy = 0.72f + 0.28f * MathF.Sin(gustPhase);
//             float cutoff = safeStart * MathF.Pow(safeEnd / safeStart, u) * (0.85f + 0.22f * MathF.Sin(gustPhase * 1.37f));
// 
//             svf.Step(pink, Math.Clamp(cutoff, 40f, 3600f), q, out float lp, out float bp, out _);
// 
//             float attack = Math.Clamp(i / safeAttack, 0f, 1f);
//             float decay = MathF.Pow(Math.Max(0f, 1f - u), decayExp);
//             buf[startIdx + i] += (bp * 0.65f + lp * 0.35f) * eddy * attack * decay * gain;
//         }
//     }
// 
//     private static short[] FinalizePcm(float[] buf, float drive = 0.92f, float ceiling = 0.84f)
//     {
//         short[] samples = new short[buf.Length];
//         int tailFadeSamples = Math.Min(buf.Length, (int)(SampleRate * 0.003f));
//         int fadeStart = buf.Length - tailFadeSamples;
// 
//         for (int i = 0; i < buf.Length; i++)
//         {
//             float s = MathF.Tanh(buf[i] * drive) * ceiling;
//             if (i >= fadeStart && tailFadeSamples > 0)
//             {
//                 float tail = 1f - ((i - fadeStart) / (float)tailFadeSamples);
//                 s *= tail;
//             }
//             float raw = s * short.MaxValue;
//             samples[i] = (short)Math.Clamp(MathF.Round(raw), short.MinValue, short.MaxValue);
//         }
// 
//         return samples;
//     }
// 
//     public static short[] GenerateSineSweepPcm(float startHz, float endHz, float durationSec, float volume)
//     {
//         startHz = MathF.Max(1f, startHz);
//         endHz = MathF.Max(1f, endHz);
//         durationSec = Math.Max(0.001f, durationSec);
//         volume = Math.Clamp(volume, 0f, 1f);
// 
//         int sampleCount = Math.Max(1, (int)(SampleRate * durationSec));
//         short[] samples = new short[sampleCount];
// 
//         float phase = 0f;
//         for (int i = 0; i < sampleCount; i++)
//         {
//             float t = i / (float)sampleCount;
//             float freq = startHz * MathF.Pow(endHz / startHz, t);
//             phase += (MathF.Tau * freq) / SampleRate;
// 
//             float attack = Math.Clamp(t / AttackFraction, 0f, 1f);
//             float decay = MathF.Cos(t * MathF.PI * 0.5f);
//             float env = attack * decay * volume;
// 
//             float raw = MathF.Sin(phase) * env * short.MaxValue;
//             samples[i] = (short)Math.Clamp(MathF.Round(raw), short.MinValue, short.MaxValue);
//         }
// 
//         return samples;
//     }
// 
//     public static void WriteWav(string path, short[] pcm)
//     {
//         string? dir = Path.GetDirectoryName(path);
//         if (!string.IsNullOrEmpty(dir))
//         {
//             Directory.CreateDirectory(dir);
//         }
// 
//         using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
//         using var bw = new BinaryWriter(fs);
//         int dataBytes = pcm.Length * sizeof(short);
//         bw.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
//         bw.Write(36 + dataBytes);
//         bw.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
//         bw.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
//         bw.Write(16);
//         bw.Write((short)1); // PCM
//         bw.Write((short)1); // Mono
//         bw.Write(SampleRate);
//         bw.Write(SampleRate * sizeof(short));
//         bw.Write((short)sizeof(short));
//         bw.Write((short)16);
//         bw.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
//         bw.Write(dataBytes);
//         for (int i = 0; i < pcm.Length; i++)
//         {
//             bw.Write(pcm[i]);
//         }
//     }
// 
//     public static unsafe NativeSound CreateSoundFromPcm(short[] samples)
//     {
//         if (!Raylib.IsAudioDeviceReady() || samples.Length == 0)
//             return default;
// 
//         short* pcm = (short*)Raylib.MemAlloc((int)(samples.Length * sizeof(short)));
//         for (int i = 0; i < samples.Length; i++)
//         {
//             pcm[i] = samples[i];
//         }
// 
//         Wave wave = new Wave
//         {
//             sampleCount = (uint)samples.Length,
//             sampleRate = SampleRate,
//             sampleSize = 16,
//             channels = 1,
//             data = pcm
//         };
// 
//         NativeSound sound = NativeAudio.LoadSoundFromWave(wave);
//         Raylib.UnloadWave(wave);
//         return sound;
//     }
// 
//     public static NativeSound CreateSineSweepSound(float startHz, float endHz, float durationSec, float volume) =>
//         CreateSoundFromPcm(GenerateSineSweepPcm(startHz, endHz, durationSec, volume));
// 
//     public bool TryGet(string name, out NativeSound sound)
//     {
//         if (_sounds.TryGetValue(name, out sound) && IsSoundValid(sound))
//             return true;
// 
//         sound = default;
//         return false;
//     }
// 
//     public bool TryGetRandomVariant(string name, Random rng, out NativeSound sound)
//     {
//         if (_variants.TryGetValue(name, out var arr) && arr.Length > 0)
//         {
//             int idx = rng.Next(arr.Length);
//             sound = arr[idx];
//             if (IsSoundValid(sound))
//                 return true;
//         }
// 
//         sound = default;
//         return false;
//     }
// 
//     public bool IsAnyVariantPlaying(string name)
//     {
//         if (!_variants.TryGetValue(name, out var arr))
//             return false;
// 
//         for (int i = 0; i < arr.Length; i++)
//         {
//             if (IsSoundValid(arr[i]) && NativeAudio.IsSoundPlaying(arr[i]))
//                 return true;
//         }
//         return false;
//     }
// 
//     public void StopAllVariants(string name)
//     {
//         if (!_variants.TryGetValue(name, out var arr))
//             return;
// 
//         for (int i = 0; i < arr.Length; i++)
//         {
//             if (IsSoundValid(arr[i]))
//             {
//                 NativeAudio.StopSound(arr[i]);
//             }
//         }
//     }
// 
//     public void Dispose()
//     {
//         foreach (var arr in _variants.Values)
//         {
//             for (int i = 0; i < arr.Length; i++)
//             {
//                 if (IsSoundValid(arr[i]))
//                 {
//                     NativeAudio.StopSound(arr[i]);
//                     NativeAudio.UnloadSound(arr[i]);
//                 }
//             }
//         }
//         _variants.Clear();
//         _sounds.Clear();
//     }
// }
