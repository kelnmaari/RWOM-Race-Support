using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Visible informational hediff displaying the pawn's active RWoM racial/xenotype bonuses and penalties.
    /// Does NOT apply static stat modifiers itself (all math lives in RaceSupportEngine to avoid double-application).
    /// </summary>
    public sealed class Hediff_RacialBonus : HediffWithComps
    {
        public override bool ShouldRemove
        {
            get
            {
                var s = RaceSupportSettings.Instance;
                if (s == null || !s.enabled || !s.showRacialHediff) return true;
                var mods = RaceSupportEngine.ResolveForPawn(pawn);
                return mods == null || !mods.Active;
            }
        }

        public override bool Visible
        {
            get
            {
                var s = RaceSupportSettings.Instance;
                return s != null && s.enabled && s.showRacialHediff;
            }
        }

        public override string LabelInBrackets
        {
            get
            {
                var mods = RaceSupportEngine.ResolveForPawn(pawn);
                if (mods == null || string.IsNullOrEmpty(mods.SourceSummary))
                    return base.LabelInBrackets;
                return mods.SourceSummary;
            }
        }

        public override string TipStringExtra
        {
            get
            {
                var mods = RaceSupportEngine.ResolveForPawn(pawn);
                if (mods == null || !mods.Active) return string.Empty;
                return BuildTooltip(mods);
            }
        }

        public static string BuildTooltip(EffectiveModifiers mods)
        {
            if (mods == null || !mods.Active) return string.Empty;
            var sb = new StringBuilder();

            var wc = WorldComponent_RaceSupport.Current;
            if (wc != null && wc.initializedForWorld && wc.worldSeed > 0 && mods.FromWorldRoll)
            {
                sb.AppendLine($"<color=#99CCFF>{"TM_RS_HediffWorldSeed".Translate(wc.worldSeed)}</color>");
            }
            if (mods.Primary != null && !string.IsNullOrEmpty(mods.Primary.appliedPreset))
            {
                sb.AppendLine($"<color=#D8D888>{"TM_RS_CurrentPreset".Translate(mods.Primary.appliedPreset)}</color>");
            }

            // Spawn affinity section
            var spawnLines = new List<string>();
            AddLine(spawnLines, "TM_RS_MageChance".Translate(), mods.mageChanceMult, false);
            AddLine(spawnLines, "TM_RS_FighterChance".Translate(), mods.fighterChanceMult, false);
            AddLine(spawnLines, "TM_RS_SupportChance".Translate(), mods.supportTraitChanceMult, false);
            AppendSection(sb, "TM_RS_HediffSecSpawn".Translate(), spawnLines);

            // Magic section
            var magicLines = new List<string>();
            AddLine(magicLines, "TM_RS_MaxMP".Translate(), mods.maxMP, false);
            AddLine(magicLines, "TM_RS_MpRegen".Translate(), mods.mpRegenRate, false);
            AddLine(magicLines, "TM_RS_MpCost".Translate(), mods.mpCost, true);
            AddLine(magicLines, "TM_RS_ArcaneDmg".Translate(), mods.arcaneDmg, false);
            AddLine(magicLines, "TM_RS_MagicCD".Translate(), mods.magicCooldown, true);
            AddLine(magicLines, "TM_RS_MagicXP".Translate(), mods.magicXpGain, false);
            AddLine(magicLines, "TM_RS_ArcaneRes".Translate(), mods.arcaneRes, false);
            AppendSection(sb, "TM_RS_MagicHeader".Translate(), magicLines);

            // Might section
            var mightLines = new List<string>();
            AddLine(mightLines, "TM_RS_MaxSP".Translate(), mods.maxSP, false);
            AddLine(mightLines, "TM_RS_SpRegen".Translate(), mods.spRegenRate, false);
            AddLine(mightLines, "TM_RS_SpCost".Translate(), mods.spCost, true);
            AddLine(mightLines, "TM_RS_MightPwr".Translate(), mods.mightPwr, false);
            AddLine(mightLines, "TM_RS_MightCD".Translate(), mods.mightCooldown, true);
            AddLine(mightLines, "TM_RS_MightXP".Translate(), mods.mightXpGain, false);
            AppendSection(sb, "TM_RS_MightHeader".Translate(), mightLines);

            // General Pawn Stats section
            var statLines = new List<string>();
            AddLine(statLines, "TM_RS_PsychicSens".Translate(), mods.psychicSensitivity, false);
            AddLine(statLines, "TM_RS_MoveSpeed".Translate(), mods.moveSpeed, false);
            AddLine(statLines, "TM_RS_MeleeDmg".Translate(), mods.meleeDamageFactor, false);
            AddLine(statLines, "TM_RS_RangedCD".Translate(), mods.rangedCooldown, true);
            AddLine(statLines, "TM_RS_IncomingDmg".Translate(), mods.incomingDamageFactor, true);
            AddLine(statLines, "TM_RS_Learning".Translate(), mods.globalLearningFactor, false);
            AddLine(statLines, "TM_RS_MentalBreak".Translate(), mods.mentalBreakThreshold, true);
            AddLine(statLines, "TM_RS_WorkSpeed".Translate(), mods.workSpeedGlobal, false);
            AppendSection(sb, "TM_RS_TabPawn".Translate(), statLines);

            // Favored / banned class weights (top summary)
            var weights = mods.Primary?.classWeights;
            if (weights != null && weights.Count > 0)
            {
                var favored = weights.Where(kv => kv.Value > 1.05f).OrderByDescending(kv => kv.Value).Take(5).Select(kv => $"{kv.Key} x{kv.Value:0.0}").ToList();
                var penalized = weights.Where(kv => kv.Value < 0.95f).OrderBy(kv => kv.Value).Take(4).Select(kv => kv.Value <= 0f ? $"{kv.Key} OFF" : $"{kv.Key} x{kv.Value:0.0}").ToList();
                if (favored.Count > 0)
                    sb.AppendLine($"<color=#88FF88>{"TM_RS_HediffFavored".Translate(string.Join(", ", favored))}</color>");
                if (penalized.Count > 0)
                    sb.AppendLine($"<color=#FF8888>{"TM_RS_HediffPenalized".Translate(string.Join(", ", penalized))}</color>");
            }

            // FantasyCE active profile notice
            if (!string.IsNullOrEmpty(mods.ActiveXenotypeDefName))
            {
                var snap = FantasyCeBridge.GetSnapshot(mods.ActiveXenotypeDefName);
                if (snap.ProfileActive)
                {
                    sb.AppendLine($"<color=#7CE0A0>{"TM_RS_HediffFceNote".Translate(snap.ModeLabel, snap.ActiveAffinityClassKeys.Count)}</color>");
                }
            }

            return sb.ToString().TrimEnd();
        }

        private static void AppendSection(StringBuilder sb, string header, List<string> lines)
        {
            if (lines.Count == 0) return;
            if (sb.Length > 0) sb.AppendLine();
            sb.AppendLine($"<b>{header}</b>");
            for (int i = 0; i < lines.Count; i++)
                sb.AppendLine(lines[i]);
        }

        private static void AddLine(List<string> lines, string label, float mult, bool lowerIsBetter)
        {
            if (RaceProfile.IsNeutral(mult)) return;
            int pct = Mathf.RoundToInt((mult - 1f) * 100f);
            bool good = lowerIsBetter ? mult < 0.995f : mult > 1.005f;
            string hex = good ? "#88FF88" : "#FF8888";
            string sign = pct >= 0 ? "+" : "";
            lines.Add($"  • {label}: <color={hex}>{sign}{pct}% (x{mult:0.00})</color>");
        }
    }

    public static class RaceSupportHediffUtility
    {
        public const string HediffDefName = "TM_RS_RacialBonus";
        private static HediffDef cachedDef;

        public static HediffDef BonusHediffDef
            => cachedDef ??= DefDatabase<HediffDef>.GetNamedSilentFail(HediffDefName);

        public static void SyncPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.health?.hediffSet == null) return;
            if (Scribe.mode != LoadSaveMode.Inactive) return;
            if (pawn.RaceProps?.Humanlike != true) return;
            if (pawn.IsShambler) return;

            var def = BonusHediffDef;
            if (def == null) return;

            var s = RaceSupportSettings.Instance;
            bool shouldHave = s != null && s.enabled && s.showRacialHediff;
            if (shouldHave)
            {
                var mods = RaceSupportEngine.ResolveForPawn(pawn);
                shouldHave = mods != null && mods.Active;
            }

            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (shouldHave && existing == null)
            {
                var hd = HediffMaker.MakeHediff(def, pawn);
                pawn.health.AddHediff(hd);
            }
            else if (!shouldHave && existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
        }
    }
}
