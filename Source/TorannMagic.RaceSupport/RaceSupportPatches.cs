using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using TorannMagic.ModOptions;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    public static class RaceSupportPatches
    {
        private struct SavedSpawnChances
        {
            public bool Applied;
            public float BaseMage;
            public float BaseFighter;
            public float AdvMage;
            public float AdvFighter;
            public float Support;
        }

        public static void Install(Harmony harmony)
        {
            // 1. Track real XenotypeDef + ForcedCustomXenotype during pawn generation (same insight as FantasyCE)
            try
            {
                var bioMethod = AccessTools.DeclaredMethod(typeof(PawnBioAndNameGenerator), "GiveAppropriateBioAndNameTo");
                if (bioMethod != null)
                {
                    harmony.Patch(bioMethod, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(CaptureBioXenotype_Postfix)));
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Bio xenotype hook skipped: " + ex.Message); }

            // 2. Wrap RWoM's PawnGenerator_Patch.Postfix to scale base/adv/support class spawn chances per race/xenotype
            try
            {
                var rwomPatch = AccessTools.TypeByName("TorannMagic.TorannMagicMod+PawnGenerator_Patch");
                var rwomPostfix = rwomPatch != null ? AccessTools.DeclaredMethod(rwomPatch, "Postfix") : null;
                if (rwomPostfix != null)
                {
                    harmony.Patch(
                        rwomPostfix,
                        prefix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(RWoMGenerateTraits_Prefix)) { priority = Priority.Normal },
                        postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(RWoMGenerateTraits_Postfix)) { priority = Priority.Normal },
                        finalizer: new HarmonyMethod(typeof(RaceSupportPatches), nameof(RWoMGenerateTraits_Finalizer)));
                }
                else
                {
                    Log.Warning("[RWoM: Race Support] TorannMagicMod+PawnGenerator_Patch.Postfix not found; spawn chance multipliers disabled.");
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Spawn chance hook skipped: " + ex.Message); }

            // 3. Apply per-class weight multipliers BEFORE FantasyCE's Priority.Last postfix
            try
            {
                var candMethod = AccessTools.DeclaredMethod(typeof(FactionClassWeightSettings), "GetEligibleWeightedCandidates");
                if (candMethod != null)
                {
                    harmony.Patch(
                        candMethod,
                        postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(WeightedCandidates_Postfix)) { priority = Priority.Normal });
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Class weight hook skipped: " + ex.Message); }

            // 4. Clean up generation context after TryGenerateNewPawnInternal finishes
            try
            {
                var genDone = AccessTools.DeclaredMethod(typeof(PawnGenerator), "TryGenerateNewPawnInternal");
                if (genDone != null)
                {
                    harmony.Patch(genDone, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ClearGenContext_Postfix)) { priority = Priority.VeryLow });
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Gen cleanup hook skipped: " + ex.Message); }

            // 5. Idempotent Magic stat bonuses & penalties
            try
            {
                var resolveMagic = AccessTools.DeclaredMethod(typeof(CompAbilityUserMagic), "ResolveEnchantments", new[] { typeof(bool) });
                if (resolveMagic != null)
                {
                    harmony.Patch(
                        resolveMagic,
                        prefix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ResolveMagic_Prefix)),
                        postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ResolveMagic_Postfix)));
                }
                else
                {
                    Log.Warning("[RWoM: Race Support] CompAbilityUserMagic.ResolveEnchantments(bool) not found.");
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Magic stat hook skipped: " + ex.Message); }

            // 6. Idempotent Might stat bonuses & penalties
            try
            {
                var resolveMight = AccessTools.DeclaredMethod(typeof(CompAbilityUserMight), "ResolveSustainedSkills", new[] { typeof(bool) });
                if (resolveMight != null)
                {
                    harmony.Patch(
                        resolveMight,
                        prefix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ResolveMight_Prefix)),
                        postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ResolveMight_Postfix)),
                        finalizer: new HarmonyMethod(typeof(RaceSupportPatches), nameof(ResolveMight_Finalizer)));
                }
                else
                {
                    Log.Warning("[RWoM: Race Support] CompAbilityUserMight.ResolveSustainedSkills(bool) not found.");
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Might stat hook skipped: " + ex.Message); }

            // 7. Zero-save-bloat vanilla pawn stat modifiers & live inspect tooltip
            try
            {
                var getVal = AccessTools.DeclaredMethod(typeof(StatWorker), "GetValueUnfinalized", new[] { typeof(StatRequest), typeof(bool) });
                if (getVal != null)
                {
                    harmony.Patch(getVal, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(StatValue_Postfix)));
                }
                var getExp = AccessTools.DeclaredMethod(typeof(StatWorker), "GetExplanationUnfinalized", new[] { typeof(StatRequest), typeof(ToStringNumberSense) });
                if (getExp != null)
                {
                    harmony.Patch(getExp, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(StatExplanation_Postfix)));
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Pawn stat hook skipped: " + ex.Message); }

            // 8. Per-save / per-colony randomization strictly on NEW GAME (never on save/load!)
            try
            {
                var initNewGame = AccessTools.DeclaredMethod(typeof(Game), "InitNewGame");
                if (initNewGame != null)
                {
                    harmony.Patch(initNewGame, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(InitNewGame_Postfix)));
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] InitNewGame hook skipped: " + ex.Message); }

            // 9. Attach visible racial bonus Hediff when humanlike pawns spawn
            try
            {
                var spawnSetup = AccessTools.DeclaredMethod(typeof(Pawn), "SpawnSetup", new[] { typeof(Map), typeof(bool) });
                if (spawnSetup != null)
                {
                    harmony.Patch(spawnSetup, postfix: new HarmonyMethod(typeof(RaceSupportPatches), nameof(PawnSpawnSetup_Postfix)));
                }
            }
            catch (Exception ex) { Log.Warning("[RWoM: Race Support] Pawn.SpawnSetup hook skipped: " + ex.Message); }
        }

        private static void InitNewGame_Postfix()
        {
            WorldComponent_RaceSupport.Current?.InitializeForNewGame();
        }

        private static void PawnSpawnSetup_Postfix(Pawn __instance)
        {
            RaceSupportHediffUtility.SyncPawn(__instance);
        }

        private static void CaptureBioXenotype_Postfix(Pawn __0, PawnGenerationRequest __2, XenotypeDef __3)
        {
            if (__0 == null) return;
            RaceSupportEngine.RecordGenerationContext(__0, __3, __2.ForcedCustomXenotype != null);
        }

        private static void ClearGenContext_Postfix(Pawn __result)
        {
            if (__result != null)
            {
                RaceSupportEngine.ClearGenerationContext(__result);
            }
        }

        private static void RWoMGenerateTraits_Prefix(Pawn pawn, out SavedSpawnChances __state)
        {
            __state = default;
            var rs = RaceSupportSettings.Instance;
            var tm = Settings.Instance;
            if (rs == null || !rs.enabled || tm == null || pawn == null) return;

            var mods = RaceSupportEngine.ResolveForPawn(pawn, forGeneration: true);
            if (mods == null) return;

            if (FantasyCeBridge.ShouldDeferClassSpawnMultipliers(mods.ActiveXenotypeDefName, rs.fantasyCeCompatMode))
            {
                if (rs.debugLog)
                    Log.Message($"[RWoM: Race Support] Deferred spawn multipliers for {pawn.LabelShortCap} ({mods.ActiveXenotypeDefName}) to FantasyCE.");
                return;
            }

            if (RaceProfile.IsNeutral(mods.mageChanceMult) && RaceProfile.IsNeutral(mods.fighterChanceMult) && RaceProfile.IsNeutral(mods.supportTraitChanceMult))
                return;

            __state = new SavedSpawnChances
            {
                Applied = true,
                BaseMage = tm.baseMageChance,
                BaseFighter = tm.baseFighterChance,
                AdvMage = tm.advMageChance,
                AdvFighter = tm.advFighterChance,
                Support = tm.supportTraitChance
            };

            tm.baseMageChance = Math.Max(0f, tm.baseMageChance * mods.mageChanceMult);
            tm.advMageChance = Math.Max(0f, tm.advMageChance * mods.mageChanceMult);
            tm.baseFighterChance = Math.Max(0f, tm.baseFighterChance * mods.fighterChanceMult);
            tm.advFighterChance = Math.Max(0f, tm.advFighterChance * mods.fighterChanceMult);
            tm.supportTraitChance = Math.Max(0f, Math.Min(1f, tm.supportTraitChance * mods.supportTraitChanceMult));

            if (rs.debugLog)
            {
                Log.Message($"[RWoM: Race Support] Scaled class spawn chances for {pawn.LabelShortCap} ({mods.SourceSummary}): mage={mods.mageChanceMult:0.00}x, fighter={mods.fighterChanceMult:0.00}x, support={mods.supportTraitChanceMult:0.00}x");
            }
        }

        private static void RWoMGenerateTraits_Postfix(SavedSpawnChances __state) => RestoreSpawnChances(__state);

        private static Exception RWoMGenerateTraits_Finalizer(Exception __exception, SavedSpawnChances __state)
        {
            RestoreSpawnChances(__state);
            return __exception;
        }

        private static void RestoreSpawnChances(SavedSpawnChances state)
        {
            if (!state.Applied || Settings.Instance == null) return;
            var tm = Settings.Instance;
            tm.baseMageChance = state.BaseMage;
            tm.baseFighterChance = state.BaseFighter;
            tm.advMageChance = state.AdvMage;
            tm.advFighterChance = state.AdvFighter;
            tm.supportTraitChance = state.Support;
        }

        private static void WeightedCandidates_Postfix(Pawn pawn, string factionDefName, bool isMage, List<(FactionClassEntry Entry, float Weight)> __result)
        {
            RaceSupportEngine.ApplyClassWeightList(pawn, factionDefName, __result);
        }

        private static void ResolveMagic_Prefix(CompAbilityUserMagic __instance)
        {
            RaceSupportEngine.UndoMagicState(__instance);
        }

        private static void ResolveMagic_Postfix(CompAbilityUserMagic __instance)
        {
            RaceSupportEngine.ApplyMagicState(__instance);
        }

        private struct SavedMightStaminaState
        {
            public bool Active;
            public float SavedCurLevel;
        }

        private static void ResolveMight_Prefix(CompAbilityUserMight __instance, bool __0, out SavedMightStaminaState __state)
        {
            __state = default;
            RaceSupportEngine.UndoMightState(__instance, out float removedMaxSP);
            // CompAbilityUserMight.ResolveSustainedSkills clamps Stamina.CurLevel to the temporarily
            // un-boosted maxSP when physicalBody is true. Preserve CurLevel across Undo/Apply so
            // positive racial Max Stamina modifiers don't bounce stamina back down every refresh.
            if (__0 && removedMaxSP > 1.0001f && __instance?.Stamina != null)
            {
                __state = new SavedMightStaminaState
                {
                    Active = true,
                    SavedCurLevel = __instance.Stamina.CurLevel
                };
            }
        }

        private static void ResolveMight_Postfix(CompAbilityUserMight __instance, SavedMightStaminaState __state)
        {
            RestoreMightAfterResolve(__instance, __state);
        }

        private static Exception ResolveMight_Finalizer(Exception __exception, CompAbilityUserMight __instance, SavedMightStaminaState __state)
        {
            if (__exception != null)
                RestoreMightAfterResolve(__instance, __state);
            return __exception;
        }

        private static void RestoreMightAfterResolve(CompAbilityUserMight comp, SavedMightStaminaState state)
        {
            RaceSupportEngine.ApplyMightState(comp);
            if (state.Active && comp?.Stamina != null)
            {
                float ceiling = Mathf.Max(0f, comp.Stamina.MaxLevel);
                float target = Mathf.Clamp(state.SavedCurLevel, 0f, ceiling);
                if (!Mathf.Approximately(comp.Stamina.CurLevel, target))
                    comp.Stamina.CurLevel = target;
            }
        }

        private static void StatValue_Postfix(StatDef ___stat, StatRequest req, ref float __result)
        {
            var rs = RaceSupportSettings.Instance;
            if (rs == null || !rs.enabled || !rs.enablePawnStatModifiers || ___stat == null) return;
            if (!(req.Thing is Pawn pawn) || pawn.RaceProps?.Humanlike != true) return;

            var mods = RaceSupportEngine.ResolveForPawn(pawn);
            if (mods == null) return;

            float factor = mods.GetPawnStatFactor(___stat);
            if (!RaceProfile.IsNeutral(factor))
            {
                __result *= factor;
            }
        }

        private static void StatExplanation_Postfix(StatDef ___stat, StatRequest req, ref string __result)
        {
            var rs = RaceSupportSettings.Instance;
            if (rs == null || !rs.enabled || !rs.enablePawnStatModifiers || !rs.enableStatTooltips || ___stat == null) return;
            if (!(req.Thing is Pawn pawn) || pawn.RaceProps?.Humanlike != true) return;

            var mods = RaceSupportEngine.ResolveForPawn(pawn);
            if (mods == null) return;

            float factor = mods.GetPawnStatFactor(___stat);
            if (!RaceProfile.IsNeutral(factor))
            {
                string line = $"\nRWoM Race Support ({mods.SourceSummary}): x{factor:0.00}";
                __result = string.IsNullOrEmpty(__result) ? line.TrimStart() : (__result + line);
            }
        }
    }
}
