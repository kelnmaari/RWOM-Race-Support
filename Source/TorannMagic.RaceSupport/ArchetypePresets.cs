using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Archetype presets informed by the RimWorld 1.7 Workshop survey (815+ race/xenotype mods)
    /// plus a deterministic seeded randomizer supporting both positive bonuses and negative penalties.
    /// </summary>
    public static class ArchetypePresets
    {
        public static readonly ArchetypeKind[] SelectableArchetypes =
        {
            ArchetypeKind.ArcaneElfFey,
            ArchetypeKind.SturdyDwarfGolem,
            ArchetypeKind.BrutalOrcWarrior,
            ArchetypeKind.DarkVampireUndead,
            ArchetypeKind.DraconicReptilian,
            ArchetypeKind.NimbleBeastkin,
            ArchetypeKind.SyntheticConstruct,
            ArchetypeKind.ExoticBioInsectSlime,
            ArchetypeKind.CelestialAngelic,
            ArchetypeKind.InfernalDemonic,
            ArchetypeKind.BalancedNomad
        };

        public static ArchetypeKind DetectArchetype(string defName, string label, string description, string sourceMod)
        {
            string hay = $"{defName} {label} {sourceMod}".ToLowerInvariant();
            string d = (description ?? string.Empty).ToLowerInvariant();
            string combo = hay + " " + (d.Length > 280 ? d.Substring(0, 280) : d);

            if (Match(hay, @"\b(android|synth|automaton|paniel|robot|mech|cyborg|construct|doll|warforged|autognome|starjack)\b"))
                return ArchetypeKind.SyntheticConstruct;
            if (Match(hay, @"\b(angel|seraph|celestial|milira|archon|paladin|valkyrie|aasimar|nephilim|divine|holy)\b"))
                return ArchetypeKind.CelestialAngelic;
            if (Match(hay, @"\b(demon|devil|infernal|abyss|fiend|tiefling|succubus|incubus|cambion|impid|hell|chaos)\b"))
                return ArchetypeKind.InfernalDemonic;
            if (Match(hay, @"\b(vampire|sanguophage|dhampir|blood|undead|lich|skeleton|ghoul|zombie|wraith|ghost|revia|necro|profaned|drow|dark\s*elf)\b"))
                return ArchetypeKind.DarkVampireUndead;
            if (Match(hay, @"\b(dragon|dragonian|drake|wyvern|saurid|lizard|reptil|naga|lamia|kobold|draconic|argonian|koelime)\b"))
                return ArchetypeKind.DraconicReptilian;
            if (Match(hay, @"\b(dwarf|stoneborn|golem|earth|dirtmole|ogre|troll|giant|jotun|cyclops|minotaur|crystalloid|biolith|rock|mountain)\b"))
                return ArchetypeKind.SturdyDwarfGolem;
            if (Match(hay, @"\b(orc|goblin|hobgoblin|hussar|oni|berserk|krogan|shek|barbarian|neanderthal|brute|waster)\b"))
                return ArchetypeKind.BrutalOrcWarrior;
            if (Match(hay, @"\b(slime|mincho|fungoid|mushroom|insect|anty|bug|mantis|bee|moth|arachne|spider|sculk|axolotl|moelotl|moyo|aquatic|merfolk|mermaid|shark)\b"))
                return ArchetypeKind.ExoticBioInsectSlime;
            if (Match(hay, @"\b(elf|elven|fey|fae|fairy|dryad|nymph|satyr|faun|phytokin|sylvan|highmate|genie|arcane|astral|charmweaver|starborn|aether|spirit|celestial)\b"))
                return ArchetypeKind.ArcaneElfFey;
            if (Match(hay, @"\b(ratkin|kurin|kiiro|yuran|miho|wolfein|rabbie|maru|kijin|kitsune|neko|cat|fox|wolf|dog|bunny|rabbit|mouse|rat|horse|epona|nyaron|feline|canine|vulpine|yttakin|lycan|werewolf|beast|harpy|avian|bird|pigskin|cinder)\b"))
                return ArchetypeKind.NimbleBeastkin;

            // Secondary description check
            if (Match(combo, @"\b(vampire|sanguophage|undead|necromanc)\b")) return ArchetypeKind.DarkVampireUndead;
            if (Match(combo, @"\b(android|automaton|mechanical|robotic|synthetic)\b")) return ArchetypeKind.SyntheticConstruct;
            if (Match(combo, @"\b(dragon|draconic|reptil)\b")) return ArchetypeKind.DraconicReptilian;
            if (Match(combo, @"\b(elf|elven|fey|arcane|mana|psionic)\b")) return ArchetypeKind.ArcaneElfFey;
            if (Match(combo, @"\b(dwarf|stone|underground|mining)\b")) return ArchetypeKind.SturdyDwarfGolem;
            if (Match(combo, @"\b(insect|slime|fungal|amphibi)\b")) return ArchetypeKind.ExoticBioInsectSlime;
            if (Match(combo, @"\b(fox|cat|wolf|rabbit|rat|feline|canine|vulpine)\b")) return ArchetypeKind.NimbleBeastkin;

            return ArchetypeKind.BalancedNomad;
        }

        private static bool Match(string text, string pattern) => Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);

        public static string GetPresetLabelKey(ArchetypeKind kind) => "TM_RS_Archetype_" + kind;

        public static void ApplyPreset(RaceProfile p, ArchetypeKind kind)
        {
            if (p == null) return;
            p.ResetToNeutral();
            p.enabled = true;
            p.appliedPreset = kind.ToString();

            switch (kind)
            {
                case ArchetypeKind.ArcaneElfFey:
                    p.mageChanceMult = 1.65f;
                    p.fighterChanceMult = 0.70f;
                    p.supportTraitChanceMult = 1.35f;
                    p.maxMP = 1.25f;
                    p.mpRegenRate = 1.25f;
                    p.mpCost = 0.90f;
                    p.arcaneDmg = 1.20f;
                    p.magicCooldown = 0.92f;
                    p.magicXpGain = 1.15f;
                    p.arcaneRes = 1.15f;
                    p.maxSP = 0.85f;
                    p.spRegenRate = 0.90f;
                    p.psychicSensitivity = 1.25f;
                    p.moveSpeed = 1.08f;
                    p.incomingDamageFactor = 1.10f;
                    p.globalLearningFactor = 1.15f;
                    Boost(p, 2.5f, "Arcanist", "Druid", "Enchanter", "Chronomancer", "TM_Brightmage", "TM_Empath");
                    Boost(p, 0.3f, "Gladiator", "DeathKnight", "TM_SuperSoldier");
                    break;

                case ArchetypeKind.SturdyDwarfGolem:
                    p.mageChanceMult = 0.85f;
                    p.fighterChanceMult = 1.45f;
                    p.maxMP = 0.90f;
                    p.mpRegenRate = 0.90f;
                    p.arcaneRes = 1.30f;
                    p.maxSP = 1.30f;
                    p.spRegenRate = 1.10f;
                    p.spCost = 0.90f;
                    p.mightPwr = 1.15f;
                    p.moveSpeed = 0.90f;
                    p.meleeDamageFactor = 1.15f;
                    p.incomingDamageFactor = 0.85f;
                    p.mentalBreakThreshold = 0.85f;
                    p.workSpeedGlobal = 1.12f;
                    Boost(p, 2.5f, "Geomancer", "TM_Golemancer", "Gladiator", "Paladin", "TM_Commander");
                    Boost(p, 0.4f, "TM_Bard", "StormBorn", "Bladedancer");
                    break;

                case ArchetypeKind.BrutalOrcWarrior:
                    p.mageChanceMult = 0.45f;
                    p.fighterChanceMult = 1.85f;
                    p.maxMP = 0.70f;
                    p.mpRegenRate = 0.75f;
                    p.mpCost = 1.20f;
                    p.arcaneDmg = 0.85f;
                    p.maxSP = 1.35f;
                    p.spRegenRate = 1.20f;
                    p.mightPwr = 1.25f;
                    p.mightCooldown = 0.90f;
                    p.mightXpGain = 1.15f;
                    p.psychicSensitivity = 0.75f;
                    p.meleeDamageFactor = 1.25f;
                    p.incomingDamageFactor = 0.88f;
                    p.globalLearningFactor = 0.88f;
                    Boost(p, 2.8f, "Gladiator", "DeathKnight", "TM_Shaman", "Ranger", "TM_Commander");
                    Boost(p, 0.25f, "Arcanist", "Enchanter", "Chronomancer", "Technomancer");
                    break;

                case ArchetypeKind.DarkVampireUndead:
                    p.mageChanceMult = 1.50f;
                    p.fighterChanceMult = 1.20f;
                    p.maxMP = 1.15f;
                    p.mpRegenRate = 1.10f;
                    p.arcaneDmg = 1.25f;
                    p.magicCooldown = 0.90f;
                    p.maxSP = 1.10f;
                    p.mightPwr = 1.15f;
                    p.arcaneRes = 1.15f;
                    p.moveSpeed = 1.06f;
                    p.mentalBreakThreshold = 1.12f;
                    p.incomingDamageFactor = 0.92f;
                    Boost(p, 3.0f, "Necromancer", "BloodMage", "DeathKnight", "TM_TheShadow", "Demonkin", "Faceless");
                    Boost(p, 0.15f, "Paladin", "Priest", "TM_Brightmage");
                    break;

                case ArchetypeKind.DraconicReptilian:
                    p.mageChanceMult = 1.35f;
                    p.fighterChanceMult = 1.35f;
                    p.maxMP = 1.20f;
                    p.mpRegenRate = 1.05f;
                    p.mpCost = 1.08f;
                    p.arcaneDmg = 1.30f;
                    p.arcaneRes = 1.25f;
                    p.maxSP = 1.20f;
                    p.mightPwr = 1.20f;
                    p.meleeDamageFactor = 1.20f;
                    p.incomingDamageFactor = 0.82f;
                    p.moveSpeed = 0.97f;
                    p.workSpeedGlobal = 0.95f;
                    Boost(p, 2.8f, "InnerFire", "StormBorn", "Geomancer", "Gladiator", "Bladedancer", "ChaosMage");
                    Boost(p, 0.35f, "HeartOfFrost", "TM_Bard");
                    break;

                case ArchetypeKind.NimbleBeastkin:
                    p.mageChanceMult = 1.05f;
                    p.fighterChanceMult = 1.35f;
                    p.supportTraitChanceMult = 1.15f;
                    p.maxMP = 0.95f;
                    p.mpRegenRate = 1.10f;
                    p.magicCooldown = 0.94f;
                    p.maxSP = 1.15f;
                    p.spRegenRate = 1.25f;
                    p.mightCooldown = 0.90f;
                    p.moveSpeed = 1.14f;
                    p.rangedCooldown = 0.92f;
                    p.incomingDamageFactor = 1.08f;
                    p.magicXpGain = 1.08f;
                    p.mightXpGain = 1.10f;
                    Boost(p, 2.4f, "Ranger", "Bladedancer", "TM_Wanderer", "Druid", "TM_TheShadow", "TM_Bard", "TM_Monk");
                    break;

                case ArchetypeKind.SyntheticConstruct:
                    p.mageChanceMult = 0.60f;
                    p.fighterChanceMult = 1.45f;
                    p.maxMP = 0.80f;
                    p.mpRegenRate = 0.85f;
                    p.magicCooldown = 0.90f;
                    p.maxSP = 1.25f;
                    p.spRegenRate = 1.15f;
                    p.spCost = 0.88f;
                    p.mightCooldown = 0.88f;
                    p.arcaneRes = 1.15f;
                    p.psychicSensitivity = 0.55f;
                    p.rangedCooldown = 0.88f;
                    p.mentalBreakThreshold = 0.72f;
                    p.incomingDamageFactor = 0.90f;
                    p.globalLearningFactor = 0.95f;
                    p.workSpeedGlobal = 1.15f;
                    Boost(p, 3.0f, "Technomancer", "TM_SuperSoldier", "TM_Sniper", "TM_Commander", "TM_Golemancer");
                    Boost(p, 0.2f, "Druid", "TM_Shaman", "BloodMage", "TM_Empath");
                    break;

                case ArchetypeKind.ExoticBioInsectSlime:
                    p.mageChanceMult = 1.15f;
                    p.fighterChanceMult = 1.15f;
                    p.maxMP = 1.10f;
                    p.mpRegenRate = 1.30f;
                    p.mpCost = 0.95f;
                    p.maxSP = 1.10f;
                    p.spRegenRate = 1.30f;
                    p.arcaneDmg = 0.95f;
                    p.mightPwr = 0.95f;
                    p.incomingDamageFactor = 0.92f;
                    p.mentalBreakThreshold = 0.90f;
                    p.moveSpeed = 1.04f;
                    Boost(p, 2.5f, "Druid", "Summoner", "TM_Apothecary", "BloodMage", "Faceless", "TM_Wayfarer");
                    break;

                case ArchetypeKind.CelestialAngelic:
                    p.mageChanceMult = 1.75f;
                    p.fighterChanceMult = 0.95f;
                    p.supportTraitChanceMult = 1.40f;
                    p.maxMP = 1.30f;
                    p.mpRegenRate = 1.25f;
                    p.arcaneDmg = 1.22f;
                    p.mpCost = 0.88f;
                    p.arcaneRes = 1.30f;
                    p.psychicSensitivity = 1.20f;
                    p.moveSpeed = 1.10f;
                    p.mentalBreakThreshold = 0.85f;
                    p.incomingDamageFactor = 0.95f;
                    Boost(p, 3.0f, "Paladin", "Priest", "TM_Brightmage", "Arcanist", "TM_Empath", "TM_Commander");
                    Boost(p, 0.15f, "Necromancer", "BloodMage", "Demonkin", "DeathKnight");
                    break;

                case ArchetypeKind.InfernalDemonic:
                    p.mageChanceMult = 1.60f;
                    p.fighterChanceMult = 1.25f;
                    p.maxMP = 1.25f;
                    p.mpRegenRate = 1.05f;
                    p.mpCost = 1.08f;
                    p.arcaneDmg = 1.32f;
                    p.magicCooldown = 0.88f;
                    p.maxSP = 1.15f;
                    p.mightPwr = 1.20f;
                    p.meleeDamageFactor = 1.15f;
                    p.mentalBreakThreshold = 1.18f;
                    Boost(p, 3.0f, "Demonkin", "InnerFire", "ChaosMage", "BloodMage", "DeathKnight", "Necromancer");
                    Boost(p, 0.15f, "Paladin", "Priest", "TM_Brightmage", "HeartOfFrost");
                    break;

                default:
                    p.mageChanceMult = 1.05f;
                    p.fighterChanceMult = 1.05f;
                    p.magicXpGain = 1.05f;
                    p.mightXpGain = 1.05f;
                    break;
            }

            p.Normalize();
        }

        private static void Boost(RaceProfile p, float w, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                p.SetClassWeight(keys[i], w);
            }
        }

        public readonly struct ProfileBudget
        {
            public readonly float Positive;
            public readonly float Negative;
            public float Net => Positive - Negative;

            public ProfileBudget(float positive, float negative)
            {
                Positive = positive;
                Negative = negative;
            }
        }

        private sealed class StatBudgetEntry
        {
            public readonly Func<RaceProfile, float> Get;
            public readonly Action<RaceProfile, float> Set;
            public readonly float Weight;
            public readonly bool LowerIsBetter;
            public readonly float Min;
            public readonly float Max;
            public readonly bool IsPawnStat;

            public StatBudgetEntry(
                Func<RaceProfile, float> get,
                Action<RaceProfile, float> set,
                float weight,
                bool lowerIsBetter,
                float min,
                float max,
                bool isPawnStat = false)
            {
                Get = get;
                Set = set;
                Weight = weight;
                LowerIsBetter = lowerIsBetter;
                Min = min;
                Max = max;
                IsPawnStat = isPawnStat;
            }
        }

        // Point-buy weights (per +1% favorable shift from 1.00x).
        // Spawn chances & class weights are intentionally excluded — they control specialization, not power.
        private static readonly StatBudgetEntry[] BudgetEntries =
        {
            // Magic (7)
            new(p => p.maxMP, (p, v) => p.maxMP = v, 1.0f, false, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
            new(p => p.mpRegenRate, (p, v) => p.mpRegenRate = v, 1.1f, false, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
            new(p => p.mpCost, (p, v) => p.mpCost = v, 1.1f, true, 0.45f, 2.00f),
            new(p => p.arcaneDmg, (p, v) => p.arcaneDmg = v, 1.4f, false, 0.50f, 2.50f),
            new(p => p.magicCooldown, (p, v) => p.magicCooldown = v, 1.1f, true, 0.50f, 1.85f),
            new(p => p.magicXpGain, (p, v) => p.magicXpGain = v, 0.6f, false, 0.50f, 2.25f),
            new(p => p.arcaneRes, (p, v) => p.arcaneRes = v, 1.0f, false, 0.50f, 2.00f),

            // Might (6)
            new(p => p.maxSP, (p, v) => p.maxSP = v, 1.0f, false, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
            new(p => p.spRegenRate, (p, v) => p.spRegenRate = v, 1.1f, false, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
            new(p => p.spCost, (p, v) => p.spCost = v, 1.1f, true, 0.45f, 2.00f),
            new(p => p.mightPwr, (p, v) => p.mightPwr = v, 1.4f, false, 0.50f, 2.50f),
            new(p => p.mightCooldown, (p, v) => p.mightCooldown = v, 1.1f, true, 0.50f, 1.85f),
            new(p => p.mightXpGain, (p, v) => p.mightXpGain = v, 0.6f, false, 0.50f, 2.25f),

            // General RimWorld pawn stats (8)
            new(p => p.psychicSensitivity, (p, v) => p.psychicSensitivity = v, 0.4f, false, 0.40f, 2.10f, true),
            new(p => p.moveSpeed, (p, v) => p.moveSpeed = v, 1.5f, false, 0.70f, 1.45f, true),
            new(p => p.meleeDamageFactor, (p, v) => p.meleeDamageFactor = v, 1.1f, false, 0.60f, 1.70f, true),
            new(p => p.rangedCooldown, (p, v) => p.rangedCooldown = v, 1.1f, true, 0.65f, 1.55f, true),
            new(p => p.incomingDamageFactor, (p, v) => p.incomingDamageFactor = v, 1.6f, true, 0.65f, 1.50f, true),
            new(p => p.globalLearningFactor, (p, v) => p.globalLearningFactor = v, 0.7f, false, 0.60f, 1.60f, true),
            new(p => p.mentalBreakThreshold, (p, v) => p.mentalBreakThreshold = v, 0.7f, true, 0.65f, 1.45f, true),
            new(p => p.workSpeedGlobal, (p, v) => p.workSpeedGlobal = v, 1.4f, false, 0.65f, 1.55f, true)
        };

        public static ProfileBudget CalculateBudget(RaceProfile p, bool includePawnStats = true)
        {
            if (p == null) return default;
            float pos = 0f;
            float neg = 0f;
            for (int i = 0; i < BudgetEntries.Length; i++)
            {
                var e = BudgetEntries[i];
                if (e.IsPawnStat && !includePawnStats) continue;
                float val = e.Get(p);
                float signed = (e.LowerIsBetter ? (1f - val) : (val - 1f)) * 100f * e.Weight;
                if (signed >= 0f) pos += signed;
                else neg += -signed;
            }
            return new ProfileBudget(pos, neg);
        }

        private static void BalanceProfileToBudget(RaceProfile p, System.Random rng, bool includePawnStats, float targetScore, float tolerance)
        {
            tolerance = Math.Max(0f, tolerance);
            var pool = new List<StatBudgetEntry>(BudgetEntries.Length);
            for (int i = 0; i < BudgetEntries.Length; i++)
            {
                if (!BudgetEntries[i].IsPawnStat || includePawnStats)
                    pool.Add(BudgetEntries[i]);
            }
            if (pool.Count == 0) return;

            for (int iter = 0; iter < 240; iter++)
            {
                float diff = CalculateBudget(p, includePawnStats).Net - targetScore;
                if (Mathf.Abs(diff) <= tolerance) break;

                // diff > 0 => profile is too strong; shift value toward penalty direction.
                // diff < 0 => profile is too weak; shift value toward bonus direction.
                bool needWeaker = diff > 0f;

                // Collect candidates that still have headroom in the needed direction.
                // Prefer balancing stats currently leaning the opposite way so no single huge debuff dominates.
                var preferred = new List<StatBudgetEntry>();
                var fallback = new List<StatBudgetEntry>();
                for (int i = 0; i < pool.Count; i++)
                {
                    var e = pool[i];
                    float v = e.Get(p);
                    bool increaseRaw = needWeaker ? e.LowerIsBetter : !e.LowerIsBetter;
                    bool hasRoom = increaseRaw ? (v < e.Max - 0.009f) : (v > e.Min + 0.009f);
                    if (!hasRoom) continue;

                    float signed = (e.LowerIsBetter ? (1f - v) : (v - 1f)) * 100f * e.Weight;
                    bool onExcessSide = needWeaker ? (signed > 1f) : (signed < -1f);
                    if (onExcessSide) preferred.Add(e);
                    else fallback.Add(e);
                }

                var pickList = preferred.Count > 0 ? preferred : fallback;
                if (pickList.Count == 0) break;

                var chosen = pickList[rng.Next(pickList.Count)];
                float cur = chosen.Get(p);
                float maxStep = Mathf.Clamp(Mathf.Abs(diff) / (100f * chosen.Weight), 0.01f, 0.05f);
                float step = (float)Math.Max(0.01, Math.Round(maxStep, 2));
                bool up = needWeaker ? chosen.LowerIsBetter : !chosen.LowerIsBetter;
                float next = RaceProfile.Clamp(cur + (up ? step : -step), chosen.Min, chosen.Max);
                if (Mathf.Abs(next - cur) < 0.005f) continue;
                chosen.Set(p, next);
            }
        }

        /// <summary>
        /// Deterministic per-profile randomizer. Supports positive bonuses AND negative penalties,
        /// randomized mage/fighter spawn chances, and randomized per-class weights.
        /// </summary>
        public static void RandomizeProfile(
            RaceProfile p,
            RaceIdentityEntry entry,
            int seed,
            float variance,
            bool includeNegatives,
            bool includeClassWeights,
            bool includePawnStats,
            bool biasByArchetype,
            IReadOnlyList<string> availableClassKeys)
            => RandomizeProfile(p, entry, seed, variance, includeNegatives, includeClassWeights, includePawnStats, biasByArchetype, availableClassKeys,
                balanceBudget: false, targetScore: 0f, budgetTolerance: 6f);

        public static void RandomizeProfile(
            RaceProfile p,
            RaceIdentityEntry entry,
            int seed,
            float variance,
            bool includeNegatives,
            bool includeClassWeights,
            bool includePawnStats,
            bool biasByArchetype,
            IReadOnlyList<string> availableClassKeys,
            bool balanceBudget,
            float targetScore,
            float budgetTolerance)
        {
            if (p == null) return;
            variance = Mathf.Clamp(variance, 0.05f, 0.85f);

            int h = StableHash(seed, p.profileKey);
            var rng = new System.Random(h);

            p.ResetToNeutral();
            if (biasByArchetype && entry != null && entry.DetectedArchetype != ArchetypeKind.None && entry.DetectedArchetype != ArchetypeKind.BalancedNomad)
            {
                ApplyPreset(p, entry.DetectedArchetype);
                p.appliedPreset = $"Random ({entry.DetectedArchetype})";
            }
            else
            {
                p.enabled = true;
                p.appliedPreset = "Random";
            }

            float Jitter(float baseVal, float scale, float min, float max)
            {
                float lo = includeNegatives ? -variance * scale : 0f;
                float hi = variance * scale;
                double u = rng.NextDouble();
                float delta = (float)(lo + (hi - lo) * u);
                return RaceProfile.Clamp(baseVal * (1f + delta), min, max);
            }

            // Class spawn chances (wide playful swing: e.g. rare mage race vs arcane race)
            p.mageChanceMult = Jitter(p.mageChanceMult, 1.4f, 0.10f, 3.50f);
            p.fighterChanceMult = Jitter(p.fighterChanceMult, 1.4f, 0.10f, 3.50f);
            p.supportTraitChanceMult = Jitter(p.supportTraitChanceMult, 1.1f, 0.25f, 2.50f);

            // Magic stats
            p.maxMP = Jitter(p.maxMP, 1.0f, RaceProfile.MinStatMult, RaceProfile.MaxStatMult);
            p.mpRegenRate = Jitter(p.mpRegenRate, 1.0f, RaceProfile.MinStatMult, RaceProfile.MaxStatMult);
            p.mpCost = Jitter(p.mpCost, 0.75f, 0.45f, 2.00f);
            p.arcaneDmg = Jitter(p.arcaneDmg, 0.90f, 0.50f, 2.50f);
            p.magicCooldown = Jitter(p.magicCooldown, 0.65f, 0.50f, 1.85f);
            p.magicXpGain = Jitter(p.magicXpGain, 0.90f, 0.50f, 2.25f);
            p.arcaneRes = Jitter(p.arcaneRes, 0.75f, 0.50f, 2.00f);

            // Might stats
            p.maxSP = Jitter(p.maxSP, 1.0f, RaceProfile.MinStatMult, RaceProfile.MaxStatMult);
            p.spRegenRate = Jitter(p.spRegenRate, 1.0f, RaceProfile.MinStatMult, RaceProfile.MaxStatMult);
            p.spCost = Jitter(p.spCost, 0.75f, 0.45f, 2.00f);
            p.mightPwr = Jitter(p.mightPwr, 0.90f, 0.50f, 2.50f);
            p.mightCooldown = Jitter(p.mightCooldown, 0.65f, 0.50f, 1.85f);
            p.mightXpGain = Jitter(p.mightXpGain, 0.90f, 0.50f, 2.25f);

            // Optional general pawn stats (gentler swing so races remain fun & playable!)
            if (includePawnStats)
            {
                p.psychicSensitivity = Jitter(p.psychicSensitivity, 0.85f, 0.40f, 2.10f);
                p.moveSpeed = Jitter(p.moveSpeed, 0.40f, 0.70f, 1.45f);
                p.meleeDamageFactor = Jitter(p.meleeDamageFactor, 0.60f, 0.60f, 1.70f);
                p.rangedCooldown = Jitter(p.rangedCooldown, 0.45f, 0.65f, 1.55f);
                p.incomingDamageFactor = Jitter(p.incomingDamageFactor, 0.45f, 0.65f, 1.50f);
                p.globalLearningFactor = Jitter(p.globalLearningFactor, 0.55f, 0.60f, 1.60f);
                p.mentalBreakThreshold = Jitter(p.mentalBreakThreshold, 0.40f, 0.65f, 1.45f);
                p.workSpeedGlobal = Jitter(p.workSpeedGlobal, 0.45f, 0.65f, 1.55f);
            }

            // Optional per-class weight randomization (favors 3-6 classes and suppresses 0-3)
            if (includeClassWeights && availableClassKeys != null && availableClassKeys.Count > 0)
            {
                int favored = rng.Next(2, Math.Min(6, availableClassKeys.Count + 1));
                int penalized = includeNegatives ? rng.Next(0, Math.Min(5, availableClassKeys.Count)) : 0;

                for (int i = 0; i < favored; i++)
                {
                    string k = availableClassKeys[rng.Next(availableClassKeys.Count)];
                    float mult = RaceProfile.Clamp(1.5f + (float)rng.NextDouble() * 2.5f, 1.2f, 4.5f);
                    p.SetClassWeight(k, mult);
                }
                for (int i = 0; i < penalized; i++)
                {
                    string k = availableClassKeys[rng.Next(availableClassKeys.Count)];
                    float mult = rng.NextDouble() < 0.20 ? 0f : RaceProfile.Clamp(0.15f + (float)rng.NextDouble() * 0.45f, 0.1f, 0.65f);
                    p.SetClassWeight(k, mult);
                }
            }

            if (balanceBudget && includeNegatives)
            {
                BalanceProfileToBudget(p, rng, includePawnStats, targetScore, budgetTolerance);
            }

            p.Normalize();
        }

        private static int StableHash(int seed, string key)
        {
            unchecked
            {
                uint h = (uint)seed ^ 0x811c9dc5u;
                if (!string.IsNullOrEmpty(key))
                {
                    for (int i = 0; i < key.Length; i++)
                    {
                        h ^= key[i];
                        h *= 16777619u;
                    }
                }
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (int)(h & 0x7fffffff);
            }
        }
    }
}
