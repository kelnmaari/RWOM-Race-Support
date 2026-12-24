using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    public enum ProfileStackMode
    {
        XenotypeOverridesRace = 0,
        RaceOverridesXenotype = 1,
        CombineMultiplicative = 2
    }

    public enum FactionCompatMode
    {
        MultiplyRespectBans = 0,
        DeferCustomizedClasses = 1,
        RaceSupportOverridesFaction = 2
    }

    public enum FantasyCeCompatMode
    {
        SmartRespect = 0,
        FullDeferClassRolls = 1,
        IgnoreFantasyCe = 2
    }

    public enum RaceEntryKind
    {
        Xenotype = 0,
        Race = 1
    }

    public enum ArchetypeKind
    {
        None = 0,
        ArcaneElfFey = 1,
        SturdyDwarfGolem = 2,
        BrutalOrcWarrior = 3,
        DarkVampireUndead = 4,
        DraconicReptilian = 5,
        NimbleBeastkin = 6,
        SyntheticConstruct = 7,
        ExoticBioInsectSlime = 8,
        CelestialAngelic = 9,
        InfernalDemonic = 10,
        BalancedNomad = 11
    }

    public sealed class RaceIdentityEntry
    {
        public string ProfileKey;
        public RaceEntryKind Kind;
        public string DefName;
        public string Label;
        public string SourceMod;
        public string SourcePackageId;
        public bool IsHumanBase;
        public bool IsBaseliner;
        public bool IsCustomHarOrAlien;
        public ArchetypeKind DetectedArchetype;

        public string Badge => Kind == RaceEntryKind.Xenotype ? "Xeno" : (IsCustomHarOrAlien ? "HAR/Race" : "Race");
    }

    /// <summary>
    /// Stores all multipliers as linear scale factors (1.0f = neutral / no change).
    /// Supports both positive bonuses and negative penalties cleanly.
    /// </summary>
    public sealed class RaceProfile : IExposable
    {
        public const float MinClassSpawnMult = 0f;
        public const float MaxClassSpawnMult = 5f;
        public const float MinClassWeight = 0f;
        public const float MaxClassWeight = 5f;
        public const float MinStatMult = 0.25f;
        public const float MaxStatMult = 3.0f;
        public const float MinPawnStatMult = 0.40f;
        public const float MaxPawnStatMult = 2.50f;

        public string profileKey = string.Empty;
        public bool enabled = false;
        public string appliedPreset = string.Empty;

        // Spawn chance multipliers (applied to RWoM roll pools during pawn generation)
        public float mageChanceMult = 1f;
        public float fighterChanceMult = 1f;
        public float supportTraitChanceMult = 1f;

        // Per-class weight overrides (key = FactionClassEntry.Key, value = 0.0..5.0; missing = 1.0)
        public Dictionary<string, float> classWeights = new Dictionary<string, float>(StringComparer.Ordinal);

        // Magic multipliers (1.0 = neutral)
        public float maxMP = 1f;
        public float mpRegenRate = 1f;
        public float mpCost = 1f;          // lower = cheaper (bonus), higher = costlier (penalty)
        public float arcaneDmg = 1f;
        public float magicCooldown = 1f;   // lower = faster (bonus), higher = slower (penalty)
        public float magicXpGain = 1f;
        public float arcaneRes = 1f;

        // Might multipliers (1.0 = neutral)
        public float maxSP = 1f;
        public float spRegenRate = 1f;
        public float spCost = 1f;          // lower = cheaper (bonus), higher = costlier (penalty)
        public float mightPwr = 1f;
        public float mightCooldown = 1f;   // lower = faster (bonus), higher = slower (penalty)
        public float mightXpGain = 1f;

        // General RimWorld pawn stat multipliers (1.0 = neutral)
        public float psychicSensitivity = 1f;
        public float moveSpeed = 1f;
        public float meleeDamageFactor = 1f;
        public float rangedCooldown = 1f;      // lower = faster shooting
        public float incomingDamageFactor = 1f; // lower = tougher
        public float globalLearningFactor = 1f;
        public float mentalBreakThreshold = 1f; // lower = calmer/stronger mind
        public float workSpeedGlobal = 1f;

        public static string BuildXenotypeKey(string defName) => "xeno:" + defName;
        public static string BuildRaceKey(string defName) => "race:" + defName;

        public static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 1f;
            return (float)Math.Round(Mathf.Clamp(v, min, max), 2);
        }

        public float GetClassWeight(string classKey)
        {
            if (string.IsNullOrEmpty(classKey) || classWeights == null) return 1f;
            return classWeights.TryGetValue(classKey, out float v) ? Clamp(v, MinClassWeight, MaxClassWeight) : 1f;
        }

        public void SetClassWeight(string classKey, float value)
        {
            if (string.IsNullOrEmpty(classKey)) return;
            classWeights ??= new Dictionary<string, float>(StringComparer.Ordinal);
            float c = Clamp(value, MinClassWeight, MaxClassWeight);
            if (Mathf.Abs(c - 1f) < 0.005f) classWeights.Remove(classKey);
            else classWeights[classKey] = c;
        }

        public bool HasAnyModification()
        {
            if (!enabled) return false;
            if (!IsNeutral(mageChanceMult) || !IsNeutral(fighterChanceMult) || !IsNeutral(supportTraitChanceMult)) return true;
            if (classWeights != null && classWeights.Count > 0) return true;
            if (!IsNeutral(maxMP) || !IsNeutral(mpRegenRate) || !IsNeutral(mpCost) || !IsNeutral(arcaneDmg) || !IsNeutral(magicCooldown) || !IsNeutral(magicXpGain) || !IsNeutral(arcaneRes)) return true;
            if (!IsNeutral(maxSP) || !IsNeutral(spRegenRate) || !IsNeutral(spCost) || !IsNeutral(mightPwr) || !IsNeutral(mightCooldown) || !IsNeutral(mightXpGain)) return true;
            if (!IsNeutral(psychicSensitivity) || !IsNeutral(moveSpeed) || !IsNeutral(meleeDamageFactor) || !IsNeutral(rangedCooldown) || !IsNeutral(incomingDamageFactor) || !IsNeutral(globalLearningFactor) || !IsNeutral(mentalBreakThreshold) || !IsNeutral(workSpeedGlobal)) return true;
            return false;
        }

        public static bool IsNeutral(float v) => Mathf.Abs(v - 1f) < 0.005f;

        public void ResetToNeutral()
        {
            enabled = false;
            appliedPreset = string.Empty;
            mageChanceMult = 1f;
            fighterChanceMult = 1f;
            supportTraitChanceMult = 1f;
            classWeights?.Clear();
            maxMP = mpRegenRate = mpCost = arcaneDmg = magicCooldown = magicXpGain = arcaneRes = 1f;
            maxSP = spRegenRate = spCost = mightPwr = mightCooldown = mightXpGain = 1f;
            psychicSensitivity = moveSpeed = meleeDamageFactor = rangedCooldown = incomingDamageFactor = globalLearningFactor = mentalBreakThreshold = workSpeedGlobal = 1f;
        }

        public RaceProfile Clone(string newKey)
        {
            var copy = new RaceProfile
            {
                profileKey = newKey,
                enabled = enabled,
                appliedPreset = appliedPreset,
                mageChanceMult = mageChanceMult,
                fighterChanceMult = fighterChanceMult,
                supportTraitChanceMult = supportTraitChanceMult,
                classWeights = new Dictionary<string, float>(classWeights ?? new Dictionary<string, float>(), StringComparer.Ordinal),
                maxMP = maxMP,
                mpRegenRate = mpRegenRate,
                mpCost = mpCost,
                arcaneDmg = arcaneDmg,
                magicCooldown = magicCooldown,
                magicXpGain = magicXpGain,
                arcaneRes = arcaneRes,
                maxSP = maxSP,
                spRegenRate = spRegenRate,
                spCost = spCost,
                mightPwr = mightPwr,
                mightCooldown = mightCooldown,
                mightXpGain = mightXpGain,
                psychicSensitivity = psychicSensitivity,
                moveSpeed = moveSpeed,
                meleeDamageFactor = meleeDamageFactor,
                rangedCooldown = rangedCooldown,
                incomingDamageFactor = incomingDamageFactor,
                globalLearningFactor = globalLearningFactor,
                mentalBreakThreshold = mentalBreakThreshold,
                workSpeedGlobal = workSpeedGlobal
            };
            return copy;
        }

        public void Normalize()
        {
            mageChanceMult = Clamp(mageChanceMult, MinClassSpawnMult, MaxClassSpawnMult);
            fighterChanceMult = Clamp(fighterChanceMult, MinClassSpawnMult, MaxClassSpawnMult);
            supportTraitChanceMult = Clamp(supportTraitChanceMult, MinClassSpawnMult, MaxClassSpawnMult);
            maxMP = Clamp(maxMP, MinStatMult, MaxStatMult);
            mpRegenRate = Clamp(mpRegenRate, MinStatMult, MaxStatMult);
            mpCost = Clamp(mpCost, 0.40f, 2.50f);
            arcaneDmg = Clamp(arcaneDmg, MinStatMult, MaxStatMult);
            magicCooldown = Clamp(magicCooldown, 0.40f, 2.50f);
            magicXpGain = Clamp(magicXpGain, MinStatMult, MaxStatMult);
            arcaneRes = Clamp(arcaneRes, 0.40f, 2.50f);
            maxSP = Clamp(maxSP, MinStatMult, MaxStatMult);
            spRegenRate = Clamp(spRegenRate, MinStatMult, MaxStatMult);
            spCost = Clamp(spCost, 0.40f, 2.50f);
            mightPwr = Clamp(mightPwr, MinStatMult, MaxStatMult);
            mightCooldown = Clamp(mightCooldown, 0.40f, 2.50f);
            mightXpGain = Clamp(mightXpGain, MinStatMult, MaxStatMult);
            psychicSensitivity = Clamp(psychicSensitivity, MinPawnStatMult, MaxPawnStatMult);
            moveSpeed = Clamp(moveSpeed, 0.55f, 1.80f);
            meleeDamageFactor = Clamp(meleeDamageFactor, MinPawnStatMult, MaxPawnStatMult);
            rangedCooldown = Clamp(rangedCooldown, 0.50f, 2.00f);
            incomingDamageFactor = Clamp(incomingDamageFactor, 0.50f, 2.00f);
            globalLearningFactor = Clamp(globalLearningFactor, MinPawnStatMult, MaxPawnStatMult);
            mentalBreakThreshold = Clamp(mentalBreakThreshold, 0.50f, 1.80f);
            workSpeedGlobal = Clamp(workSpeedGlobal, MinPawnStatMult, MaxPawnStatMult);
            classWeights ??= new Dictionary<string, float>(StringComparer.Ordinal);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref profileKey, "profileKey", string.Empty);
            Scribe_Values.Look(ref enabled, "enabled", false);
            Scribe_Values.Look(ref appliedPreset, "appliedPreset", string.Empty);
            Scribe_Values.Look(ref mageChanceMult, "mageChanceMult", 1f);
            Scribe_Values.Look(ref fighterChanceMult, "fighterChanceMult", 1f);
            Scribe_Values.Look(ref supportTraitChanceMult, "supportTraitChanceMult", 1f);
            Scribe_Collections.Look(ref classWeights, "classWeights", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref maxMP, "maxMP", 1f);
            Scribe_Values.Look(ref mpRegenRate, "mpRegenRate", 1f);
            Scribe_Values.Look(ref mpCost, "mpCost", 1f);
            Scribe_Values.Look(ref arcaneDmg, "arcaneDmg", 1f);
            Scribe_Values.Look(ref magicCooldown, "magicCooldown", 1f);
            Scribe_Values.Look(ref magicXpGain, "magicXpGain", 1f);
            Scribe_Values.Look(ref arcaneRes, "arcaneRes", 1f);
            Scribe_Values.Look(ref maxSP, "maxSP", 1f);
            Scribe_Values.Look(ref spRegenRate, "spRegenRate", 1f);
            Scribe_Values.Look(ref spCost, "spCost", 1f);
            Scribe_Values.Look(ref mightPwr, "mightPwr", 1f);
            Scribe_Values.Look(ref mightCooldown, "mightCooldown", 1f);
            Scribe_Values.Look(ref mightXpGain, "mightXpGain", 1f);
            Scribe_Values.Look(ref psychicSensitivity, "psychicSensitivity", 1f);
            Scribe_Values.Look(ref moveSpeed, "moveSpeed", 1f);
            Scribe_Values.Look(ref meleeDamageFactor, "meleeDamageFactor", 1f);
            Scribe_Values.Look(ref rangedCooldown, "rangedCooldown", 1f);
            Scribe_Values.Look(ref incomingDamageFactor, "incomingDamageFactor", 1f);
            Scribe_Values.Look(ref globalLearningFactor, "globalLearningFactor", 1f);
            Scribe_Values.Look(ref mentalBreakThreshold, "mentalBreakThreshold", 1f);
            Scribe_Values.Look(ref workSpeedGlobal, "workSpeedGlobal", 1f);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Normalize();
            }
        }
    }

    public sealed class CustomRacePreset : IExposable
    {
        public const int MaxNameLength = 48;

        public string id = string.Empty;
        public string name = string.Empty;
        public RaceProfile template = new RaceProfile();

        public void EnsureValid()
        {
            if (string.IsNullOrEmpty(id))
                id = Guid.NewGuid().ToString("N");
            name = SanitizeName(name);
            template ??= new RaceProfile();
            template.enabled = true;
            template.appliedPreset = name;
            template.Normalize();
        }

        public static string SanitizeName(string raw)
        {
            string s = (raw ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length > MaxNameLength) s = s.Substring(0, MaxNameLength).Trim();
            return string.IsNullOrEmpty(s) ? "Custom Preset" : s;
        }

        public void ApplyTo(RaceProfile target, string targetKey)
        {
            if (target == null) return;
            EnsureValid();
            var copy = template.Clone(targetKey);
            target.profileKey = targetKey;
            target.enabled = true;
            target.appliedPreset = name;
            target.mageChanceMult = copy.mageChanceMult;
            target.fighterChanceMult = copy.fighterChanceMult;
            target.supportTraitChanceMult = copy.supportTraitChanceMult;
            target.classWeights = copy.classWeights;
            target.maxMP = copy.maxMP;
            target.mpRegenRate = copy.mpRegenRate;
            target.mpCost = copy.mpCost;
            target.arcaneDmg = copy.arcaneDmg;
            target.magicCooldown = copy.magicCooldown;
            target.magicXpGain = copy.magicXpGain;
            target.arcaneRes = copy.arcaneRes;
            target.maxSP = copy.maxSP;
            target.spRegenRate = copy.spRegenRate;
            target.spCost = copy.spCost;
            target.mightPwr = copy.mightPwr;
            target.mightCooldown = copy.mightCooldown;
            target.mightXpGain = copy.mightXpGain;
            target.psychicSensitivity = copy.psychicSensitivity;
            target.moveSpeed = copy.moveSpeed;
            target.meleeDamageFactor = copy.meleeDamageFactor;
            target.rangedCooldown = copy.rangedCooldown;
            target.incomingDamageFactor = copy.incomingDamageFactor;
            target.globalLearningFactor = copy.globalLearningFactor;
            target.mentalBreakThreshold = copy.mentalBreakThreshold;
            target.workSpeedGlobal = copy.workSpeedGlobal;
            target.Normalize();
        }

        public CustomRacePreset Clone()
        {
            EnsureValid();
            var copy = new CustomRacePreset
            {
                id = id,
                name = name,
                template = template.Clone(string.Empty)
            };
            copy.template.enabled = true;
            copy.template.appliedPreset = name;
            return copy;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id", string.Empty);
            Scribe_Values.Look(ref name, "name", string.Empty);
            Scribe_Deep.Look(ref template, "template");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureValid();
            }
        }
    }

    public sealed class EffectiveModifiers
    {
        public bool Active;
        public bool FromWorldRoll;
        public string SourceSummary = string.Empty;
        public string ActiveXenotypeDefName = string.Empty;
        public RaceProfile Primary;
        public RaceProfile Secondary;

        public float mageChanceMult = 1f;
        public float fighterChanceMult = 1f;
        public float supportTraitChanceMult = 1f;

        public float maxMP = 1f;
        public float mpRegenRate = 1f;
        public float mpCost = 1f;
        public float arcaneDmg = 1f;
        public float magicCooldown = 1f;
        public float magicXpGain = 1f;
        public float arcaneRes = 1f;

        public float maxSP = 1f;
        public float spRegenRate = 1f;
        public float spCost = 1f;
        public float mightPwr = 1f;
        public float mightCooldown = 1f;
        public float mightXpGain = 1f;

        public float psychicSensitivity = 1f;
        public float moveSpeed = 1f;
        public float meleeDamageFactor = 1f;
        public float rangedCooldown = 1f;
        public float incomingDamageFactor = 1f;
        public float globalLearningFactor = 1f;
        public float mentalBreakThreshold = 1f;
        public float workSpeedGlobal = 1f;

        public bool HasAnyMagicChange =>
            !RaceProfile.IsNeutral(maxMP) || !RaceProfile.IsNeutral(mpRegenRate) ||
            !RaceProfile.IsNeutral(mpCost) || !RaceProfile.IsNeutral(arcaneDmg) ||
            !RaceProfile.IsNeutral(magicCooldown) || !RaceProfile.IsNeutral(magicXpGain) ||
            !RaceProfile.IsNeutral(arcaneRes);

        public bool HasAnyMightChange =>
            !RaceProfile.IsNeutral(maxSP) || !RaceProfile.IsNeutral(spRegenRate) ||
            !RaceProfile.IsNeutral(spCost) || !RaceProfile.IsNeutral(mightPwr) ||
            !RaceProfile.IsNeutral(mightCooldown) || !RaceProfile.IsNeutral(mightXpGain) ||
            !RaceProfile.IsNeutral(arcaneRes);

        public float GetClassWeightMult(string classKey)
        {
            if (Primary == null || string.IsNullOrEmpty(classKey)) return 1f;
            float w = Primary.GetClassWeight(classKey);
            if (Secondary != null)
            {
                w = RaceProfile.Clamp(w * Secondary.GetClassWeight(classKey), RaceProfile.MinClassWeight, RaceProfile.MaxClassWeight);
            }
            return w;
        }

        private static bool pawnStatsResolved;
        private static StatDef sPsychicSensitivity;
        private static StatDef sMoveSpeed;
        private static StatDef sMeleeDamageFactor;
        private static StatDef sRangedCooldown;
        private static StatDef sIncomingDamageFactor;
        private static StatDef sGlobalLearningFactor;
        private static StatDef sMentalBreakThreshold;
        private static StatDef sWorkSpeedGlobal;

        private static void EnsurePawnStatDefs()
        {
            if (pawnStatsResolved) return;
            pawnStatsResolved = true;
            sPsychicSensitivity = DefDatabase<StatDef>.GetNamedSilentFail("PsychicSensitivity");
            sMoveSpeed = DefDatabase<StatDef>.GetNamedSilentFail("MoveSpeed");
            sMeleeDamageFactor = DefDatabase<StatDef>.GetNamedSilentFail("MeleeDamageFactor");
            sRangedCooldown = DefDatabase<StatDef>.GetNamedSilentFail("RangedWeapon_Cooldown");
            sIncomingDamageFactor = DefDatabase<StatDef>.GetNamedSilentFail("IncomingDamageFactor");
            sGlobalLearningFactor = DefDatabase<StatDef>.GetNamedSilentFail("GlobalLearningFactor");
            sMentalBreakThreshold = DefDatabase<StatDef>.GetNamedSilentFail("MentalBreakThreshold");
            sWorkSpeedGlobal = DefDatabase<StatDef>.GetNamedSilentFail("WorkSpeedGlobal");
        }

        public bool HasAnyPawnStatChange =>
            !RaceProfile.IsNeutral(psychicSensitivity) || !RaceProfile.IsNeutral(moveSpeed) ||
            !RaceProfile.IsNeutral(meleeDamageFactor) || !RaceProfile.IsNeutral(rangedCooldown) ||
            !RaceProfile.IsNeutral(incomingDamageFactor) || !RaceProfile.IsNeutral(globalLearningFactor) ||
            !RaceProfile.IsNeutral(mentalBreakThreshold) || !RaceProfile.IsNeutral(workSpeedGlobal);

        public float GetPawnStatFactor(StatDef stat)
        {
            if (!Active || stat == null || !HasAnyPawnStatChange) return 1f;
            EnsurePawnStatDefs();
            if (sPsychicSensitivity != null)
            {
                if (ReferenceEquals(stat, sPsychicSensitivity)) return psychicSensitivity;
                if (ReferenceEquals(stat, sMoveSpeed)) return moveSpeed;
                if (ReferenceEquals(stat, sMeleeDamageFactor)) return meleeDamageFactor;
                if (ReferenceEquals(stat, sRangedCooldown)) return rangedCooldown;
                if (ReferenceEquals(stat, sIncomingDamageFactor)) return incomingDamageFactor;
                if (ReferenceEquals(stat, sGlobalLearningFactor)) return globalLearningFactor;
                if (ReferenceEquals(stat, sMentalBreakThreshold)) return mentalBreakThreshold;
                if (ReferenceEquals(stat, sWorkSpeedGlobal)) return workSpeedGlobal;
                return 1f;
            }
            return stat.defName switch
            {
                "PsychicSensitivity" => psychicSensitivity,
                "MoveSpeed" => moveSpeed,
                "MeleeDamageFactor" => meleeDamageFactor,
                "RangedWeapon_Cooldown" => rangedCooldown,
                "IncomingDamageFactor" => incomingDamageFactor,
                "GlobalLearningFactor" => globalLearningFactor,
                "MentalBreakThreshold" => mentalBreakThreshold,
                "WorkSpeedGlobal" => workSpeedGlobal,
                _ => 1f
            };
        }

        public static EffectiveModifiers FromSingle(RaceProfile p, string label, string xenotypeDefName)
        {
            if (p == null || !p.enabled) return new EffectiveModifiers { ActiveXenotypeDefName = xenotypeDefName ?? string.Empty };
            return new EffectiveModifiers
            {
                Active = true,
                SourceSummary = label ?? p.profileKey,
                ActiveXenotypeDefName = xenotypeDefName ?? string.Empty,
                Primary = p,
                mageChanceMult = p.mageChanceMult,
                fighterChanceMult = p.fighterChanceMult,
                supportTraitChanceMult = p.supportTraitChanceMult,
                maxMP = p.maxMP,
                mpRegenRate = p.mpRegenRate,
                mpCost = p.mpCost,
                arcaneDmg = p.arcaneDmg,
                magicCooldown = p.magicCooldown,
                magicXpGain = p.magicXpGain,
                arcaneRes = p.arcaneRes,
                maxSP = p.maxSP,
                spRegenRate = p.spRegenRate,
                spCost = p.spCost,
                mightPwr = p.mightPwr,
                mightCooldown = p.mightCooldown,
                mightXpGain = p.mightXpGain,
                psychicSensitivity = p.psychicSensitivity,
                moveSpeed = p.moveSpeed,
                meleeDamageFactor = p.meleeDamageFactor,
                rangedCooldown = p.rangedCooldown,
                incomingDamageFactor = p.incomingDamageFactor,
                globalLearningFactor = p.globalLearningFactor,
                mentalBreakThreshold = p.mentalBreakThreshold,
                workSpeedGlobal = p.workSpeedGlobal
            };
        }

        public static EffectiveModifiers Combine(RaceProfile a, RaceProfile b, string summary, string xenotypeDefName)
        {
            if (a == null || !a.enabled) return FromSingle(b, summary, xenotypeDefName);
            if (b == null || !b.enabled) return FromSingle(a, summary, xenotypeDefName);

            return new EffectiveModifiers
            {
                Active = true,
                SourceSummary = summary,
                ActiveXenotypeDefName = xenotypeDefName ?? string.Empty,
                Primary = a,
                Secondary = b,
                mageChanceMult = RaceProfile.Clamp(a.mageChanceMult * b.mageChanceMult, RaceProfile.MinClassSpawnMult, RaceProfile.MaxClassSpawnMult),
                fighterChanceMult = RaceProfile.Clamp(a.fighterChanceMult * b.fighterChanceMult, RaceProfile.MinClassSpawnMult, RaceProfile.MaxClassSpawnMult),
                supportTraitChanceMult = RaceProfile.Clamp(a.supportTraitChanceMult * b.supportTraitChanceMult, RaceProfile.MinClassSpawnMult, RaceProfile.MaxClassSpawnMult),
                maxMP = RaceProfile.Clamp(a.maxMP * b.maxMP, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                mpRegenRate = RaceProfile.Clamp(a.mpRegenRate * b.mpRegenRate, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                mpCost = RaceProfile.Clamp(a.mpCost * b.mpCost, 0.40f, 2.50f),
                arcaneDmg = RaceProfile.Clamp(a.arcaneDmg * b.arcaneDmg, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                magicCooldown = RaceProfile.Clamp(a.magicCooldown * b.magicCooldown, 0.40f, 2.50f),
                magicXpGain = RaceProfile.Clamp(a.magicXpGain * b.magicXpGain, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                arcaneRes = RaceProfile.Clamp(a.arcaneRes * b.arcaneRes, 0.40f, 2.50f),
                maxSP = RaceProfile.Clamp(a.maxSP * b.maxSP, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                spRegenRate = RaceProfile.Clamp(a.spRegenRate * b.spRegenRate, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                spCost = RaceProfile.Clamp(a.spCost * b.spCost, 0.40f, 2.50f),
                mightPwr = RaceProfile.Clamp(a.mightPwr * b.mightPwr, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                mightCooldown = RaceProfile.Clamp(a.mightCooldown * b.mightCooldown, 0.40f, 2.50f),
                mightXpGain = RaceProfile.Clamp(a.mightXpGain * b.mightXpGain, RaceProfile.MinStatMult, RaceProfile.MaxStatMult),
                psychicSensitivity = RaceProfile.Clamp(a.psychicSensitivity * b.psychicSensitivity, RaceProfile.MinPawnStatMult, RaceProfile.MaxPawnStatMult),
                moveSpeed = RaceProfile.Clamp(a.moveSpeed * b.moveSpeed, 0.55f, 1.80f),
                meleeDamageFactor = RaceProfile.Clamp(a.meleeDamageFactor * b.meleeDamageFactor, RaceProfile.MinPawnStatMult, RaceProfile.MaxPawnStatMult),
                rangedCooldown = RaceProfile.Clamp(a.rangedCooldown * b.rangedCooldown, 0.50f, 2.00f),
                incomingDamageFactor = RaceProfile.Clamp(a.incomingDamageFactor * b.incomingDamageFactor, 0.50f, 2.00f),
                globalLearningFactor = RaceProfile.Clamp(a.globalLearningFactor * b.globalLearningFactor, RaceProfile.MinPawnStatMult, RaceProfile.MaxPawnStatMult),
                mentalBreakThreshold = RaceProfile.Clamp(a.mentalBreakThreshold * b.mentalBreakThreshold, 0.50f, 1.80f),
                workSpeedGlobal = RaceProfile.Clamp(a.workSpeedGlobal * b.workSpeedGlobal, RaceProfile.MinPawnStatMult, RaceProfile.MaxPawnStatMult)
            };
        }
    }
}
