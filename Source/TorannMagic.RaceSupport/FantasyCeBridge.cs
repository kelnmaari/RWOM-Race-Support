using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace TorannMagic.RaceSupport
{
    public sealed class FantasyCeProfileSnapshot
    {
        public string XenotypeDefName = string.Empty;
        public bool GlobalMagicEnabled;
        public bool ProfileActive;
        public int Mode; // 0 = Cultural, 1 = Exception, 2 = Dominance
        public bool CrossLegend;
        public float WeightMultiplier = 1f;
        public int GeneCap = 2;
        public readonly HashSet<string> ActiveAffinityClassKeys = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> LegendaryClassKeys = new HashSet<string>(StringComparer.Ordinal);

        public string ModeLabel => Mode switch
        {
            0 => "Cultural",
            1 => "Exception",
            2 => "Dominance",
            _ => Mode.ToString()
        };
    }

    /// <summary>
    /// Zero-hard-dependency reflection bridge to Fantasy CE - Combined Test 5.6.7 (local.fantasyce.combinedtest).
    /// Reads live per-xenotype affinity profiles and respects FantasyCE's mode and class rules automatically.
    /// </summary>
    public static class FantasyCeBridge
    {
        public const string PackageId = "local.fantasyce.combinedtest";

        // Exact affinity key -> RWoM FactionClassEntry.Key mapping matching FantasyHair.Rules
        private static readonly string[] DefaultKeys =
        {
            "InnerFire", "HeartOfFrost", "StormBorn", "Arcanist", "Geomancer",
            "Druid", "Paladin", "Priest", "TM_Bard", "Summoner",
            "Necromancer", "Demonkin", "Technomancer", "BloodMage", "Enchanter",
            "Chronomancer", "ChaosMage", "TM_Wanderer", "TM_TheShadow", "TM_Brightmage",
            "TM_Shaman", "TM_Golemancer", "TM_Empath", "TM_Possessor", "TM_WeatherMage",
            "Gladiator", "Bladedancer", "TM_Sniper", "Ranger", "Faceless",
            "TM_Psionic", "DeathKnight", "TM_Monk", "TM_Wayfarer", "TM_Commander",
            "TM_SuperSoldier", "MightShadow", "TM_Apothecary"
        };

        private static bool initialized;
        private static bool available;
        private static FieldInfo configField;
        private static FieldInfo magicBoolField;
        private static FieldInfo rulesDictField;
        private static string[] ruleKeys = DefaultKeys;

        // Optional override hooks for headless verification (null during normal gameplay)
        private static Func<bool> testMagicEnabledOverride;
        private static Func<Dictionary<string, int>> testRulesOverride;

        public static void SetTestOverrides(Func<bool> magicEnabled, Func<Dictionary<string, int>> rulesProvider)
        {
            testMagicEnabledOverride = magicEnabled;
            testRulesOverride = rulesProvider;
        }

        public static bool IsDetected
        {
            get
            {
                if (testRulesOverride != null) return true;
                if (!initialized) Initialize();
                return available;
            }
        }

        public static bool IsGlobalMagicEnabled
        {
            get
            {
                if (testMagicEnabledOverride != null) return testMagicEnabledOverride();
                if (!initialized) Initialize();
                if (!available || configField == null || magicBoolField == null) return false;
                try
                {
                    object cfg = configField.GetValue(null);
                    return cfg != null && (bool)magicBoolField.GetValue(cfg);
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void Initialize()
        {
            initialized = true;
            available = false;
            try
            {
                Type hairMod = AccessTools.TypeByName("FantasyHair.HairMod");
                Type options = AccessTools.TypeByName("FantasyHair.Options");
                Type rules = AccessTools.TypeByName("FantasyHair.Rules");
                if (hairMod == null || options == null) return;

                configField = AccessTools.Field(hairMod, "Config");
                magicBoolField = AccessTools.Field(options, "magic");
                rulesDictField = AccessTools.Field(options, "rules");
                if (configField == null || magicBoolField == null || rulesDictField == null) return;

                if (rules != null)
                {
                    var keysField = AccessTools.Field(rules, "Keys");
                    if (keysField?.GetValue(null) is string[] loaded && loaded.Length > 0)
                    {
                        ruleKeys = loaded;
                    }
                }

                available = true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RWoM: Race Support] FantasyCE bridge init skipped: " + ex.Message);
            }
        }

        public static Dictionary<string, int> GetLiveRulesDictionary()
        {
            if (testRulesOverride != null) return testRulesOverride();
            if (!initialized) Initialize();
            if (!available || configField == null || rulesDictField == null) return null;
            try
            {
                object cfg = configField.GetValue(null);
                if (cfg == null) return null;
                return rulesDictField.GetValue(cfg) as Dictionary<string, int>;
            }
            catch
            {
                return null;
            }
        }

        public static string MapRuleKeyToClassKey(string ruleKey)
            => string.Equals(ruleKey, "MightShadow", StringComparison.Ordinal) ? "TM_TheShadow" : ruleKey;

        public static FantasyCeProfileSnapshot GetSnapshot(string xenotypeDefName)
        {
            var snap = new FantasyCeProfileSnapshot
            {
                XenotypeDefName = xenotypeDefName ?? string.Empty,
                GlobalMagicEnabled = IsGlobalMagicEnabled
            };
            if (!snap.GlobalMagicEnabled || string.IsNullOrEmpty(xenotypeDefName)) return snap;

            var dict = GetLiveRulesDictionary();
            if (dict == null) return snap;

            string prefix = xenotypeDefName + "|";
            if (!dict.TryGetValue(prefix + "on", out int on) || on != 1) return snap;

            snap.ProfileActive = true;
            snap.Mode = dict.TryGetValue(prefix + "mode", out int m) ? m : 0;
            snap.CrossLegend = dict.TryGetValue(prefix + "crossLegend", out int cl) && cl == 1;
            int wWhole = dict.TryGetValue(prefix + "weight", out int ww) ? ww : 5;
            int wFrac = dict.TryGetValue(prefix + "weight.fraction", out int wf) ? wf : 0;
            snap.WeightMultiplier = (wWhole * 100 + wFrac) / 100f;
            snap.GeneCap = Math.Max(1, dict.TryGetValue(prefix + "cap", out int cap) ? cap : 2);

            for (int i = 0; i < ruleKeys.Length; i++)
            {
                string rk = ruleKeys[i];
                if (dict.TryGetValue(prefix + rk, out int rate) && rate > 0)
                {
                    string ck = MapRuleKeyToClassKey(rk);
                    snap.ActiveAffinityClassKeys.Add(ck);
                    if (dict.TryGetValue(prefix + "star" + rk, out int star) && star == 1)
                    {
                        snap.LegendaryClassKeys.Add(ck);
                    }
                }
            }
            return snap;
        }

        public static bool ShouldDeferClassSpawnMultipliers(string xenotypeDefName, FantasyCeCompatMode compatMode)
        {
            if (compatMode == FantasyCeCompatMode.IgnoreFantasyCe || string.IsNullOrEmpty(xenotypeDefName)) return false;
            var snap = GetSnapshot(xenotypeDefName);
            if (!snap.ProfileActive) return false;
            return compatMode == FantasyCeCompatMode.FullDeferClassRolls;
        }

        public static bool ShouldDeferClassWeight(string xenotypeDefName, string classKey, FantasyCeCompatMode compatMode)
        {
            if (compatMode == FantasyCeCompatMode.IgnoreFantasyCe || string.IsNullOrEmpty(xenotypeDefName)) return false;
            var snap = GetSnapshot(xenotypeDefName);
            if (!snap.ProfileActive) return false;
            if (compatMode == FantasyCeCompatMode.FullDeferClassRolls) return true;

            // SmartRespect:
            // - Never override or zero out classes governed by active FantasyCE affinity rules.
            // - In Dominance (2) or Exception (1) mode, leave FantasyCE full control over its affinity classes.
            if (!string.IsNullOrEmpty(classKey) && snap.ActiveAffinityClassKeys.Contains(classKey))
            {
                return true;
            }
            return false;
        }
    }
}
