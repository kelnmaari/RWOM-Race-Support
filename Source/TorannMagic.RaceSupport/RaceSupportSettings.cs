using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TorannMagic.RaceSupport
{
    public sealed class RaceSupportSettings : ModSettings
    {
        public bool enabled = true;
        public ProfileStackMode stackMode = ProfileStackMode.XenotypeOverridesRace;
        public FactionCompatMode factionCompatMode = FactionCompatMode.MultiplyRespectBans;
        public FantasyCeCompatMode fantasyCeCompatMode = FantasyCeCompatMode.SmartRespect;
        public bool skipForcedCustomXenotypes = true;
        public bool enablePawnStatModifiers = true;
        public bool enableStatTooltips = true;
        public bool showRacialHediff = true;
        public bool randomizeOnNewGame = true;
        public bool useFixedSeedForNewGame = false;
        public bool manualProfilesOverrideNewGame = true;
        public bool rollIfAddedMidSave = false;
        public bool debugLog = false;

        // Randomizer defaults
        public int randomSeed = 1717;
        public float randomVariance = 0.35f; // 0.05..0.80 (35% typical swing)
        public bool randomIncludeNegatives = true;
        public bool randomIncludeClassWeights = true;
        public bool randomIncludePawnStats = true;
        public bool randomBiasByArchetype = true;
        public bool randomBalanceBudget = true;
        public float randomTargetScore = 0f;
        public float randomBudgetTolerance = 6f;

        public Dictionary<string, RaceProfile> profiles = new Dictionary<string, RaceProfile>(StringComparer.Ordinal);

        public static RaceSupportSettings Instance { get; set; }

        public RaceProfile GetProfile(string profileKey)
        {
            if (string.IsNullOrEmpty(profileKey) || profiles == null) return null;
            return profiles.TryGetValue(profileKey, out var p) ? p : null;
        }

        public RaceProfile GetOrCreateProfile(string profileKey)
        {
            profiles ??= new Dictionary<string, RaceProfile>(StringComparer.Ordinal);
            if (!profiles.TryGetValue(profileKey, out var p) || p == null)
            {
                p = new RaceProfile { profileKey = profileKey };
                profiles[profileKey] = p;
            }
            return p;
        }

        public void RemoveOrResetProfile(string profileKey)
        {
            if (profiles == null || string.IsNullOrEmpty(profileKey)) return;
            profiles.Remove(profileKey);
        }

        public int CountEnabledProfiles()
        {
            if (profiles == null) return 0;
            int count = 0;
            foreach (var kv in profiles)
            {
                if (kv.Value != null && kv.Value.enabled) count++;
            }
            return count;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref stackMode, "stackMode", ProfileStackMode.XenotypeOverridesRace);
            Scribe_Values.Look(ref factionCompatMode, "factionCompatMode", FactionCompatMode.MultiplyRespectBans);
            Scribe_Values.Look(ref fantasyCeCompatMode, "fantasyCeCompatMode", FantasyCeCompatMode.SmartRespect);
            Scribe_Values.Look(ref skipForcedCustomXenotypes, "skipForcedCustomXenotypes", true);
            Scribe_Values.Look(ref enablePawnStatModifiers, "enablePawnStatModifiers", true);
            Scribe_Values.Look(ref enableStatTooltips, "enableStatTooltips", true);
            Scribe_Values.Look(ref showRacialHediff, "showRacialHediff", true);
            Scribe_Values.Look(ref randomizeOnNewGame, "randomizeOnNewGame", true);
            Scribe_Values.Look(ref useFixedSeedForNewGame, "useFixedSeedForNewGame", false);
            Scribe_Values.Look(ref manualProfilesOverrideNewGame, "manualProfilesOverrideNewGame", true);
            Scribe_Values.Look(ref rollIfAddedMidSave, "rollIfAddedMidSave", false);
            Scribe_Values.Look(ref debugLog, "debugLog", false);

            Scribe_Values.Look(ref randomSeed, "randomSeed", 1717);
            Scribe_Values.Look(ref randomVariance, "randomVariance", 0.35f);
            Scribe_Values.Look(ref randomIncludeNegatives, "randomIncludeNegatives", true);
            Scribe_Values.Look(ref randomIncludeClassWeights, "randomIncludeClassWeights", true);
            Scribe_Values.Look(ref randomIncludePawnStats, "randomIncludePawnStats", true);
            Scribe_Values.Look(ref randomBiasByArchetype, "randomBiasByArchetype", true);
            Scribe_Values.Look(ref randomBalanceBudget, "randomBalanceBudget", true);
            Scribe_Values.Look(ref randomTargetScore, "randomTargetScore", 0f);
            Scribe_Values.Look(ref randomBudgetTolerance, "randomBudgetTolerance", 6f);

            // Serialize only modified/enabled profiles to keep ModSettings compact and clean
            if (Scribe.mode == LoadSaveMode.Saving && profiles != null)
            {
                var emptyKeys = profiles.Where(kv => kv.Value == null || (!kv.Value.enabled && !kv.Value.HasAnyModification())).Select(kv => kv.Key).ToList();
                for (int i = 0; i < emptyKeys.Count; i++)
                {
                    profiles.Remove(emptyKeys[i]);
                }
            }

            Scribe_Collections.Look(ref profiles, "profiles", LookMode.Value, LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                profiles ??= new Dictionary<string, RaceProfile>(StringComparer.Ordinal);
                randomVariance = RaceProfile.Clamp(randomVariance, 0.05f, 0.85f);
                randomTargetScore = (float)Math.Round(UnityEngine.Mathf.Clamp(randomTargetScore, -50f, 50f), 0);
                randomBudgetTolerance = (float)Math.Round(UnityEngine.Mathf.Clamp(randomBudgetTolerance, 0f, 30f), 0);
                foreach (var kv in profiles)
                {
                    if (kv.Value != null)
                    {
                        if (string.IsNullOrEmpty(kv.Value.profileKey))
                            kv.Value.profileKey = kv.Key;
                        kv.Value.Normalize();
                    }
                }
            }
        }
    }
}
