using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using TorannMagic.ModOptions;
using Verse;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Stores the per-colony / per-save randomized racial &amp; xenotype profiles.
    /// Rolled strictly ONCE when a new game starts (Game.InitNewGame), never on save/load.
    /// </summary>
    public sealed class WorldComponent_RaceSupport : WorldComponent
    {
        public bool initializedForWorld;
        public int worldSeed;
        public Dictionary<string, RaceProfile> worldProfiles = new Dictionary<string, RaceProfile>(StringComparer.Ordinal);

        public WorldComponent_RaceSupport(World world) : base(world)
        {
        }

        public static WorldComponent_RaceSupport Current
        {
            get
            {
                if (Verse.Current.ProgramState != ProgramState.Playing && Verse.Current.ProgramState != ProgramState.MapInitializing)
                    return null;
                return Find.World?.GetComponent<WorldComponent_RaceSupport>();
            }
        }

        public RaceProfile GetProfile(string profileKey)
        {
            if (string.IsNullOrEmpty(profileKey) || worldProfiles == null) return null;
            return worldProfiles.TryGetValue(profileKey, out var p) ? p : null;
        }

        public void SetProfile(string profileKey, RaceProfile profile)
        {
            if (string.IsNullOrEmpty(profileKey)) return;
            worldProfiles ??= new Dictionary<string, RaceProfile>(StringComparer.Ordinal);
            if (profile == null) worldProfiles.Remove(profileKey);
            else worldProfiles[profileKey] = profile;
        }

        public int CountEnabledWorldProfiles()
        {
            if (worldProfiles == null) return 0;
            int n = 0;
            foreach (var kv in worldProfiles)
            {
                if (kv.Value != null && kv.Value.enabled) n++;
            }
            return n;
        }

        /// <summary>
        /// Called strictly from Game.InitNewGame() postfix. Idempotent — never re-rolls if already initialized.
        /// </summary>
        public void InitializeForNewGame()
        {
            if (initializedForWorld) return;
            var settings = RaceSupportSettings.Instance;
            if (settings == null || !settings.enabled || !settings.randomizeOnNewGame)
            {
                initializedForWorld = true;
                return;
            }

            int seed = settings.useFixedSeedForNewGame
                ? settings.randomSeed
                : GenerateFreshWorldSeed();
            RollAllIntoWorld(seed, settings, respectManualTemplates: settings.manualProfilesOverrideNewGame);
        }

        public static int GenerateFreshWorldSeed()
        {
            int seed = Rand.RangeInclusive(1000, 9999999);
            // Mix in current UTC ticks slightly so even identical RNG state yields fresh colonies
            unchecked
            {
                int salt = (int)(DateTime.UtcNow.Ticks & 0x00FFFFFF);
                return Math.Abs((seed ^ salt) % 9999999) + 1;
            }
        }

        public void RollAllIntoWorld(int seed, RaceSupportSettings settings, bool respectManualTemplates)
        {
            if (settings == null) return;
            worldProfiles ??= new Dictionary<string, RaceProfile>(StringComparer.Ordinal);
            worldProfiles.Clear();
            worldSeed = seed;
            initializedForWorld = true;

            var entries = RaceDetector.AllEntries;
            var classKeys = CollectAvailableClassKeys();
            int manualKept = 0;
            int rolled = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var manual = settings.GetProfile(entry.ProfileKey);
                if (respectManualTemplates && manual != null && manual.enabled)
                {
                    worldProfiles[entry.ProfileKey] = manual.Clone(entry.ProfileKey);
                    manualKept++;
                    continue;
                }

                var profile = new RaceProfile { profileKey = entry.ProfileKey };
                ArchetypePresets.RandomizeProfile(
                    profile,
                    entry,
                    seed,
                    settings.randomVariance,
                    settings.randomIncludeNegatives,
                    settings.randomIncludeClassWeights,
                    settings.randomIncludePawnStats,
                    settings.randomBiasByArchetype,
                    classKeys,
                    settings.randomBalanceBudget,
                    settings.randomTargetScore,
                    settings.randomBudgetTolerance);
                worldProfiles[entry.ProfileKey] = profile;
                rolled++;
            }

            Log.Message($"[RWoM: Race Support] New world racial bonuses rolled (seed={seed}): {rolled} randomized, {manualKept} kept from manual templates.");
            RaceSupportEngine.ForceRefreshActivePawns();
        }

        /// <summary>
        /// Helper used by verification harness to prove load preserves saved world profiles without reroll.
        /// </summary>
        public bool ShouldRollOnLoad(RaceSupportSettings settings)
        {
            if (initializedForWorld) return false;
            return settings != null && settings.enabled && settings.rollIfAddedMidSave;
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            var settings = RaceSupportSettings.Instance;

            // Strictly do NOT reroll on save/load when already initialized!
            if (fromLoad)
            {
                if (!initializedForWorld && ShouldRollOnLoad(settings))
                {
                    int seed = settings.useFixedSeedForNewGame ? settings.randomSeed : GenerateFreshWorldSeed();
                    RollAllIntoWorld(seed, settings, respectManualTemplates: settings.manualProfilesOverrideNewGame);
                }
                else
                {
                    // Refresh live stats & hediffs on loaded pawns without changing any world profile!
                    RaceSupportEngine.ForceRefreshActivePawns();
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref initializedForWorld, "initializedForWorld", false);
            Scribe_Values.Look(ref worldSeed, "worldSeed", 0);
            Scribe_Collections.Look(ref worldProfiles, "worldProfiles", LookMode.Value, LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                worldProfiles ??= new Dictionary<string, RaceProfile>(StringComparer.Ordinal);
                foreach (var kv in worldProfiles)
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

        public static List<string> CollectAvailableClassKeys()
        {
            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                foreach (var e in FactionClassWeightSettings.GetClassEntries(true).Concat(FactionClassWeightSettings.GetClassEntries(false)))
                {
                    if (e != null && !string.IsNullOrEmpty(e.Key) && seen.Add(e.Key))
                        keys.Add(e.Key);
                }
            }
            catch
            {
                // Safe fallback if called before class registry finishes initializing
            }
            return keys;
        }
    }
}
