using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using TorannMagic.ModOptions;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    public sealed class GenerationContext
    {
        public XenotypeDef Xenotype;
        public bool IsForcedCustomXenotype;
    }

    public sealed class AppliedMagicState
    {
        public float MaxMP = 1f;
        public float MpRegen = 1f;
    }

    public sealed class AppliedMightState
    {
        public float MaxSP = 1f;
        public float SpRegen = 1f;
    }

    public static class RaceSupportEngine
    {
        private sealed class CachedResolution
        {
            public int Version;
            public object WorldRef;
            public ThingDef PawnDef;
            public XenotypeDef XenoDef;
            public bool IsForcedCustom;
            public bool BiotechActive;
            public EffectiveModifiers Modifiers;
        }

        private static int cacheVersion = 1;
        private static readonly ConditionalWeakTable<Pawn, CachedResolution> resolutionCache = new ConditionalWeakTable<Pawn, CachedResolution>();
        private static readonly ConditionalWeakTable<Pawn, GenerationContext> genContexts = new ConditionalWeakTable<Pawn, GenerationContext>();
        private static readonly ConditionalWeakTable<CompAbilityUserMagic, AppliedMagicState> appliedMagic = new ConditionalWeakTable<CompAbilityUserMagic, AppliedMagicState>();
        private static readonly ConditionalWeakTable<CompAbilityUserMight, AppliedMightState> appliedMight = new ConditionalWeakTable<CompAbilityUserMight, AppliedMightState>();

        public static void InvalidateCache()
        {
            cacheVersion++;
        }

        private static readonly FieldInfo LastBaseMaxMPField = AccessTools.Field(typeof(CompAbilityUserMagic), "lastResolvedBaseMaxMP");
        private static readonly FieldInfo LastBaseMpRegenField = AccessTools.Field(typeof(CompAbilityUserMagic), "lastResolvedBaseMpRegen");
        private static readonly FieldInfo LastBaseMaxSPField = AccessTools.Field(typeof(CompAbilityUserMight), "lastResolvedBaseMaxSP");
        private static readonly FieldInfo LastBaseSpRegenField = AccessTools.Field(typeof(CompAbilityUserMight), "lastResolvedBaseSpRegen");
        private static readonly FieldInfo MagicDataField = AccessTools.Field(typeof(CompAbilityUserMagic), "magicData");
        private static readonly FieldInfo MightDataField = AccessTools.Field(typeof(CompAbilityUserMight), "mightData");
        private static readonly MethodInfo ResolveMagicMethod = AccessTools.DeclaredMethod(typeof(CompAbilityUserMagic), "ResolveEnchantments", new[] { typeof(bool) });
        private static readonly MethodInfo ResolveMightMethod = AccessTools.DeclaredMethod(typeof(CompAbilityUserMight), "ResolveSustainedSkills", new[] { typeof(bool) });

        public static void RecordGenerationContext(Pawn pawn, XenotypeDef xenotype, bool isForcedCustom)
        {
            if (pawn == null) return;
            genContexts.Remove(pawn);
            genContexts.Add(pawn, new GenerationContext
            {
                Xenotype = xenotype,
                IsForcedCustomXenotype = isForcedCustom
            });
            resolutionCache.Remove(pawn);
        }

        public static void ClearGenerationContext(Pawn pawn)
        {
            if (pawn == null) return;
            genContexts.Remove(pawn);
            resolutionCache.Remove(pawn);
        }

        public static bool TryGetXenotypeForPawn(Pawn pawn, out XenotypeDef xenotype, out bool isForcedCustom)
        {
            xenotype = null;
            isForcedCustom = false;
            if (pawn == null || !ModsConfig.BiotechActive) return false;

            if (genContexts.TryGetValue(pawn, out var ctx))
            {
                xenotype = ctx.Xenotype;
                isForcedCustom = ctx.IsForcedCustomXenotype;
                return xenotype != null || isForcedCustom;
            }

            if (pawn.genes != null)
            {
                isForcedCustom = pawn.genes.UniqueXenotype;
                xenotype = pawn.genes.Xenotype;
                return xenotype != null;
            }
            return false;
        }

        public static RaceProfile GetActiveProfile(string profileKey, out bool fromWorld)
        {
            fromWorld = false;
            var wc = WorldComponent_RaceSupport.Current;
            if (wc != null && wc.initializedForWorld)
            {
                var wp = wc.GetProfile(profileKey);
                if (wp != null)
                {
                    fromWorld = true;
                    return wp.enabled ? wp : null;
                }
            }
            var settings = RaceSupportSettings.Instance;
            var sp = settings?.GetProfile(profileKey);
            return (sp != null && sp.enabled) ? sp : null;
        }

        public static EffectiveModifiers ResolveForPawn(Pawn pawn, bool forGeneration = false)
        {
            var settings = RaceSupportSettings.Instance;
            if (settings == null || !settings.enabled || pawn?.def == null)
                return null;
            if (pawn.RaceProps?.Humanlike != true)
                return null;

            // Hot path (StatWorker.GetValueUnfinalized, tooltips, hediff comps): zero-alloc O(1) cache lookup.
            if (!forGeneration)
            {
                bool biotech = ModsConfig.BiotechActive;
                object curWorld = Find.World;
                XenotypeDef liveXeno = null;
                bool liveForced = false;
                if (biotech)
                {
                    if (genContexts.TryGetValue(pawn, out var gctx))
                    {
                        liveXeno = gctx.Xenotype;
                        liveForced = gctx.IsForcedCustomXenotype;
                    }
                    else if (pawn.genes != null)
                    {
                        liveForced = pawn.genes.UniqueXenotype;
                        liveXeno = pawn.genes.Xenotype;
                    }
                }

                if (resolutionCache.TryGetValue(pawn, out var cached)
                    && cached.Version == cacheVersion
                    && ReferenceEquals(cached.WorldRef, curWorld)
                    && ReferenceEquals(cached.PawnDef, pawn.def)
                    && cached.BiotechActive == biotech
                    && ReferenceEquals(cached.XenoDef, liveXeno)
                    && cached.IsForcedCustom == liveForced)
                {
                    return cached.Modifiers;
                }

                var computed = ComputeForPawn(pawn, settings);
                if (cached == null)
                {
                    cached = new CachedResolution();
                    resolutionCache.Add(pawn, cached);
                }
                cached.Version = cacheVersion;
                cached.WorldRef = curWorld;
                cached.PawnDef = pawn.def;
                cached.BiotechActive = biotech;
                cached.XenoDef = liveXeno;
                cached.IsForcedCustom = liveForced;
                cached.Modifiers = computed;
                return computed;
            }

            return ComputeForPawn(pawn, settings);
        }

        private static EffectiveModifiers ComputeForPawn(Pawn pawn, RaceSupportSettings settings)
        {
            string raceKey = RaceProfile.BuildRaceKey(pawn.def.defName);
            RaceProfile raceProfile = GetActiveProfile(raceKey, out bool raceFromWorld);

            RaceProfile xenoProfile = null;
            bool xenoFromWorld = false;
            string xenoDefName = string.Empty;
            if (TryGetXenotypeForPawn(pawn, out XenotypeDef xeno, out bool isForcedCustom))
            {
                if (settings.skipForcedCustomXenotypes && isForcedCustom)
                {
                    // Skip xenotype override for player-created unique xenotypes; keep race profile if any.
                    xenoProfile = null;
                }
                else if (xeno != null && !string.IsNullOrEmpty(xeno.defName))
                {
                    xenoDefName = xeno.defName;
                    xenoProfile = GetActiveProfile(RaceProfile.BuildXenotypeKey(xeno.defName), out xenoFromWorld);
                }
            }

            if (xenoProfile == null && raceProfile == null)
                return null;

            EffectiveModifiers result;
            switch (settings.stackMode)
            {
                case ProfileStackMode.RaceOverridesXenotype:
                    result = raceProfile != null
                        ? EffectiveModifiers.FromSingle(raceProfile, pawn.def.LabelCap.ToString(), xenoDefName)
                        : EffectiveModifiers.FromSingle(xenoProfile, xenoDefName, xenoDefName);
                    result.FromWorldRoll = raceProfile != null ? raceFromWorld : xenoFromWorld;
                    break;

                case ProfileStackMode.CombineMultiplicative:
                    if (xenoProfile != null && raceProfile != null)
                    {
                        result = EffectiveModifiers.Combine(
                            xenoProfile,
                            raceProfile,
                            $"{xenoDefName} + {pawn.def.LabelCap}",
                            xenoDefName);
                        result.FromWorldRoll = xenoFromWorld || raceFromWorld;
                    }
                    else
                    {
                        var single = xenoProfile ?? raceProfile;
                        result = EffectiveModifiers.FromSingle(single, xenoProfile != null ? xenoDefName : pawn.def.LabelCap.ToString(), xenoDefName);
                        result.FromWorldRoll = xenoProfile != null ? xenoFromWorld : raceFromWorld;
                    }
                    break;

                case ProfileStackMode.XenotypeOverridesRace:
                default:
                    result = xenoProfile != null
                        ? EffectiveModifiers.FromSingle(xenoProfile, xenoDefName, xenoDefName)
                        : EffectiveModifiers.FromSingle(raceProfile, pawn.def.LabelCap.ToString(), xenoDefName);
                    result.FromWorldRoll = xenoProfile != null ? xenoFromWorld : raceFromWorld;
                    break;
            }

            return result.Active ? result : null;
        }

        /// <summary>
        /// Pure, testable helper to blend a Race Support class weight with an existing Faction preset weight
        /// while respecting FantasyCE 5.6.7 affinity profiles and Faction bans.
        /// </summary>
        public static float ComputeBlendedClassWeight(
            float currentCandidateWeight,
            float raceWeightMult,
            bool isFactionCustomized,
            FactionCompatMode factionCompat,
            bool deferredToFantasyCe)
        {
            if (currentCandidateWeight <= 0f)
                return currentCandidateWeight; // Never revive a class banned at 0.0x by global/faction rules
            if (deferredToFantasyCe)
                return currentCandidateWeight;
            if (isFactionCustomized && factionCompat == FactionCompatMode.DeferCustomizedClasses)
                return currentCandidateWeight;
            if (RaceProfile.IsNeutral(raceWeightMult))
                return currentCandidateWeight;

            if (isFactionCustomized && factionCompat == FactionCompatMode.RaceSupportOverridesFaction)
                return Mathf.Clamp(raceWeightMult, RaceProfile.MinClassWeight, RaceProfile.MaxClassWeight);

            // Default: MultiplyRespectBans
            return Mathf.Clamp(currentCandidateWeight * raceWeightMult, 0f, 25f);
        }

        public static void ApplyClassWeightList(Pawn pawn, string factionDefName, List<(FactionClassEntry Entry, float Weight)> candidates)
        {
            if (pawn == null || candidates == null || candidates.Count == 0) return;
            var settings = RaceSupportSettings.Instance;
            if (settings == null || !settings.enabled) return;

            var mods = ResolveForPawn(pawn, forGeneration: true);
            if (mods == null) return;

            // Respect FantasyCE FullDefer mode right away
            if (FantasyCeBridge.ShouldDeferClassSpawnMultipliers(mods.ActiveXenotypeDefName, settings.fantasyCeCompatMode))
                return;

            var fWeights = Settings.Instance?.FactionClassWeights;
            bool hasFaction = !string.IsNullOrEmpty(factionDefName) && fWeights != null;

            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                var pair = candidates[i];
                string classKey = pair.Entry?.Key;
                if (string.IsNullOrEmpty(classKey)) continue;

                float raceMult = mods.GetClassWeightMult(classKey);
                if (RaceProfile.IsNeutral(raceMult)) continue;

                bool deferredFce = FantasyCeBridge.ShouldDeferClassWeight(mods.ActiveXenotypeDefName, classKey, settings.fantasyCeCompatMode);
                bool factionCustomized = hasFaction && fWeights.TryGetValue(FactionClassWeightSettings.BuildKey(factionDefName, classKey), out float fw) && Mathf.Abs(fw - FactionClassWeightSettings.DefaultWeight) >= 0.001f;

                float next = ComputeBlendedClassWeight(pair.Weight, raceMult, factionCustomized, settings.factionCompatMode, deferredFce);
                if (next <= 0f)
                {
                    candidates.RemoveAt(i);
                }
                else if (Mathf.Abs(next - pair.Weight) > 0.0001f)
                {
                    candidates[i] = (pair.Entry, next);
                }
            }
        }

        /// <summary>
        /// Pure idempotent scaling helper: swaps oldFactor -> newFactor without compounding drift.
        /// </summary>
        public static float RescaleIdempotent(float currentValue, float oldFactor, float newFactor, float minVal, float maxVal)
        {
            if (oldFactor <= 0.0001f) oldFactor = 1f;
            float baseVal = currentValue / oldFactor;
            return Mathf.Clamp(baseVal * newFactor, minVal, maxVal);
        }

        public static void UndoMagicState(CompAbilityUserMagic comp)
        {
            if (comp == null || !appliedMagic.TryGetValue(comp, out var st)) return;
            if (!RaceProfile.IsNeutral(st.MaxMP) && st.MaxMP > 0.0001f)
            {
                comp.maxMP /= st.MaxMP;
                if (LastBaseMaxMPField?.GetValue(comp) is float lb && lb >= 0f)
                    LastBaseMaxMPField.SetValue(comp, lb / st.MaxMP);
            }
            if (!RaceProfile.IsNeutral(st.MpRegen) && st.MpRegen > 0.0001f)
            {
                comp.mpRegenRate /= st.MpRegen;
                if (LastBaseMpRegenField?.GetValue(comp) is float lr && lr >= 0f)
                    LastBaseMpRegenField.SetValue(comp, lr / st.MpRegen);
            }
            st.MaxMP = 1f;
            st.MpRegen = 1f;
        }

        public static void ApplyMagicState(CompAbilityUserMagic comp)
        {
            if (comp?.Pawn == null) return;
            var mods = ResolveForPawn(comp.Pawn);
            if (mods == null || !mods.HasAnyMagicChange)
            {
                appliedMagic.Remove(comp);
                return;
            }

            var st = appliedMagic.GetOrCreateValue(comp);
            if (!RaceProfile.IsNeutral(mods.maxMP))
            {
                comp.maxMP = Mathf.Clamp(comp.maxMP * mods.maxMP, 0.1f, 15f);
                if (LastBaseMaxMPField?.GetValue(comp) is float lb && lb >= 0f)
                    LastBaseMaxMPField.SetValue(comp, Mathf.Clamp(lb * mods.maxMP, 0.1f, 15f));
                st.MaxMP = mods.maxMP;
            }
            else st.MaxMP = 1f;

            if (!RaceProfile.IsNeutral(mods.mpRegenRate))
            {
                comp.mpRegenRate = Mathf.Max(0f, comp.mpRegenRate * mods.mpRegenRate);
                if (LastBaseMpRegenField?.GetValue(comp) is float lr && lr >= 0f)
                    LastBaseMpRegenField.SetValue(comp, Mathf.Max(0f, lr * mods.mpRegenRate));
                st.MpRegen = mods.mpRegenRate;
            }
            else st.MpRegen = 1f;

            if (!RaceProfile.IsNeutral(mods.magicCooldown))
                comp.coolDown = Mathf.Clamp(comp.coolDown * mods.magicCooldown, 0.25f, 10f);
            if (!RaceProfile.IsNeutral(mods.magicXpGain))
                comp.xpGain = Mathf.Clamp(comp.xpGain * mods.magicXpGain, 0.01f, 5f);
            if (!RaceProfile.IsNeutral(mods.mpCost))
                comp.mpCost = Mathf.Clamp(comp.mpCost * mods.mpCost, 0.1f, 5f);
            if (!RaceProfile.IsNeutral(mods.arcaneRes))
                comp.arcaneRes = DefenseResolution.ClampArcaneResMultiplier(comp.arcaneRes * mods.arcaneRes);
            if (!RaceProfile.IsNeutral(mods.arcaneDmg))
                comp.arcaneDmg = Mathf.Clamp(comp.arcaneDmg * mods.arcaneDmg, 0.1f, 10f);
        }

        public static void UndoMightState(CompAbilityUserMight comp) => UndoMightState(comp, out _);

        public static void UndoMightState(CompAbilityUserMight comp, out float removedMaxSP)
        {
            removedMaxSP = 1f;
            if (comp == null || !appliedMight.TryGetValue(comp, out var st)) return;
            if (!RaceProfile.IsNeutral(st.MaxSP) && st.MaxSP > 0.0001f)
            {
                removedMaxSP = st.MaxSP;
                comp.maxSP /= st.MaxSP;
                if (LastBaseMaxSPField?.GetValue(comp) is float lb && lb >= 0f)
                    LastBaseMaxSPField.SetValue(comp, lb / st.MaxSP);
            }
            if (!RaceProfile.IsNeutral(st.SpRegen) && st.SpRegen > 0.0001f)
            {
                comp.spRegenRate /= st.SpRegen;
                if (LastBaseSpRegenField?.GetValue(comp) is float lr && lr >= 0f)
                    LastBaseSpRegenField.SetValue(comp, lr / st.SpRegen);
            }
            st.MaxSP = 1f;
            st.SpRegen = 1f;
        }

        public static void ApplyMightState(CompAbilityUserMight comp)
        {
            if (comp?.Pawn == null) return;
            var mods = ResolveForPawn(comp.Pawn);
            if (mods == null || !mods.HasAnyMightChange)
            {
                appliedMight.Remove(comp);
                return;
            }

            var st = appliedMight.GetOrCreateValue(comp);
            if (!RaceProfile.IsNeutral(mods.maxSP))
            {
                comp.maxSP = Mathf.Clamp(comp.maxSP * mods.maxSP, 0.1f, 15f);
                if (LastBaseMaxSPField?.GetValue(comp) is float lb && lb >= 0f)
                    LastBaseMaxSPField.SetValue(comp, Mathf.Clamp(lb * mods.maxSP, 0.1f, 15f));
                st.MaxSP = mods.maxSP;
            }
            else st.MaxSP = 1f;

            if (!RaceProfile.IsNeutral(mods.spRegenRate))
            {
                comp.spRegenRate = Mathf.Max(0f, comp.spRegenRate * mods.spRegenRate);
                if (LastBaseSpRegenField?.GetValue(comp) is float lr && lr >= 0f)
                    LastBaseSpRegenField.SetValue(comp, Mathf.Max(0f, lr * mods.spRegenRate));
                st.SpRegen = mods.spRegenRate;
            }
            else st.SpRegen = 1f;

            if (!RaceProfile.IsNeutral(mods.mightCooldown))
                comp.coolDown = Mathf.Clamp(comp.coolDown * mods.mightCooldown, 0.25f, 10f);
            if (!RaceProfile.IsNeutral(mods.mightXpGain))
                comp.xpGain = Mathf.Clamp(comp.xpGain * mods.mightXpGain, 0.01f, 5f);
            if (!RaceProfile.IsNeutral(mods.spCost))
                comp.spCost = Mathf.Clamp(comp.spCost * mods.spCost, 0.1f, 5f);
            if (!RaceProfile.IsNeutral(mods.arcaneRes))
                comp.arcaneRes = DefenseResolution.ClampArcaneResMultiplier(comp.arcaneRes * mods.arcaneRes);
            if (!RaceProfile.IsNeutral(mods.mightPwr))
                comp.mightPwr = Mathf.Clamp(comp.mightPwr * mods.mightPwr, 0.1f, 10f);
        }

        public static void ForceRefreshActivePawns()
        {
            InvalidateCache();
            if (Current.ProgramState != ProgramState.Playing || Find.Maps == null) return;
            try
            {
                for (int m = 0; m < Find.Maps.Count; m++)
                {
                    var pawns = Find.Maps[m]?.mapPawns?.AllPawnsSpawned;
                    if (pawns == null) continue;
                    for (int i = 0; i < pawns.Count; i++)
                    {
                        var p = pawns[i];
                        if (p?.RaceProps?.Humanlike != true) continue;
                        RaceSupportHediffUtility.SyncPawn(p);
                        var mag = p.TryGetComp<CompAbilityUserMagic>();
                        if (mag != null && MagicDataField?.GetValue(mag) != null && ResolveMagicMethod != null)
                            ResolveMagicMethod.Invoke(mag, new object[] { true });
                        var mig = p.TryGetComp<CompAbilityUserMight>();
                        if (mig != null && MightDataField?.GetValue(mig) != null && ResolveMightMethod != null)
                            ResolveMightMethod.Invoke(mig, new object[] { true });
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RWoM: Race Support] ForceRefreshActivePawns error: " + ex.Message);
            }
        }
    }
}
