using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    public sealed class Dialog_SaveCustomPreset : Window
    {
        private readonly RaceProfile source;
        private readonly string existingId;
        private readonly Action<CustomRacePreset> onSaved;
        private string presetName;
        private bool focusPending = true;

        public override Vector2 InitialSize => new Vector2(440f, 210f);

        public Dialog_SaveCustomPreset(RaceProfile source, string suggestedName, string existingId = null, Action<CustomRacePreset> onSaved = null)
        {
            this.source = source ?? new RaceProfile();
            this.existingId = existingId;
            this.onSaved = onSaved;
            presetName = CustomRacePreset.SanitizeName(suggestedName);
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            forcePause = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            float y = inRect.y;
            Text.Font = GameFont.Medium;
            GUI.color = RaceSupportTheme.GoldAccent;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 30f),
                (string.IsNullOrEmpty(existingId) ? "TM_RS_CP_SaveTitle" : "TM_RS_CP_UpdateTitle").Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 34f;

            var budget = ArchetypePresets.CalculateBudget(source, includePawnStats: true);
            string netStr = (budget.Net >= 0f ? "+" : string.Empty) + budget.Net.ToString("0");
            Text.Font = GameFont.Tiny;
            GUI.color = RaceSupportTheme.MutedText;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 20f),
                "TM_RS_BudgetSummary".Translate(netStr, budget.Positive.ToString("0"), budget.Negative.ToString("0")));
            GUI.color = Color.white;
            y += 26f;

            Widgets.Label(new Rect(inRect.x, y, inRect.width, 18f), "TM_RS_CP_NameLabel".Translate());
            y += 20f;
            Text.Font = GameFont.Small;

            GUI.SetNextControlName("TM_RS_CP_NameInput");
            string next = Widgets.TextField(new Rect(inRect.x, y, inRect.width, 28f), presetName);
            if (next.Length > CustomRacePreset.MaxNameLength) next = next.Substring(0, CustomRacePreset.MaxNameLength);
            presetName = next;
            if (focusPending)
            {
                focusPending = false;
                UI.FocusControl("TM_RS_CP_NameInput", this);
            }

            if (Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
            {
                SaveAndClose();
                Event.current.Use();
                return;
            }

            float btnY = inRect.yMax - 32f;
            float bw = (inRect.width - 10f) * 0.5f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x, btnY, bw, 30f), "TM_RS_CP_SaveBtn".Translate(), RaceSupportTheme.GoldAccent, primary: true, enabled: !string.IsNullOrWhiteSpace(presetName)))
            {
                SaveAndClose();
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x + bw + 10f, btnY, bw, 30f), "Cancel".Translate()))
            {
                Close();
            }
        }

        private void SaveAndClose()
        {
            var s = RaceSupportSettings.Instance;
            if (s == null) return;
            var saved = s.SaveCustomPreset(presetName, source, existingId);
            s.Write();
            Messages.Message("TM_RS_CP_SavedMsg".Translate(saved.name), MessageTypeDefOf.TaskCompletion, false);
            onSaved?.Invoke(saved);
            Close();
        }
    }

    public sealed class Dialog_ExportCustomPresets : Window
    {
        private readonly List<CustomRacePreset> presets;
        private readonly string shareCode;
        private string fileName;

        public override Vector2 InitialSize => new Vector2(560f, 360f);

        public Dialog_ExportCustomPresets(IReadOnlyList<CustomRacePreset> presets, string defaultFileName)
        {
            this.presets = presets != null ? presets.Where(p => p != null).ToList() : new List<CustomRacePreset>();
            shareCode = CustomPresetShare.ExportToShareCode(this.presets);
            fileName = CustomPresetShare.SanitizeFileName(defaultFileName);
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            float y = inRect.y;
            Text.Font = GameFont.Medium;
            GUI.color = RaceSupportTheme.GoldAccent;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 30f), "TM_RS_CP_ExportTitle".Translate(presets.Count));
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            y += 32f;

            GUI.color = RaceSupportTheme.MutedText;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 32f), "TM_RS_CP_ExportHint".Translate());
            GUI.color = Color.white;
            y += 36f;

            Widgets.TextArea(new Rect(inRect.x, y, inRect.width, 130f), shareCode, readOnly: true);
            y += 138f;

            float bw = (inRect.width - 10f) * 0.5f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x, y, bw, 28f), "TM_RS_CP_CopyCode".Translate(), RaceSupportTheme.ArcaneViolet, primary: true))
            {
                GUIUtility.systemCopyBuffer = shareCode;
                Messages.Message("TM_RS_CP_CodeCopied".Translate(presets.Count), MessageTypeDefOf.TaskCompletion, false);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x + bw + 10f, y, bw, 28f), "TM_RS_CP_CopyXml".Translate(), RaceSupportTheme.CyanAccent))
            {
                GUIUtility.systemCopyBuffer = CustomPresetShare.ExportToXml(presets);
                Messages.Message("TM_RS_CP_XmlCopied".Translate(presets.Count), MessageTypeDefOf.TaskCompletion, false);
            }
            y += 38f;

            GUI.color = RaceSupportTheme.MutedText;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 18f), "TM_RS_CP_FileNameLabel".Translate());
            GUI.color = Color.white;
            y += 18f;

            fileName = Widgets.TextField(new Rect(inRect.x, y, inRect.width - 216f, 26f), fileName);
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.xMax - 208f, y, 108f, 26f), "TM_RS_CP_SaveFile".Translate(), RaceSupportTheme.EmeraldAccent))
            {
                if (CustomPresetShare.TryExportToFile(presets, fileName, out string fullPath, out string err))
                    Messages.Message("TM_RS_CP_FileSaved".Translate(Path.GetFileName(fullPath)), MessageTypeDefOf.TaskCompletion, false);
                else
                    Messages.Message("TM_RS_CP_ImportError".Translate(err), MessageTypeDefOf.RejectInput, false);
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.xMax - 94f, y, 94f, 26f), "TM_RS_CP_OpenFolder".Translate()))
            {
                CustomPresetShare.EnsurePresetsFolderAndOpen();
            }

            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.xMax - 110f, inRect.yMax - 30f, 110f, 28f), "Close".Translate()))
                Close();
            Text.Font = GameFont.Small;
        }
    }

    public sealed class Dialog_ImportCustomPresets : Window
    {
        private readonly Action onImported;
        private string inputText = string.Empty;
        private string lastValidated = null;
        private List<CustomRacePreset> parsed = new List<CustomRacePreset>();
        private string parseError = string.Empty;
        private bool canImport;

        public override Vector2 InitialSize => new Vector2(560f, 390f);

        public Dialog_ImportCustomPresets(Action onImported = null)
        {
            this.onImported = onImported;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        private void RevalidateIfNeeded()
        {
            if (lastValidated == inputText) return;
            lastValidated = inputText;
            if (string.IsNullOrWhiteSpace(inputText))
            {
                parsed.Clear();
                parseError = string.Empty;
                canImport = false;
                return;
            }
            canImport = CustomPresetShare.TryImportFromText(inputText, out parsed, out parseError);
        }

        public override void DoWindowContents(Rect inRect)
        {
            float y = inRect.y;
            Text.Font = GameFont.Medium;
            GUI.color = RaceSupportTheme.GoldAccent;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 30f), "TM_RS_CP_ImportTitle".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            y += 32f;

            GUI.color = RaceSupportTheme.MutedText;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 32f), "TM_RS_CP_ImportHint".Translate());
            GUI.color = Color.white;
            y += 34f;

            float bw = (inRect.width - 20f) / 3f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x, y, bw, 26f), "TM_RS_CP_PasteClipboard".Translate(), RaceSupportTheme.ArcaneViolet))
            {
                inputText = GUIUtility.systemCopyBuffer ?? string.Empty;
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x + bw + 10f, y, bw, 26f), "TM_RS_CP_LoadFile".Translate(), RaceSupportTheme.CyanAccent))
            {
                OpenFileMenu();
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x + (bw + 10f) * 2f, y, bw, 26f), "TM_RS_CP_OpenFolder".Translate()))
            {
                CustomPresetShare.EnsurePresetsFolderAndOpen();
            }
            y += 34f;

            inputText = Widgets.TextArea(new Rect(inRect.x, y, inRect.width, 165f), inputText);
            y += 172f;

            RevalidateIfNeeded();
            if (canImport)
            {
                string names = string.Join(", ", parsed.Take(5).Select(p => p.name));
                if (parsed.Count > 5) names += $" +{parsed.Count - 5}";
                GUI.color = RaceSupportTheme.EmeraldAccent;
                Widgets.Label(new Rect(inRect.x, y, inRect.width, 36f), "TM_RS_CP_ReadyPreview".Translate(parsed.Count, names));
            }
            else if (!string.IsNullOrEmpty(parseError))
            {
                GUI.color = RaceSupportTheme.CrimsonAccent;
                Widgets.Label(new Rect(inRect.x, y, inRect.width, 36f), "TM_RS_CP_ImportError".Translate(parseError));
            }
            GUI.color = Color.white;

            float btnY = inRect.yMax - 30f;
            float b2 = (inRect.width - 10f) * 0.5f;
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x, btnY, b2, 28f), "TM_RS_CP_ImportBtn".Translate(), RaceSupportTheme.EmeraldAccent, primary: true, enabled: canImport))
            {
                var s = RaceSupportSettings.Instance;
                if (s != null)
                {
                    int added = s.AddImportedPresets(parsed);
                    s.Write();
                    Messages.Message("TM_RS_CP_ImportedMsg".Translate(added), MessageTypeDefOf.TaskCompletion, false);
                    onImported?.Invoke();
                    Close();
                }
            }
            if (RaceSupportTheme.DrawStyledButton(new Rect(inRect.x + b2 + 10f, btnY, b2, 28f), "Cancel".Translate()))
            {
                Close();
            }
            Text.Font = GameFont.Small;
        }

        private void OpenFileMenu()
        {
            var files = CustomPresetShare.ListPresetFiles();
            if (files.Count == 0)
            {
                Messages.Message("TM_RS_CP_NoFiles".Translate(CustomPresetShare.PresetsDirectory), MessageTypeDefOf.RejectInput, false);
                return;
            }
            var options = new List<FloatMenuOption>(files.Count);
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i];
                string label = Path.GetFileName(path);
                options.Add(new FloatMenuOption(label, () =>
                {
                    if (CustomPresetShare.TryImportFromFile(path, out var loaded, out string err))
                    {
                        inputText = CustomPresetShare.ExportToXml(loaded);
                        lastValidated = null;
                    }
                    else
                    {
                        Messages.Message("TM_RS_CP_ImportError".Translate(err), MessageTypeDefOf.RejectInput, false);
                    }
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
