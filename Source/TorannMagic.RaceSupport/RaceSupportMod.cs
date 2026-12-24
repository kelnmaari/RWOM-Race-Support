using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using TorannMagic.ModOptions;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    public sealed class RaceSupportMod : Mod
    {
        private enum ListFilter
        {
            All = 0,
            Xenotypes = 1,
            Races = 2,
            Modified = 3,
            FantasyCe = 4
        }

        private enum EditorTab
        {
            Overview = 0,
            Classes = 1,
            MagicMight = 2,
            PawnStats = 3,
            Global = 4
        }

        private ListFilter listFilter = ListFilter.All;
        private EditorTab editorTab = EditorTab.Overview;
        private string listSearch = string.Empty;
        private string classSearch = string.Empty;
        private string selectedKey = string.Empty;
        private Vector2 listScroll = Vector2.zero;
        private Vector2 editorScroll = Vector2.zero;
        private RaceProfile clipboard;
        private string clipboardLabel = string.Empty;

        public RaceSupportMod(ModContentPack content) : base(content)
        {
            RaceSupportSettings.Instance = GetSettings<RaceSupportSettings>();
        }

        public override string SettingsCategory() => "RWoM: Race Support";

        public override void WriteSettings()
        {
            base.WriteSettings();
            RaceSupportEngine.ForceRefreshActivePawns();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var s = RaceSupportSettings.Instance;
            if (s == null) return;

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;
            try
            {
                var entries = RaceDetector.AllEntries;
                if (string.IsNullOrEmpty(selectedKey) && entries.Count > 0)
                    selectedKey = entries[0].ProfileKey;

                float curY = inRect.y;

                // Top Grimoire/SettingsHub Status Banner Card
                Rect banner = new Rect(inRect.x, curY, inRect.width, 38f);
                RaceSupportTheme.DrawCardFrame(banner, RaceSupportTheme.GoldAccent);

                Widgets.CheckboxLabeled(new Rect(banner.x + 12f, banner.y + 7f, 240f, 24f), "TM_RS_MasterEnable".Translate(), ref s.enabled);

                var wc = WorldComponent_RaceSupport.Current;
                int activeCount = wc != null && wc.initializedForWorld ? wc.CountEnabledWorldProfiles() : s.CountEnabledProfiles();

                // Right-aligned status pills
                float px = banner.xMax - 10f;
                if (wc != null && wc.initializedForWorld && wc.worldSeed > 0)
                {
                    px -= 118f;
                    RaceSupportTheme.DrawPillBadge(new Rect(px, banner.y + 9f, 118f, 20f), $"Seed #{wc.worldSeed}", RaceSupportTheme.GoldAccent);
                    px -= 6f;
                }

                string fceShort = FantasyCeBridge.IsDetected
                    ? (FantasyCeBridge.IsGlobalMagicEnabled ? "FCE: ON" : "FCE: OFF")
                    : "FCE: —";
                Color fceColor = FantasyCeBridge.IsDetected && FantasyCeBridge.IsGlobalMagicEnabled
                    ? RaceSupportTheme.EmeraldAccent
                    : RaceSupportTheme.MutedText;
                px -= 74f;
                RaceSupportTheme.DrawPillBadge(new Rect(px, banner.y + 9f, 74f, 20f), fceShort, fceColor);
                px -= 6f;

                px -= 86f;
                RaceSupportTheme.DrawPillBadge(new Rect(px, banner.y + 9f, 86f, 20f), $"{activeCount} active", RaceSupportTheme.EmeraldAccent);
                px -= 6f;

                px -= 82f;
                RaceSupportTheme.DrawPillBadge(new Rect(px, banner.y + 9f, 82f, 20f), $"{RaceDetector.RaceCount} races", RaceSupportTheme.CyanAccent);
                px -= 6f;

                px -= 84f;
                RaceSupportTheme.DrawPillBadge(new Rect(px, banner.y + 9f, 84f, 20f), $"{RaceDetector.XenotypeCount} xenos", RaceSupportTheme.ArcaneViolet);

                curY += 46f;

                // Split layout: Left Browser (30%) | Right Editor (70%)
                float gap = 10f;
                float leftW = Mathf.Clamp(inRect.width * 0.30f, 232f, 296f);
                Rect leftRect = new Rect(inRect.x, curY, leftW, inRect.yMax - curY);
                Rect rightRect = new Rect(leftRect.xMax + gap, curY, inRect.width - leftW - gap, inRect.yMax - curY);

                DrawLeftList(leftRect, s, entries);
                DrawRightEditor(rightRect, s, RaceDetector.GetByKey(selectedKey));
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawLeftList(Rect rect, RaceSupportSettings s, IReadOnlyList<RaceIdentityEntry> entries)
        {
            RaceSupportTheme.DrawViewportBox(rect);
            Rect inner = rect.ContractedBy(7f);
            float y = inner.y;

            listSearch = RaceSupportTheme.DrawSearchBox(new Rect(inner.x, y, inner.width, 25f), listSearch, () => listScroll = Vector2.zero);
            y += 29f;

            var filters = new[] { ListFilter.All, ListFilter.Xenotypes, ListFilter.Races, ListFilter.Modified, ListFilter.FantasyCe };
            float fw = inner.width / filters.Length;
            for (int i = 0; i < filters.Length; i++)
            {
                string lbl = filters[i] switch
                {
                    ListFilter.All => "TM_RS_FilterAll".Translate(),
                    ListFilter.Xenotypes => "TM_RS_FilterXeno".Translate(),
                    ListFilter.Races => "TM_RS_FilterRace".Translate(),
                    ListFilter.Modified => "TM_RS_FilterMod".Translate(),
                    _ => "FCE"
                };
                if (RaceSupportTheme.DrawTabPill(new Rect(inner.x + i * fw, y, fw - 2f, 24f), lbl, listFilter == filters[i]))
                {
                    listFilter = filters[i];
                    listScroll = Vector2.zero;
                }
            }
            y += 29f;

            var filtered = FilterEntries(entries, s);
            Rect listOuter = new Rect(inner.x, y, inner.width, Mathf.Max(80f, inner.yMax - y));
            float rowH = 42f;
            Rect view = new Rect(0f, 0f, listOuter.width - 16f, Mathf.Max(listOuter.height, filtered.Count * rowH));
            Widgets.BeginScrollView(listOuter, ref listScroll, view);
            for (int i = 0; i < filtered.Count; i++)
            {
                var e = filtered[i];
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 3f);
                bool isSel = e.ProfileKey == selectedKey;

                var prof = LookupEditableProfile(s, e.ProfileKey, out bool inWorld);
                bool active = prof != null && prof.enabled;
                bool fceOn = e.Kind == RaceEntryKind.Xenotype && FantasyCeBridge.IsDetected && FantasyCeBridge.GetSnapshot(e.DefName).ProfileActive;
                Color accent = active
                    ? (inWorld ? RaceSupportTheme.EmeraldAccent : RaceSupportTheme.GoldAccent)
                    : RaceSupportTheme.GetArchetypeAccent(e.DetectedArchetype);

                Widgets.DrawBoxSolid(row, isSel ? RaceSupportTheme.CardSelectedBg : (i % 2 == 1 ? new Color(0.11f, 0.13f, 0.17f, 0.72f) : new Color(0.09f, 0.11f, 0.14f, 0.60f)));
                GUI.color = isSel ? new Color(RaceSupportTheme.GoldAccent.r, RaceSupportTheme.GoldAccent.g, RaceSupportTheme.GoldAccent.b, 0.75f) : new Color(RaceSupportTheme.CardBorder.r, RaceSupportTheme.CardBorder.g, RaceSupportTheme.CardBorder.b, 0.35f);
                Widgets.DrawBox(row, 1);
                if (active || isSel)
                    Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3f, row.height), isSel ? RaceSupportTheme.GoldAccent : accent);
                GUI.color = Color.white;
                Widgets.DrawHighlightIfMouseover(row);

                if (Widgets.ButtonInvisible(row))
                {
                    selectedKey = e.ProfileKey;
                    editorScroll = Vector2.zero;
                }

                string dot = active ? (inWorld ? "◆ " : "● ") : "";
                string fceTag = fceOn ? " [FCE]" : "";
                Text.Font = GameFont.Small;
                GUI.color = isSel ? RaceSupportTheme.GoldAccent : (active ? new Color(0.72f, 0.96f, 0.78f) : RaceSupportTheme.BodyText);
                Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 14f, 19f), $"{dot}{e.Label}{fceTag}");

                Text.Font = GameFont.Tiny;
                GUI.color = RaceSupportTheme.MutedText;
                Widgets.Label(new Rect(row.x + 8f, row.y + 20f, row.width - 14f, 16f), $"[{e.Badge}] {e.SourceMod}");
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private List<RaceIdentityEntry> FilterEntries(IReadOnlyList<RaceIdentityEntry> entries, RaceSupportSettings s)
        {
            string needle = (listSearch ?? string.Empty).Trim();
            var list = new List<RaceIdentityEntry>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (listFilter == ListFilter.Xenotypes && e.Kind != RaceEntryKind.Xenotype) continue;
                if (listFilter == ListFilter.Races && e.Kind != RaceEntryKind.Race) continue;
                if (listFilter == ListFilter.Modified)
                {
                    var p = LookupEditableProfile(s, e.ProfileKey, out _);
                    if (p == null || !p.enabled) continue;
                }
                if (listFilter == ListFilter.FantasyCe)
                {
                    if (e.Kind != RaceEntryKind.Xenotype || !FantasyCeBridge.GetSnapshot(e.DefName).ProfileActive) continue;
                }
                if (!string.IsNullOrEmpty(needle))
                {
                    if (e.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                        e.DefName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                        e.SourceMod.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                }
                list.Add(e);
            }
            return list;
        }

        private void DrawRightEditor(Rect rect, RaceSupportSettings s, RaceIdentityEntry entry)
        {
            float y = rect.y;
            var tabs = new[]
            {
                (EditorTab.Overview, "TM_RS_TabOverview".Translate()),
                (EditorTab.Classes, "TM_RS_TabClasses".Translate()),
                (EditorTab.MagicMight, "TM_RS_TabStats".Translate()),
                (EditorTab.PawnStats, "TM_RS_TabPawn".Translate()),
                (EditorTab.Global, "TM_RS_TabGlobal".Translate()),
            };
            float tw = (rect.width + 4f) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                Rect tr = new Rect(rect.x + i * tw, y, tw - 4f, 30f);
                if (RaceSupportTheme.DrawTabPill(tr, tabs[i].Item2, editorTab == tabs[i].Item1))
                {
                    editorTab = tabs[i].Item1;
                    editorScroll = Vector2.zero;
                }
            }
            y += 35f;

            Rect viewport = new Rect(rect.x, y, rect.width, Mathf.Max(80f, rect.yMax - y));
            RaceSupportTheme.DrawViewportBox(viewport);
            Rect body = viewport.ContractedBy(8f);

            if (editorTab == EditorTab.Global)
            {
                DrawGlobalTab(body, s);
                return;
            }
            if (entry == null)
            {
                Widgets.Label(body, "TM_RS_NoSelection".Translate());
                return;
            }

            RaceProfile stored = LookupEditableProfile(s, entry.ProfileKey, out bool fromWorld);
            RaceProfile profile = stored ?? new RaceProfile { profileKey = entry.ProfileKey };

            switch (editorTab)
            {
                case EditorTab.Overview:
                    DrawOverviewTab(body, s, entry, profile, fromWorld);
                    break;
                case EditorTab.Classes:
                    DrawClassesTab(body, s, entry, profile);
                    break;
                case EditorTab.MagicMight:
                    DrawMagicMightTab(body, s, entry, profile);
                    break;
                case EditorTab.PawnStats:
                    DrawPawnStatsTab(body, s, entry, profile);
                    break;
            }
        }

        private static RaceProfile LookupEditableProfile(RaceSupportSettings s, string key, out bool fromWorld)
        {
            fromWorld = false;
            var wc = WorldComponent_RaceSupport.Current;
            if (wc != null && wc.initializedForWorld)
            {
                var wp = wc.GetProfile(key);
                if (wp != null)
                {
                    fromWorld = true;
                    return wp;
                }
            }
            return s.GetProfile(key);
        }

        private void EnsureStored(RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile)
        {
            var wc = WorldComponent_RaceSupport.Current;
            if (wc != null && wc.initializedForWorld)
                wc.SetProfile(entry.ProfileKey, profile);
            else if (s.GetProfile(entry.ProfileKey) == null)
                s.profiles[entry.ProfileKey] = profile;
        }

        private void RemoveEditableProfile(RaceSupportSettings s, string key)
        {
            var wc = WorldComponent_RaceSupport.Current;
            if (wc != null && wc.initializedForWorld)
                wc.SetProfile(key, null);
            else
                s.RemoveOrResetProfile(key);
        }

        private void DrawOverviewTab(Rect rect, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile, bool fromWorld)
        {
            float w = rect.width - 16f;
            int cols = 3;
            int rows = Mathf.CeilToInt(ArchetypePresets.SelectableArchetypes.Length / (float)cols);
            float presetCardH = 44f + rows * 38f + 10f;
            var customList = s.customPresets ?? new List<CustomRacePreset>();
            float customCardH = customList.Count == 0 ? 120f : (82f + customList.Count * 36f + 10f);
            float totalH = 138f + presetCardH + 10f + customCardH + 16f;
            var fceSnap = entry.Kind == RaceEntryKind.Xenotype ? FantasyCeBridge.GetSnapshot(entry.DefName) : null;
            if (fceSnap != null && fceSnap.ProfileActive) totalH += 58f;

            Widgets.BeginScrollView(rect, ref editorScroll, new Rect(0f, 0f, w, totalH));
            float y = 0f;
            Color archAccent = RaceSupportTheme.GetArchetypeAccent(entry.DetectedArchetype);

            // Card 1: Identity & Profile Controls
            float idH = 128f;
            Rect idCard = new Rect(0f, y, w, idH);
            RaceSupportTheme.DrawCardFrame(idCard, archAccent);
            string pillText = profile.enabled ? (fromWorld ? "ACTIVE (SAVE)" : "ACTIVE") : "DEFAULT";
            Color pillCol = profile.enabled ? RaceSupportTheme.EmeraldAccent : RaceSupportTheme.MutedText;
            RaceSupportTheme.DrawCardHeader(idCard, $"{entry.Label}  [{entry.Badge}]", $"defName: {entry.DefName}  •  Mod: {entry.SourceMod}  •  Archetype: {entry.DetectedArchetype}", archAccent, pillText, pillCol);

            bool en = profile.enabled;
            Widgets.CheckboxLabeled(new Rect(12f, y + 52f, w - 24f, 24f), "TM_RS_EnableProfile".Translate(), ref en);
            if (en != profile.enabled)
            {
                profile.enabled = en;
                EnsureStored(s, entry, profile);
            }

            if (profile.enabled)
            {
                var budget = ArchetypePresets.CalculateBudget(profile, includePawnStats: true);
                Color budgetCol = Mathf.Abs(budget.Net - s.randomTargetScore) <= s.randomBudgetTolerance
                    ? RaceSupportTheme.EmeraldAccent
                    : (budget.Net > s.randomTargetScore ? RaceSupportTheme.GoldAccent : RaceSupportTheme.CrimsonAccent);
                string netStr = (budget.Net >= 0f ? "+" : string.Empty) + budget.Net.ToString("0");
                Text.Font = GameFont.Tiny;
                if (!string.IsNullOrEmpty(profile.appliedPreset))
                {
                    GUI.color = RaceSupportTheme.GoldAccent;
                    Widgets.Label(new Rect(12f, y + 76f, (w - 24f) * 0.52f, 18f), "TM_RS_CurrentPreset".Translate(profile.appliedPreset));
                }
                GUI.color = budgetCol;
                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(new Rect(12f + (w - 24f) * 0.45f, y + 76f, (w - 24f) * 0.55f, 18f),
                    "TM_RS_BudgetSummary".Translate(netStr, budget.Positive.ToString("0"), budget.Negative.ToString("0")));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            else if (!string.IsNullOrEmpty(profile.appliedPreset))
            {
                Text.Font = GameFont.Tiny;
                GUI.color = RaceSupportTheme.GoldAccent;
                Widgets.Label(new Rect(12f, y + 76f, w - 24f, 18f), "TM_RS_CurrentPreset".Translate(profile.appliedPreset));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            float bw = (w - 24f - 20f) / 5f;
            float btnY = y + 96f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, btnY, bw, 24f), "TM_RS_AutoPreset".Translate(), RaceSupportTheme.GoldAccent, primary: true))
            {
                ArchetypePresets.ApplyPreset(profile, entry.DetectedArchetype);
                EnsureStored(s, entry, profile);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + (bw + 5f), btnY, bw, 24f), "TM_RS_RandomizeThis".Translate(), RaceSupportTheme.ArcaneViolet))
            {
                ArchetypePresets.RandomizeProfile(profile, entry, s.randomSeed, s.randomVariance, s.randomIncludeNegatives, s.randomIncludeClassWeights, s.randomIncludePawnStats, s.randomBiasByArchetype, AllClassKeys(), s.randomBalanceBudget, s.randomTargetScore, s.randomBudgetTolerance);
                EnsureStored(s, entry, profile);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + (bw + 5f) * 2f, btnY, bw, 24f), "TM_RS_Copy".Translate()))
            {
                clipboard = profile.Clone(string.Empty);
                clipboardLabel = entry.Label;
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + (bw + 5f) * 3f, btnY, bw, 24f), "TM_RS_Paste".Translate(), enabled: clipboard != null, tooltip: clipboardLabel))
            {
                var pasted = clipboard.Clone(entry.ProfileKey);
                pasted.enabled = true;
                EnsureStored(s, entry, pasted);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + (bw + 5f) * 4f, btnY, bw, 24f), "TM_RS_ResetProfile".Translate(), danger: true))
            {
                RemoveEditableProfile(s, entry.ProfileKey);
                profile.ResetToNeutral();
            }
            y += idH + 10f;

            // Optional Card: FantasyCE live bridge
            if (fceSnap != null && fceSnap.ProfileActive)
            {
                Rect fceCard = new Rect(0f, y, w, 48f);
                RaceSupportTheme.DrawCardFrame(fceCard, RaceSupportTheme.EmeraldAccent);
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.75f, 1f, 0.82f);
                Widgets.Label(new Rect(12f, y + 7f, w - 24f, 34f),
                    "TM_RS_FceProfileCard".Translate(fceSnap.ModeLabel, fceSnap.ActiveAffinityClassKeys.Count, fceSnap.LegendaryClassKeys.Count, s.fantasyCeCompatMode.ToString()));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                y += 58f;
            }

            // Card 2: Archetype Presets Grid (styled cards with colored left bars!)
            float cardH = presetCardH;
            Rect presetCard = new Rect(0f, y, w, cardH);
            RaceSupportTheme.DrawCardFrame(presetCard, RaceSupportTheme.GoldAccent);
            RaceSupportTheme.DrawCardHeader(presetCard, "TM_RS_PresetGridTitle".Translate(), null, RaceSupportTheme.GoldAccent);

            float pw = (w - 24f - (cols - 1) * 8f) / cols;
            for (int i = 0; i < ArchetypePresets.SelectableArchetypes.Length; i++)
            {
                var kind = ArchetypePresets.SelectableArchetypes[i];
                int r = i / cols;
                int c = i % cols;
                Color kc = RaceSupportTheme.GetArchetypeAccent(kind);
                bool isActive = string.Equals(profile.appliedPreset, kind.ToString(), StringComparison.Ordinal);

                Rect pr = new Rect(12f + c * (pw + 8f), y + 40f + r * 38f, pw, 32f);
                Widgets.DrawBoxSolid(pr, isActive ? new Color(kc.r * 0.24f, kc.g * 0.24f, kc.b * 0.24f, 0.95f) : RaceSupportTheme.ButtonBg);
                GUI.color = isActive ? kc : RaceSupportTheme.CardBorder;
                Widgets.DrawBox(pr, 1);
                Widgets.DrawBoxSolid(new Rect(pr.x, pr.y, 3f, pr.height), kc);
                Widgets.DrawHighlightIfMouseover(pr);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = isActive ? kc : RaceSupportTheme.BodyText;
                Widgets.Label(new Rect(pr.x + 5f, pr.y, pr.width - 8f, pr.height), ArchetypePresets.GetPresetLabelKey(kind).Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(pr))
                {
                    ArchetypePresets.ApplyPreset(profile, kind);
                    EnsureStored(s, entry, profile);
                }
            }
            y += cardH + 10f;

            // Card 3: Custom Presets (global ModSettings + Share code / XML export & import)
            DrawCustomPresetsCard(new Rect(0f, y, w, customCardH), s, entry, profile, customList);
            Widgets.EndScrollView();
        }

        private void DrawCustomPresetsCard(Rect card, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile, List<CustomRacePreset> customList)
        {
            RaceSupportTheme.DrawCardFrame(card, RaceSupportTheme.ArcaneViolet);
            RaceSupportTheme.DrawCardHeader(card, "TM_RS_CP_CardTitle".Translate(), null, RaceSupportTheme.ArcaneViolet,
                "TM_RS_CP_CountBadge".Translate(customList.Count), RaceSupportTheme.ArcaneViolet);

            float tbW = (card.width - 24f - 16f) / 3f;
            float tbY = card.y + 38f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(card.x + 12f, tbY, tbW, 24f), "TM_RS_CP_SaveCurrent".Translate(), RaceSupportTheme.GoldAccent, primary: true))
            {
                Find.WindowStack.Add(new Dialog_SaveCustomPreset(profile, entry.Label));
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(card.x + 12f + tbW + 8f, tbY, tbW, 24f), "TM_RS_CP_ImportShort".Translate(), RaceSupportTheme.EmeraldAccent))
            {
                Find.WindowStack.Add(new Dialog_ImportCustomPresets());
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(card.x + 12f + (tbW + 8f) * 2f, tbY, tbW, 24f), "TM_RS_CP_ExportAll".Translate(), RaceSupportTheme.CyanAccent, enabled: customList.Count > 0))
            {
                Find.WindowStack.Add(new Dialog_ExportCustomPresets(customList, "rwom_race_presets"));
            }

            if (customList.Count == 0)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = RaceSupportTheme.MutedText;
                Widgets.Label(new Rect(card.x + 12f, tbY + 32f, card.width - 24f, 40f), "TM_RS_CP_EmptyHint".Translate());
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                return;
            }

            float ry = tbY + 34f;
            for (int i = 0; i < customList.Count; i++)
            {
                var cp = customList[i];
                if (cp == null) continue;
                cp.EnsureValid();
                bool isActive = string.Equals(profile.appliedPreset, cp.name, StringComparison.Ordinal);

                Rect row = new Rect(card.x + 12f, ry, card.width - 24f, 31f);
                Widgets.DrawBoxSolid(row, isActive ? RaceSupportTheme.CardSelectedBg : (i % 2 == 1 ? new Color(0.14f, 0.16f, 0.21f, 0.85f) : RaceSupportTheme.ButtonBg));
                GUI.color = isActive ? RaceSupportTheme.ArcaneViolet : RaceSupportTheme.CardBorder;
                Widgets.DrawBox(row, 1);
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3f, row.height), isActive ? RaceSupportTheme.ArcaneViolet : RaceSupportTheme.EmeraldAccent);
                GUI.color = Color.white;

                // Right-side action buttons
                float bx = row.xMax - 4f;
                float delW = 24f;
                bx -= delW;
                if (RaceSupportTheme.DrawStyledButton(new Rect(bx, row.y + 4f, delW, 23f), "×", RaceSupportTheme.CrimsonAccent, danger: true, tooltip: "TM_RS_CP_DeleteTip".Translate()))
                {
                    var captured = cp;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "TM_RS_CP_DeleteConfirm".Translate(captured.name),
                        () =>
                        {
                            s.RemoveCustomPreset(captured.id);
                            s.Write();
                        },
                        destructive: true));
                }
                bx -= 4f;
                float updW = 54f;
                bx -= updW;
                if (RaceSupportTheme.DrawStyledButton(new Rect(bx, row.y + 4f, updW, 23f), "TM_RS_CP_UpdateShort".Translate(), tooltip: "TM_RS_CP_UpdateTip".Translate()))
                {
                    Find.WindowStack.Add(new Dialog_SaveCustomPreset(profile, cp.name, cp.id));
                }
                bx -= 4f;
                float shrW = 52f;
                bx -= shrW;
                if (RaceSupportTheme.DrawStyledButton(new Rect(bx, row.y + 4f, shrW, 23f), "TM_RS_CP_Share".Translate(), RaceSupportTheme.ArcaneViolet, tooltip: "TM_RS_CP_ShareTip".Translate()))
                {
                    Find.WindowStack.Add(new Dialog_ExportCustomPresets(new[] { cp }, cp.name));
                }
                bx -= 4f;
                float appW = 56f;
                bx -= appW;
                if (RaceSupportTheme.DrawStyledButton(new Rect(bx, row.y + 4f, appW, 23f), "TM_RS_CP_Apply".Translate(), RaceSupportTheme.EmeraldAccent, primary: isActive))
                {
                    cp.ApplyTo(profile, entry.ProfileKey);
                    EnsureStored(s, entry, profile);
                }

                // Budget readout pill
                var b = ArchetypePresets.CalculateBudget(cp.template, includePawnStats: true);
                string netStr = (b.Net >= 0f ? "+" : string.Empty) + b.Net.ToString("0");
                Color bc = Mathf.Abs(b.Net - s.randomTargetScore) <= s.randomBudgetTolerance
                    ? RaceSupportTheme.EmeraldAccent
                    : (b.Net > s.randomTargetScore ? RaceSupportTheme.GoldAccent : RaceSupportTheme.CrimsonAccent);
                float badgeW = 92f;
                bx -= (badgeW + 6f);
                RaceSupportTheme.DrawPillBadge(new Rect(bx, row.y + 6f, badgeW, 19f), $"{netStr} (+{b.Positive:0}/-{b.Negative:0})", bc);

                // Preset name
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = isActive ? RaceSupportTheme.GoldAccent : RaceSupportTheme.BodyText;
                float nameW = Mathf.Max(60f, bx - row.x - 14f);
                Widgets.Label(new Rect(row.x + 8f, row.y, nameW, row.height), cp.name);
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                ry += 36f;
            }
        }

        private void DrawClassesTab(Rect rect, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile)
        {
            float w = rect.width;
            float y = rect.y;
            Action mark = () => { profile.enabled = true; EnsureStored(s, entry, profile); };

            // Card 1: Spawn chances
            Rect chCard = new Rect(rect.x, y, w, 128f);
            RaceSupportTheme.DrawCardFrame(chCard, RaceSupportTheme.GoldAccent);
            RaceSupportTheme.DrawCardHeader(chCard, "TM_RS_HediffSecSpawn".Translate(), null, RaceSupportTheme.GoldAccent);
            RaceSupportTheme.DrawStatSliderRow(new Rect(chCard.x + 6f, y + 36f, w - 12f, 28f), "TM_RS_MageChance".Translate(), ref profile.mageChanceMult, 0f, 5f, false, mark, alternateBg: false);
            RaceSupportTheme.DrawStatSliderRow(new Rect(chCard.x + 6f, y + 65f, w - 12f, 28f), "TM_RS_FighterChance".Translate(), ref profile.fighterChanceMult, 0f, 5f, false, mark, alternateBg: true);
            RaceSupportTheme.DrawStatSliderRow(new Rect(chCard.x + 6f, y + 94f, w - 12f, 28f), "TM_RS_SupportChance".Translate(), ref profile.supportTraitChanceMult, 0f, 5f, false, mark, alternateBg: false);
            y += 136f;

            // Toolbar for per-class weights
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = RaceSupportTheme.GoldAccent;
            Widgets.Label(new Rect(rect.x + 2f, y, 120f, 24f), "TM_RS_ClassWeights".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            classSearch = RaceSupportTheme.DrawSearchBox(new Rect(rect.x + 124f, y, Mathf.Max(100f, w - 252f), 24f), classSearch);
            if (RaceSupportTheme.DrawStyledButton(new Rect(rect.xMax - 122f, y, 122f, 24f), "TM_RS_ResetWeights".Translate(), danger: true))
                profile.classWeights?.Clear();
            y += 30f;

            var mages = FilterClasses(FactionClassWeightSettings.GetClassEntries(true));
            var fighters = FilterClasses(FactionClassWeightSettings.GetClassEntries(false));
            var fceSnap = entry.Kind == RaceEntryKind.Xenotype ? FantasyCeBridge.GetSnapshot(entry.DefName) : null;

            Rect outer = new Rect(rect.x, y, w, Mathf.Max(80f, rect.yMax - y));
            float rowH = 38f;
            int maxRows = Mathf.Max(mages.Count, fighters.Count);
            Rect view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(outer.height, maxRows * rowH + 10f));
            Widgets.BeginScrollView(outer, ref editorScroll, view);
            float colW = (view.width - 12f) * 0.5f;
            DrawClassCol(new Rect(0f, 0f, colW, view.height), s, entry, profile, mages, rowH, RaceSupportTheme.ArcaneViolet, fceSnap);
            DrawClassCol(new Rect(colW + 12f, 0f, colW, view.height), s, entry, profile, fighters, rowH, RaceSupportTheme.EmeraldAccent, fceSnap);
            Widgets.EndScrollView();
        }

        private void DrawClassCol(Rect colRect, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile, List<FactionClassEntry> list, float rowH, Color tint, FantasyCeProfileSnapshot fceSnap)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                Rect row = new Rect(colRect.x, colRect.y + i * rowH, colRect.width, rowH - 3f);
                Widgets.DrawBoxSolid(row, i % 2 == 1 ? new Color(0.11f, 0.13f, 0.17f, 0.78f) : new Color(0.09f, 0.11f, 0.14f, 0.60f));
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 2f, row.height), new Color(tint.r, tint.g, tint.b, 0.60f));

                float val = profile.GetClassWeight(c.Key);
                bool fceGov = fceSnap != null && fceSnap.ProfileActive && fceSnap.ActiveAffinityClassKeys.Contains(c.Key) && s.fantasyCeCompatMode != FantasyCeCompatMode.IgnoreFantasyCe;
                bool custom = !RaceProfile.IsNeutral(val);
                string label = c.DisplayLabel() + (fceGov ? " [FCE]" : "");
                string right = val <= 0f ? "OFF" : $"{val:0.0}x";

                Text.Font = GameFont.Tiny;
                GUI.color = fceGov ? RaceSupportTheme.EmeraldAccent : (custom ? RaceSupportTheme.GoldAccent : RaceSupportTheme.BodyText);
                Widgets.Label(new Rect(row.x + 6f, row.y + 1f, row.width * 0.72f, 16f), label);
                Text.Anchor = TextAnchor.UpperRight;
                GUI.color = val <= 0f ? RaceSupportTheme.CrimsonAccent : (custom ? RaceSupportTheme.GoldAccent : RaceSupportTheme.MutedText);
                Widgets.Label(new Rect(row.x + row.width * 0.72f, row.y + 1f, row.width * 0.28f - 6f, 16f), right);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = tint;
                float nv = Widgets.HorizontalSlider(new Rect(row.x + 6f, row.y + 17f, row.width - 12f, 16f), val, 0f, 5f, false, null, null, null, 0.1f);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                if (Mathf.Abs(nv - val) > 0.005f)
                {
                    profile.SetClassWeight(c.Key, nv);
                    profile.enabled = true;
                    EnsureStored(s, entry, profile);
                }
            }
        }

        private List<FactionClassEntry> FilterClasses(List<FactionClassEntry> list)
        {
            if (string.IsNullOrWhiteSpace(classSearch)) return list;
            string n = classSearch.Trim();
            return list.Where(e => e.DisplayLabel().IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0 || e.Key.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private void DrawMagicMightTab(Rect rect, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile)
        {
            float w = rect.width - 16f;
            Action mark = () => { profile.enabled = true; EnsureStored(s, entry, profile); };
            Widgets.BeginScrollView(rect, ref editorScroll, new Rect(0f, 0f, w, 476f));
            float y = 0f;

            // Magic Card
            float magicH = 40f + 7 * 28f + 8f;
            Rect mCard = new Rect(0f, y, w, magicH);
            RaceSupportTheme.DrawCardFrame(mCard, RaceSupportTheme.ArcaneViolet);
            RaceSupportTheme.DrawCardHeader(mCard, "TM_RS_MagicHeader".Translate(), null, RaceSupportTheme.ArcaneViolet);
            float cy = y + 36f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MaxMP".Translate(), ref profile.maxMP, 0.25f, 3.0f, false, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MpRegen".Translate(), ref profile.mpRegenRate, 0.25f, 3.0f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MpCost".Translate(), ref profile.mpCost, 0.40f, 2.5f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_ArcaneDmg".Translate(), ref profile.arcaneDmg, 0.25f, 3.0f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MagicCD".Translate(), ref profile.magicCooldown, 0.40f, 2.5f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MagicXP".Translate(), ref profile.magicXpGain, 0.25f, 3.0f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_ArcaneRes".Translate(), ref profile.arcaneRes, 0.40f, 2.5f, false, mark, alternateBg: false);
            y += magicH + 10f;

            // Might Card
            float mightH = 40f + 6 * 28f + 8f;
            Rect fCard = new Rect(0f, y, w, mightH);
            RaceSupportTheme.DrawCardFrame(fCard, RaceSupportTheme.EmeraldAccent);
            RaceSupportTheme.DrawCardHeader(fCard, "TM_RS_MightHeader".Translate(), null, RaceSupportTheme.EmeraldAccent);
            cy = y + 36f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MaxSP".Translate(), ref profile.maxSP, 0.25f, 3.0f, false, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_SpRegen".Translate(), ref profile.spRegenRate, 0.25f, 3.0f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_SpCost".Translate(), ref profile.spCost, 0.40f, 2.5f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MightPwr".Translate(), ref profile.mightPwr, 0.25f, 3.0f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MightCD".Translate(), ref profile.mightCooldown, 0.40f, 2.5f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MightXP".Translate(), ref profile.mightXpGain, 0.25f, 3.0f, false, mark, alternateBg: true);
            Widgets.EndScrollView();
        }

        private void DrawPawnStatsTab(Rect rect, RaceSupportSettings s, RaceIdentityEntry entry, RaceProfile profile)
        {
            float w = rect.width - 16f;
            Action mark = () => { profile.enabled = true; EnsureStored(s, entry, profile); };
            Widgets.BeginScrollView(rect, ref editorScroll, new Rect(0f, 0f, w, 310f));

            float h = 58f + 8 * 28f + 8f;
            Rect card = new Rect(0f, 0f, w, h);
            RaceSupportTheme.DrawCardFrame(card, RaceSupportTheme.CyanAccent);
            RaceSupportTheme.DrawCardHeader(card, "TM_RS_TabPawn".Translate(), "TM_RS_PawnStatsInfo".Translate(), RaceSupportTheme.CyanAccent);

            float cy = 54f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_PsychicSens".Translate(), ref profile.psychicSensitivity, 0.40f, 2.50f, false, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MoveSpeed".Translate(), ref profile.moveSpeed, 0.55f, 1.80f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MeleeDmg".Translate(), ref profile.meleeDamageFactor, 0.40f, 2.50f, false, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_RangedCD".Translate(), ref profile.rangedCooldown, 0.50f, 2.00f, true, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_IncomingDmg".Translate(), ref profile.incomingDamageFactor, 0.50f, 2.00f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_Learning".Translate(), ref profile.globalLearningFactor, 0.40f, 2.50f, false, mark, alternateBg: true); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_MentalBreak".Translate(), ref profile.mentalBreakThreshold, 0.50f, 1.80f, true, mark, alternateBg: false); cy += 28f;
            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_WorkSpeed".Translate(), ref profile.workSpeedGlobal, 0.40f, 2.50f, false, mark, alternateBg: true);
            Widgets.EndScrollView();
        }

        private void DrawGlobalTab(Rect rect, RaceSupportSettings s)
        {
            float w = rect.width - 16f;
            Widgets.BeginScrollView(rect, ref editorScroll, new Rect(0f, 0f, w, 690f));
            float y = 0f;

            // Card 1: Compatibility & Save Rules
            float c1H = 38f + 3 * 28f + 9 * 24f + 12f;
            Rect c1 = new Rect(0f, y, w, c1H);
            RaceSupportTheme.DrawCardFrame(c1, RaceSupportTheme.GoldAccent);
            RaceSupportTheme.DrawCardHeader(c1, "TM_RS_CompatHeader".Translate(), null, RaceSupportTheme.GoldAccent);
            float cy = y + 36f;

            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, w - 24f, 24f), "TM_RS_StackMode".Translate(s.stackMode.ToString()), RaceSupportTheme.CyanAccent))
                s.stackMode = (ProfileStackMode)(((int)s.stackMode + 1) % 3);
            cy += 28f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, w - 24f, 24f), "TM_RS_FactionCompat".Translate(s.factionCompatMode.ToString()), RaceSupportTheme.GoldAccent))
                s.factionCompatMode = (FactionCompatMode)(((int)s.factionCompatMode + 1) % 3);
            cy += 28f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, w - 24f, 24f), "TM_RS_FceCompat".Translate(s.fantasyCeCompatMode.ToString()), RaceSupportTheme.EmeraldAccent))
                s.fantasyCeCompatMode = (FantasyCeCompatMode)(((int)s.fantasyCeCompatMode + 1) % 3);
            cy += 32f;

            Text.Font = GameFont.Tiny;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_ShowHediff".Translate(), ref s.showRacialHediff); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_RandomOnNewGame".Translate(), ref s.randomizeOnNewGame); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_ManualOverrideNew".Translate(), ref s.manualProfilesOverrideNewGame); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_UseFixedSeed".Translate(), ref s.useFixedSeedForNewGame); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_RollMidSave".Translate(), ref s.rollIfAddedMidSave); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_SkipCustomXeno".Translate(), ref s.skipForcedCustomXenotypes); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_EnablePawnStats".Translate(), ref s.enablePawnStatModifiers); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_EnableTooltips".Translate(), ref s.enableStatTooltips); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_DebugLog".Translate(), ref s.debugLog);
            Text.Font = GameFont.Small;
            y += c1H + 10f;

            // Card 2: Deterministic Randomizer & Actions
            var wcActive = WorldComponent_RaceSupport.Current;
            float budgetExtraH = 24f + (s.randomBalanceBudget ? (s.randomIncludeNegatives ? 54f : 22f) : 0f);
            float c2H = 38f + 28f + 30f + 4 * 24f + budgetExtraH + (wcActive != null ? 36f : 0f) + 66f + 12f;
            Rect c2 = new Rect(0f, y, w, c2H);
            RaceSupportTheme.DrawCardFrame(c2, RaceSupportTheme.ArcaneViolet);
            RaceSupportTheme.DrawCardHeader(c2, "TM_RS_RandomizerHeader".Translate(), null, RaceSupportTheme.ArcaneViolet);
            cy = y + 38f;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(12f, cy, 100f, 24f), "TM_RS_Seed".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            string nextBuf = Widgets.TextField(new Rect(116f, cy, 120f, 24f), s.randomSeed.ToString());
            if (int.TryParse(nextBuf, out int parsed)) s.randomSeed = parsed;
            if (RaceSupportTheme.DrawStyledButton(new Rect(244f, cy, 120f, 24f), "TM_RS_NewSeed".Translate(), RaceSupportTheme.ArcaneViolet))
                s.randomSeed = Rand.RangeInclusive(1, 999999);
            cy += 30f;

            RaceSupportTheme.DrawStatSliderRow(new Rect(6f, cy, w - 12f, 28f), "TM_RS_Variance".Translate(), ref s.randomVariance, 0.05f, 0.85f, false, null, rawPct: true);
            cy += 30f;

            Text.Font = GameFont.Tiny;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_IncludeNegatives".Translate(), ref s.randomIncludeNegatives); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_IncludeWeights".Translate(), ref s.randomIncludeClassWeights); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_IncludePawnStats".Translate(), ref s.randomIncludePawnStats); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_BiasByArchetype".Translate(), ref s.randomBiasByArchetype); cy += 24f;
            Widgets.CheckboxLabeled(new Rect(12f, cy, w - 24f, 22f), "TM_RS_BalanceBudget".Translate(), ref s.randomBalanceBudget); cy += 24f;
            if (s.randomBalanceBudget)
            {
                if (!s.randomIncludeNegatives)
                {
                    GUI.color = RaceSupportTheme.MutedText;
                    Widgets.Label(new Rect(24f, cy, w - 36f, 20f), "TM_RS_BalanceNeedsNegatives".Translate());
                    GUI.color = Color.white;
                    cy += 22f;
                }
                else
                {
                    string targetText = (s.randomTargetScore >= 0f ? "+" : string.Empty) + s.randomTargetScore.ToString("0");
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(24f, cy, 190f, 22f), "TM_RS_TargetScore".Translate(targetText));
                    Text.Anchor = TextAnchor.UpperLeft;
                    s.randomTargetScore = (float)Math.Round(Widgets.HorizontalSlider(new Rect(218f, cy + 4f, w - 238f, 18f), s.randomTargetScore, -30f, 30f), 0);
                    cy += 26f;

                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(24f, cy, 190f, 22f), "TM_RS_BudgetTolerance".Translate(s.randomBudgetTolerance.ToString("0")));
                    Text.Anchor = TextAnchor.UpperLeft;
                    s.randomBudgetTolerance = (float)Math.Round(Widgets.HorizontalSlider(new Rect(218f, cy + 4f, w - 238f, 18f), s.randomBudgetTolerance, 0f, 20f), 0);
                    cy += 28f;
                }
            }
            Text.Font = GameFont.Small;

            float bw = (w - 24f - 10f) / 2f;
            if (wcActive != null)
            {
                if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, w - 24f, 28f), "TM_RS_RollWorldNow".Translate(wcActive.worldSeed > 0 ? wcActive.worldSeed.ToString() : "—"), RaceSupportTheme.GoldAccent, primary: true))
                {
                    int nextSeed = s.useFixedSeedForNewGame ? s.randomSeed : WorldComponent_RaceSupport.GenerateFreshWorldSeed();
                    wcActive.RollAllIntoWorld(nextSeed, s, respectManualTemplates: s.manualProfilesOverrideNewGame);
                    Messages.Message("TM_RS_RollWorldDone".Translate(nextSeed), MessageTypeDefOf.TaskCompletion, false);
                }
                cy += 34f;
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, bw, 28f), "TM_RS_RandomizeAll".Translate(), RaceSupportTheme.ArcaneViolet))
            {
                var classKeys = AllClassKeys();
                var all = RaceDetector.AllEntries;
                for (int i = 0; i < all.Count; i++)
                {
                    var p = wcActive != null && wcActive.initializedForWorld
                        ? (wcActive.GetProfile(all[i].ProfileKey) ?? new RaceProfile { profileKey = all[i].ProfileKey })
                        : s.GetOrCreateProfile(all[i].ProfileKey);
                    ArchetypePresets.RandomizeProfile(p, all[i], s.randomSeed, s.randomVariance, s.randomIncludeNegatives, s.randomIncludeClassWeights, s.randomIncludePawnStats, s.randomBiasByArchetype, classKeys, s.randomBalanceBudget, s.randomTargetScore, s.randomBudgetTolerance);
                    if (wcActive != null && wcActive.initializedForWorld) wcActive.SetProfile(all[i].ProfileKey, p);
                }
                RaceSupportEngine.ForceRefreshActivePawns();
                Messages.Message("TM_RS_RandomizeAllDone".Translate(all.Count, s.randomSeed), MessageTypeDefOf.TaskCompletion, false);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + bw + 10f, cy, bw, 28f), "TM_RS_PresetAll".Translate(), RaceSupportTheme.GoldAccent))
            {
                var all = RaceDetector.AllEntries;
                for (int i = 0; i < all.Count; i++)
                {
                    var p = wcActive != null && wcActive.initializedForWorld
                        ? (wcActive.GetProfile(all[i].ProfileKey) ?? new RaceProfile { profileKey = all[i].ProfileKey })
                        : s.GetOrCreateProfile(all[i].ProfileKey);
                    ArchetypePresets.ApplyPreset(p, all[i].DetectedArchetype);
                    if (wcActive != null && wcActive.initializedForWorld) wcActive.SetProfile(all[i].ProfileKey, p);
                }
                RaceSupportEngine.ForceRefreshActivePawns();
                Messages.Message("TM_RS_PresetAllDone".Translate(all.Count), MessageTypeDefOf.TaskCompletion, false);
            }
            cy += 34f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f, cy, bw, 26f), "TM_RS_Rescan".Translate(), RaceSupportTheme.CyanAccent))
            {
                RaceDetector.Refresh();
                FantasyCeBridge.Initialize();
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(12f + bw + 10f, cy, bw, 26f), "TM_RS_ResetAll".Translate(), danger: true))
            {
                if (wcActive != null && wcActive.initializedForWorld) wcActive.worldProfiles.Clear();
                s.profiles.Clear();
                RaceSupportEngine.ForceRefreshActivePawns();
            }
            Widgets.EndScrollView();
        }

        private static List<string> AllClassKeys()
        {
            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in FactionClassWeightSettings.GetClassEntries(true).Concat(FactionClassWeightSettings.GetClassEntries(false)))
            {
                if (e != null && !string.IsNullOrEmpty(e.Key) && seen.Add(e.Key))
                    keys.Add(e.Key);
            }
            return keys;
        }
    }
}
