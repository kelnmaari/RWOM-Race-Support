using System;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Shared visual palette and reusable card/tab/slider primitives matching
    /// Aetheric's main SettingsHubDrawer and Unified/Golem Grimoire windows.
    /// </summary>
    public static class RaceSupportTheme
    {
        public static readonly Color ViewportBg = new Color(0.07f, 0.08f, 0.11f, 0.80f);
        public static readonly Color CardBg = new Color(0.11f, 0.13f, 0.17f, 0.92f);
        public static readonly Color CardSelectedBg = new Color(0.17f, 0.22f, 0.32f, 0.97f);
        public static readonly Color CardBorder = new Color(0.28f, 0.34f, 0.44f, 0.70f);
        public static readonly Color TabActiveBg = new Color(0.20f, 0.34f, 0.50f, 0.96f);
        public static readonly Color TabIdleBg = new Color(0.12f, 0.14f, 0.18f, 0.92f);
        public static readonly Color ButtonBg = new Color(0.15f, 0.18f, 0.24f, 0.95f);
        public static readonly Color ButtonAccentBg = new Color(0.20f, 0.31f, 0.44f, 0.96f);
        public static readonly Color ButtonDangerBg = new Color(0.32f, 0.14f, 0.15f, 0.94f);
        public static readonly Color DividerColor = new Color(1f, 1f, 1f, 0.09f);

        public static readonly Color GoldAccent = new Color(0.90f, 0.74f, 0.36f, 1f);
        public static readonly Color CyanAccent = new Color(0.36f, 0.82f, 0.96f, 1f);
        public static readonly Color EmeraldAccent = new Color(0.34f, 0.86f, 0.52f, 1f);
        public static readonly Color ArcaneViolet = new Color(0.76f, 0.56f, 0.98f, 1f);
        public static readonly Color CrimsonAccent = new Color(0.92f, 0.40f, 0.40f, 1f);
        public static readonly Color AmberAccent = new Color(0.95f, 0.68f, 0.26f, 1f);
        public static readonly Color MutedText = new Color(0.68f, 0.73f, 0.80f, 0.96f);
        public static readonly Color BodyText = new Color(0.90f, 0.92f, 0.96f, 1f);
        public static readonly Color TipBadgeColor = new Color(0.56f, 0.74f, 0.92f, 0.72f);

        public static Color GetArchetypeAccent(ArchetypeKind kind) => kind switch
        {
            ArchetypeKind.ArcaneElfFey => ArcaneViolet,
            ArchetypeKind.SturdyDwarfGolem => AmberAccent,
            ArchetypeKind.BrutalOrcWarrior => CrimsonAccent,
            ArchetypeKind.DarkVampireUndead => new Color(0.84f, 0.34f, 0.52f),
            ArchetypeKind.DraconicReptilian => new Color(0.96f, 0.52f, 0.24f),
            ArchetypeKind.NimbleBeastkin => EmeraldAccent,
            ArchetypeKind.SyntheticConstruct => CyanAccent,
            ArchetypeKind.ExoticBioInsectSlime => new Color(0.42f, 0.88f, 0.74f),
            ArchetypeKind.CelestialAngelic => GoldAccent,
            ArchetypeKind.InfernalDemonic => new Color(0.96f, 0.32f, 0.30f),
            _ => MutedText
        };

        public static void DrawViewportBox(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, ViewportBg);
            GUI.color = CardBorder;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;
        }

        public static void DrawCardFrame(Rect rect, Color accent, bool selected = false)
        {
            Widgets.DrawBoxSolid(rect, selected ? CardSelectedBg : CardBg);
            GUI.color = selected ? new Color(accent.r, accent.g, accent.b, 0.80f) : CardBorder;
            Widgets.DrawBox(rect, 1);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3f, rect.height), new Color(accent.r, accent.g, accent.b, selected ? 1f : 0.78f));
            GUI.color = Color.white;
        }

        public static void DrawCardHeader(Rect rect, string title, string subtitle, Color accent, string rightPill = null, Color? rightPillColor = null)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = accent;
            float pillReserve = string.IsNullOrEmpty(rightPill) ? 0f : 120f;
            Widgets.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f - pillReserve, 21f), title);

            if (!string.IsNullOrEmpty(rightPill))
            {
                Color pc = rightPillColor ?? accent;
                Rect pr = new Rect(rect.xMax - 122f, rect.y + 8f, 110f, 19f);
                Widgets.DrawBoxSolid(pr, new Color(pc.r, pc.g, pc.b, 0.16f));
                GUI.color = new Color(pc.r, pc.g, pc.b, 0.55f);
                Widgets.DrawBox(pr, 1);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = pc;
                Widgets.Label(pr, rightPill);
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }

            float lineY = rect.y + 30f;
            if (!string.IsNullOrEmpty(subtitle))
            {
                Text.Font = GameFont.Tiny;
                GUI.color = MutedText;
                Widgets.Label(new Rect(rect.x + 12f, rect.y + 28f, rect.width - 24f, 17f), subtitle);
                lineY = rect.y + 46f;
                Text.Font = GameFont.Small;
            }
            GUI.color = DividerColor;
            Widgets.DrawLineHorizontal(rect.x + 12f, lineY, rect.width - 24f);
            GUI.color = Color.white;
        }

        public static bool DrawTabPill(Rect rect, string label, bool active, Color? accentOverride = null, GameFont font = GameFont.Tiny)
        {
            Color accent = accentOverride ?? GoldAccent;
            Widgets.DrawBoxSolid(rect, active ? TabActiveBg : TabIdleBg);
            GUI.color = active ? new Color(accent.r, accent.g, accent.b, 0.72f) : CardBorder;
            Widgets.DrawBox(rect, 1);
            if (active)
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.yMax - 3f, rect.width - 2f, 2.5f), accent);
            Widgets.DrawHighlightIfMouseover(rect);

            GameFont pf = Text.Font;
            TextAnchor pa = Text.Anchor;
            Text.Font = font;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = active ? accent : BodyText;
            Widgets.Label(rect, label);
            GUI.color = Color.white;
            Text.Font = pf;
            Text.Anchor = pa;
            return Widgets.ButtonInvisible(rect);
        }

        public static bool DrawStyledButton(Rect rect, string label, Color? accent = null, bool primary = false, bool danger = false, bool enabled = true, string tooltip = null)
        {
            Color bg = danger ? ButtonDangerBg : (primary ? ButtonAccentBg : ButtonBg);
            Color border = accent ?? (danger ? CrimsonAccent : (primary ? GoldAccent : CardBorder));

            Color prev = GUI.color;
            bool prevEn = GUI.enabled;
            GUI.enabled = enabled;

            Widgets.DrawBoxSolid(rect, enabled ? bg : new Color(0.10f, 0.11f, 0.13f, 0.65f));
            GUI.color = enabled ? new Color(border.r, border.g, border.b, primary || danger ? 0.78f : 0.60f) : new Color(0.25f, 0.27f, 0.30f, 0.50f);
            Widgets.DrawBox(rect, 1);
            if (enabled) Widgets.DrawHighlightIfMouseover(rect);

            TextAnchor pa = Text.Anchor;
            GameFont pf = Text.Font;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = enabled ? (primary ? GoldAccent : (danger ? new Color(1f, 0.72f, 0.72f) : BodyText)) : new Color(0.50f, 0.52f, 0.56f);
            Widgets.Label(rect, label);
            Text.Font = pf;
            Text.Anchor = pa;
            GUI.color = prev;

            if (!string.IsNullOrEmpty(tooltip))
                TooltipHandler.TipRegion(rect, tooltip);

            bool clicked = enabled && Widgets.ButtonInvisible(rect);
            GUI.enabled = prevEn;
            return clicked;
        }

        public static void DrawPillBadge(Rect rect, string text, Color color)
        {
            Widgets.DrawBoxSolid(rect, new Color(color.r, color.g, color.b, 0.16f));
            GUI.color = new Color(color.r, color.g, color.b, 0.55f);
            Widgets.DrawBox(rect, 1);
            GameFont pf = Text.Font;
            TextAnchor pa = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = color;
            Widgets.Label(rect, text);
            GUI.color = Color.white;
            Text.Font = pf;
            Text.Anchor = pa;
        }

        public static void DrawTipBadge(Rect row, string tip)
        {
            if (string.IsNullOrEmpty(tip)) return;
            TooltipHandler.TipRegion(row, tip);
            Rect badge = new Rect(row.xMax - 18f, row.y + (row.height - 16f) * 0.5f, 16f, 16f);
            Color prev = GUI.color;
            GameFont prevF = Text.Font;
            TextAnchor prevA = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Mouse.IsOver(row) ? GoldAccent : TipBadgeColor;
            Widgets.Label(badge, "?");
            GUI.color = prev;
            Text.Font = prevF;
            Text.Anchor = prevA;
        }

        public static string DrawSearchBox(Rect rect, string value, Action onChanged = null)
        {
            float clearW = 24f;
            Rect fieldRect = new Rect(rect.x, rect.y, Mathf.Max(60f, rect.width - clearW - 3f), rect.height);
            string next = Widgets.TextField(fieldRect, value ?? string.Empty);
            if (next != value)
            {
                value = next;
                onChanged?.Invoke();
            }
            if (DrawStyledButton(new Rect(fieldRect.xMax + 3f, rect.y, clearW, rect.height), "×") && !string.IsNullOrEmpty(value))
            {
                value = string.Empty;
                onChanged?.Invoke();
            }
            return value;
        }

        /// <summary>
        /// Draws a stat row matching Aetheric's Hub aesthetic: label, slider with centered delta indicator bar,
        /// color-coded multiplier + percentage readout, and subtle hover highlight.
        /// </summary>
        public static void DrawStatSliderRow(
            Rect rect,
            string label,
            ref float value,
            float min,
            float max,
            bool lowerIsBetter,
            Action onChanged,
            bool rawPct = false,
            bool alternateBg = false,
            string tooltip = null)
        {
            if (alternateBg)
                Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.025f));
            Widgets.DrawHighlightIfMouseover(rect);

            float tipSpace = string.IsNullOrEmpty(tooltip) ? 4f : 22f;
            float labelW = Mathf.Min(230f, rect.width * 0.42f);
            float readoutW = 108f;
            float sliderX = rect.x + labelW + 6f;
            float sliderW = Mathf.Max(80f, rect.width - labelW - readoutW - tipSpace - 14f);

            bool isGood = !rawPct && (lowerIsBetter ? value < 0.995f : value > 1.005f);
            bool isBad = !rawPct && (lowerIsBetter ? value > 1.005f : value < 0.995f);
            Color valColor = isGood ? EmeraldAccent : (isBad ? CrimsonAccent : MutedText);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = BodyText;
            Widgets.Label(new Rect(rect.x + 6f, rect.y, labelW - 6f, rect.height), label);

            // Subtle colored track under the slider showing deviation from 1.0x
            if (!rawPct && min < 1f && max > 1f)
            {
                float trackY = rect.y + rect.height * 0.5f - 2f;
                float normMid = Mathf.InverseLerp(min, max, 1f);
                float normVal = Mathf.InverseLerp(min, max, value);
                float xMid = sliderX + normMid * sliderW;
                float xVal = sliderX + normVal * sliderW;
                Widgets.DrawBoxSolid(new Rect(xMid - 1f, trackY - 3f, 2f, 10f), new Color(1f, 1f, 1f, 0.25f));
                if (Mathf.Abs(xVal - xMid) > 1f)
                {
                    float bx = Mathf.Min(xMid, xVal);
                    float bw = Mathf.Abs(xVal - xMid);
                    Widgets.DrawBoxSolid(new Rect(bx, trackY, bw, 4f), new Color(valColor.r, valColor.g, valColor.b, 0.72f));
                }
            }

            GUI.color = isGood ? EmeraldAccent : (isBad ? CrimsonAccent : Color.white);
            float nv = Widgets.HorizontalSlider(new Rect(sliderX, rect.y + (rect.height - 16f) * 0.5f, sliderW, 16f), value, min, max, true, null, null, null, 0.01f);
            GUI.color = Color.white;
            nv = (float)Math.Round(nv, 2);
            if (Mathf.Abs(nv - value) > 0.005f)
            {
                value = nv;
                onChanged?.Invoke();
            }

            string text;
            if (rawPct)
            {
                text = $"±{Mathf.RoundToInt(value * 100f)}%";
                valColor = GoldAccent;
            }
            else
            {
                int deltaPct = Mathf.RoundToInt((value - 1f) * 100f);
                text = $"{value:0.00}x ({(deltaPct >= 0 ? "+" : "")}{deltaPct}%)";
            }
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = valColor;
            Widgets.Label(new Rect(rect.xMax - readoutW - tipSpace, rect.y, readoutW, rect.height), text);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            if (!string.IsNullOrEmpty(tooltip))
                DrawTipBadge(rect, tooltip);
        }
    }
}
