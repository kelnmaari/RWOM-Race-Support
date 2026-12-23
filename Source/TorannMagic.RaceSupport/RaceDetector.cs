using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Dynamically detects every loaded Biotech XenotypeDef and humanlike ThingDef race
    /// (Humanoid Alien Races and any other custom race framework) with zero hard dependencies.
    /// </summary>
    public static class RaceDetector
    {
        private static readonly List<RaceIdentityEntry> allEntries = new List<RaceIdentityEntry>();
        private static readonly Dictionary<string, RaceIdentityEntry> byKey = new Dictionary<string, RaceIdentityEntry>(StringComparer.Ordinal);
        private static bool initialized;

        public static IReadOnlyList<RaceIdentityEntry> AllEntries
        {
            get
            {
                if (!initialized) Refresh();
                return allEntries;
            }
        }

        public static int XenotypeCount { get; private set; }
        public static int RaceCount { get; private set; }
        public static int CustomAlienRaceCount { get; private set; }

        public static RaceIdentityEntry GetByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!initialized) Refresh();
            return byKey.TryGetValue(key, out var e) ? e : null;
        }

        public static void Refresh()
        {
            allEntries.Clear();
            byKey.Clear();
            XenotypeCount = 0;
            RaceCount = 0;
            CustomAlienRaceCount = 0;

            try
            {
                // 1. Detect all loaded Biotech XenotypeDefs (if Biotech / XenotypeDef DB is active)
                if (ModsConfig.BiotechActive)
                {
                    var xenos = DefDatabase<XenotypeDef>.AllDefsListForReading;
                    for (int i = 0; i < xenos.Count; i++)
                    {
                        var x = xenos[i];
                        if (x == null || string.IsNullOrEmpty(x.defName)) continue;
                        string key = RaceProfile.BuildXenotypeKey(x.defName);
                        if (byKey.ContainsKey(key)) continue;

                        string label = !string.IsNullOrEmpty(x.label) ? x.LabelCap.ToString() : x.defName;
                        string modName = x.modContentPack?.Name ?? "Core / Unknown";
                        string pkgId = x.modContentPack?.PackageId ?? string.Empty;
                        bool isBase = x == XenotypeDefOf.Baseliner || string.Equals(x.defName, "Baseliner", StringComparison.OrdinalIgnoreCase);

                        var entry = new RaceIdentityEntry
                        {
                            ProfileKey = key,
                            Kind = RaceEntryKind.Xenotype,
                            DefName = x.defName,
                            Label = label,
                            SourceMod = modName,
                            SourcePackageId = pkgId,
                            IsBaseliner = isBase,
                            DetectedArchetype = ArchetypePresets.DetectArchetype(x.defName, label, x.description, modName)
                        };
                        allEntries.Add(entry);
                        byKey[key] = entry;
                        XenotypeCount++;
                    }
                }

                // 2. Detect all loaded humanlike ThingDef races (Vanilla Human + HAR + custom frameworks)
                var things = DefDatabase<ThingDef>.AllDefsListForReading;
                for (int i = 0; i < things.Count; i++)
                {
                    var td = things[i];
                    if (td?.race == null || !td.race.Humanlike || string.IsNullOrEmpty(td.defName)) continue;
                    // Skip corpses or clearly invalid non-pawn defs
                    if (td.category != ThingCategory.Pawn) continue;

                    string key = RaceProfile.BuildRaceKey(td.defName);
                    if (byKey.ContainsKey(key)) continue;

                    string label = !string.IsNullOrEmpty(td.label) ? td.LabelCap.ToString() : td.defName;
                    string modName = td.modContentPack?.Name ?? "Core / Unknown";
                    string pkgId = td.modContentPack?.PackageId ?? string.Empty;
                    bool isHuman = td == ThingDefOf.Human || string.Equals(td.defName, "Human", StringComparison.OrdinalIgnoreCase);
                    bool isAlien = !isHuman;

                    var entry = new RaceIdentityEntry
                    {
                        ProfileKey = key,
                        Kind = RaceEntryKind.Race,
                        DefName = td.defName,
                        Label = label,
                        SourceMod = modName,
                        SourcePackageId = pkgId,
                        IsHumanBase = isHuman,
                        IsCustomHarOrAlien = isAlien,
                        DetectedArchetype = ArchetypePresets.DetectArchetype(td.defName, label, td.description, modName)
                    };
                    allEntries.Add(entry);
                    byKey[key] = entry;
                    RaceCount++;
                    if (isAlien) CustomAlienRaceCount++;
                }

                allEntries.Sort((a, b) =>
                {
                    // Base Human / Baseliner first, then Xenotypes vs Races alphabetically by label
                    int rankA = a.IsBaseliner ? 0 : (a.IsHumanBase ? 1 : (a.Kind == RaceEntryKind.Xenotype ? 2 : 3));
                    int rankB = b.IsBaseliner ? 0 : (b.IsHumanBase ? 1 : (b.Kind == RaceEntryKind.Xenotype ? 2 : 3));
                    if (rankA != rankB) return rankA.CompareTo(rankB);
                    int lc = string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
                    if (lc != 0) return lc;
                    return string.Compare(a.DefName, b.DefName, StringComparison.OrdinalIgnoreCase);
                });

                initialized = true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RWoM: Race Support] RaceDetector.Refresh failed: " + ex.Message);
            }
        }
    }
}
