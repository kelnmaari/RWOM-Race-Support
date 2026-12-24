using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEngine;
using Verse;

namespace TorannMagic.RaceSupport
{
    /// <summary>
    /// Portable export/import for custom race &amp; xenotype presets.
    /// Supports both compact share codes (RWOM-RS1:...) for Discord/Steam comments
    /// and human-readable XML files stored in Config/RWoM_RaceSupport_Presets/.
    /// </summary>
    public static class CustomPresetShare
    {
        public const string SharePrefix = "RWOM-RS1:";
        public const int FormatVersion = 1;
        public const int MaxPresetsPerImport = 200;
        public const int MaxShareCodeLength = 262144;
        public const int MaxXmlBytes = 524288;

        public static string PresetsDirectory
        {
            get
            {
                string configDir = GenFilePaths.ConfigFolderPath;
                return Path.Combine(configDir, "RWoM_RaceSupport_Presets");
            }
        }

        public static string ExportToXml(IReadOnlyList<CustomRacePreset> presets)
        {
            var root = new XElement("RWoMRacePresets", new XAttribute("version", FormatVersion));
            if (presets != null)
            {
                for (int i = 0; i < presets.Count; i++)
                {
                    var p = presets[i];
                    if (p == null) continue;
                    p.EnsureValid();
                    root.Add(SerializePreset(p));
                }
            }
            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
            return doc.Declaration + Environment.NewLine + doc.ToString(SaveOptions.None);
        }

        public static string ExportToShareCode(IReadOnlyList<CustomRacePreset> presets)
        {
            var root = new XElement("RWoMRacePresets", new XAttribute("version", FormatVersion));
            if (presets != null)
            {
                for (int i = 0; i < presets.Count; i++)
                {
                    var p = presets[i];
                    if (p == null) continue;
                    p.EnsureValid();
                    root.Add(SerializePreset(p));
                }
            }
            byte[] utf8 = Encoding.UTF8.GetBytes(root.ToString(SaveOptions.DisableFormatting));
            using var ms = new MemoryStream();
            using (var gz = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true))
            {
                gz.Write(utf8, 0, utf8.Length);
            }
            return SharePrefix + Convert.ToBase64String(ms.ToArray());
        }

        public static bool TryImportFromText(string text, out List<CustomRacePreset> presets, out string error)
        {
            presets = new List<CustomRacePreset>();
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(text))
            {
                error = "Empty input.";
                return false;
            }

            string trimmed = text.Trim();
            if (trimmed.Length > MaxShareCodeLength)
            {
                error = "Input is too large.";
                return false;
            }

            string xml;
            if (trimmed.StartsWith(SharePrefix, StringComparison.OrdinalIgnoreCase))
            {
                string b64 = trimmed.Substring(SharePrefix.Length).Trim();
                // Strip whitespace/newlines so codes wrapped by Discord/chat still decode cleanly.
                var sb = new StringBuilder(b64.Length);
                for (int i = 0; i < b64.Length; i++)
                {
                    char ch = b64[i];
                    if (!char.IsWhiteSpace(ch)) sb.Append(ch);
                }
                if (!TryDecompressBase64(sb.ToString(), out xml, out error))
                    return false;
            }
            else if (trimmed.StartsWith("<", StringComparison.Ordinal))
            {
                xml = trimmed;
            }
            else
            {
                error = $"Expected a '{SharePrefix}...' share code or XML (<RWoMRacePresets>).";
                return false;
            }

            return TryParseXml(xml, out presets, out error);
        }

        public static bool TryExportToFile(IReadOnlyList<CustomRacePreset> presets, string baseFileName, out string fullPath, out string error)
        {
            fullPath = string.Empty;
            error = string.Empty;
            try
            {
                if (presets == null || presets.Count == 0)
                {
                    error = "No presets to export.";
                    return false;
                }
                string dir = PresetsDirectory;
                Directory.CreateDirectory(dir);
                string fileName = SanitizeFileName(baseFileName);
                if (!fileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    fileName += ".xml";
                fullPath = Path.Combine(dir, fileName);
                string xml = ExportToXml(presets);
                File.WriteAllText(fullPath, xml, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool TryImportFromFile(string fullPath, out List<CustomRacePreset> presets, out string error)
        {
            presets = new List<CustomRacePreset>();
            error = string.Empty;
            try
            {
                if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                {
                    error = "File not found.";
                    return false;
                }
                var info = new FileInfo(fullPath);
                if (info.Length > MaxXmlBytes)
                {
                    error = "XML file is too large.";
                    return false;
                }
                string xml = File.ReadAllText(fullPath, Encoding.UTF8);
                return TryParseXml(xml, out presets, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static List<string> ListPresetFiles()
        {
            try
            {
                string dir = PresetsDirectory;
                if (!Directory.Exists(dir)) return new List<string>();
                return Directory.GetFiles(dir, "*.xml")
                    .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static void EnsurePresetsFolderAndOpen()
        {
            try
            {
                string dir = PresetsDirectory;
                Directory.CreateDirectory(dir);
                Application.OpenURL("file:///" + dir.Replace('\\', '/'));
            }
            catch (Exception ex)
            {
                Log.Warning($"[RWoM: Race Support] Could not open presets folder: {ex.Message}");
            }
        }

        public static string SanitizeFileName(string raw)
        {
            string s = (raw ?? string.Empty).Trim();
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                sb.Append(Array.IndexOf(invalid, ch) >= 0 ? '_' : ch);
            }
            string result = sb.ToString().Trim(' ', '.');
            if (result.Length > 64) result = result.Substring(0, 64).Trim(' ', '.');
            return string.IsNullOrEmpty(result) ? "rwom_race_presets" : result;
        }

        private static bool TryDecompressBase64(string base64, out string xml, out string error)
        {
            xml = string.Empty;
            error = string.Empty;
            byte[] compressed;
            try
            {
                compressed = Convert.FromBase64String(base64);
            }
            catch
            {
                error = "Invalid Base64 in share code.";
                return false;
            }

            try
            {
                using var input = new MemoryStream(compressed);
                using var gz = new GZipStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                byte[] buffer = new byte[4096];
                int total = 0;
                int read;
                while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += read;
                    if (total > MaxXmlBytes)
                    {
                        error = "Decompressed preset data exceeds size limit.";
                        return false;
                    }
                    output.Write(buffer, 0, read);
                }
                xml = Encoding.UTF8.GetString(output.ToArray());
                return true;
            }
            catch
            {
                error = "Corrupted share code payload.";
                return false;
            }
        }

        private static bool TryParseXml(string xml, out List<CustomRacePreset> presets, out string error)
        {
            presets = new List<CustomRacePreset>();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(xml))
            {
                error = "Empty XML content.";
                return false;
            }

            XDocument doc;
            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = MaxXmlBytes
                };
                using var sr = new StringReader(xml);
                using var reader = XmlReader.Create(sr, settings);
                doc = XDocument.Load(reader, LoadOptions.None);
            }
            catch (Exception ex)
            {
                error = "Invalid XML: " + ex.Message;
                return false;
            }

            var root = doc.Root;
            if (root == null || root.Name.LocalName != "RWoMRacePresets")
            {
                error = "Root element must be <RWoMRacePresets>.";
                return false;
            }

            var items = root.Elements("Preset").ToList();
            if (items.Count == 0)
            {
                error = "No <Preset> entries found.";
                return false;
            }
            if (items.Count > MaxPresetsPerImport)
            {
                error = $"Too many presets in one import (max {MaxPresetsPerImport}).";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                presets.Add(DeserializePreset(items[i]));
            }
            return true;
        }

        private static XElement SerializePreset(CustomRacePreset preset)
        {
            var t = preset.template ?? new RaceProfile();
            var el = new XElement("Preset", new XAttribute("name", preset.name ?? "Custom Preset"));

            AddIfChanged(el, "mageChanceMult", t.mageChanceMult);
            AddIfChanged(el, "fighterChanceMult", t.fighterChanceMult);
            AddIfChanged(el, "supportTraitChanceMult", t.supportTraitChanceMult);

            AddIfChanged(el, "maxMP", t.maxMP);
            AddIfChanged(el, "mpRegenRate", t.mpRegenRate);
            AddIfChanged(el, "mpCost", t.mpCost);
            AddIfChanged(el, "arcaneDmg", t.arcaneDmg);
            AddIfChanged(el, "magicCooldown", t.magicCooldown);
            AddIfChanged(el, "magicXpGain", t.magicXpGain);
            AddIfChanged(el, "arcaneRes", t.arcaneRes);

            AddIfChanged(el, "maxSP", t.maxSP);
            AddIfChanged(el, "spRegenRate", t.spRegenRate);
            AddIfChanged(el, "spCost", t.spCost);
            AddIfChanged(el, "mightPwr", t.mightPwr);
            AddIfChanged(el, "mightCooldown", t.mightCooldown);
            AddIfChanged(el, "mightXpGain", t.mightXpGain);

            AddIfChanged(el, "psychicSensitivity", t.psychicSensitivity);
            AddIfChanged(el, "moveSpeed", t.moveSpeed);
            AddIfChanged(el, "meleeDamageFactor", t.meleeDamageFactor);
            AddIfChanged(el, "rangedCooldown", t.rangedCooldown);
            AddIfChanged(el, "incomingDamageFactor", t.incomingDamageFactor);
            AddIfChanged(el, "globalLearningFactor", t.globalLearningFactor);
            AddIfChanged(el, "mentalBreakThreshold", t.mentalBreakThreshold);
            AddIfChanged(el, "workSpeedGlobal", t.workSpeedGlobal);

            if (t.classWeights != null && t.classWeights.Count > 0)
            {
                var weightsEl = new XElement("classWeights");
                foreach (var kv in t.classWeights.OrderBy(k => k.Key, StringComparer.Ordinal))
                {
                    if (string.IsNullOrEmpty(kv.Key) || RaceProfile.IsNeutral(kv.Value)) continue;
                    weightsEl.Add(new XElement("w",
                        new XAttribute("key", kv.Key),
                        new XAttribute("val", Fmt(kv.Value))));
                }
                if (weightsEl.HasElements) el.Add(weightsEl);
            }
            return el;
        }

        private static CustomRacePreset DeserializePreset(XElement el)
        {
            string name = CustomRacePreset.SanitizeName((string)el.Attribute("name"));
            var t = new RaceProfile
            {
                enabled = true,
                appliedPreset = name,
                mageChanceMult = ReadFloat(el, "mageChanceMult"),
                fighterChanceMult = ReadFloat(el, "fighterChanceMult"),
                supportTraitChanceMult = ReadFloat(el, "supportTraitChanceMult"),
                maxMP = ReadFloat(el, "maxMP"),
                mpRegenRate = ReadFloat(el, "mpRegenRate"),
                mpCost = ReadFloat(el, "mpCost"),
                arcaneDmg = ReadFloat(el, "arcaneDmg"),
                magicCooldown = ReadFloat(el, "magicCooldown"),
                magicXpGain = ReadFloat(el, "magicXpGain"),
                arcaneRes = ReadFloat(el, "arcaneRes"),
                maxSP = ReadFloat(el, "maxSP"),
                spRegenRate = ReadFloat(el, "spRegenRate"),
                spCost = ReadFloat(el, "spCost"),
                mightPwr = ReadFloat(el, "mightPwr"),
                mightCooldown = ReadFloat(el, "mightCooldown"),
                mightXpGain = ReadFloat(el, "mightXpGain"),
                psychicSensitivity = ReadFloat(el, "psychicSensitivity"),
                moveSpeed = ReadFloat(el, "moveSpeed"),
                meleeDamageFactor = ReadFloat(el, "meleeDamageFactor"),
                rangedCooldown = ReadFloat(el, "rangedCooldown"),
                incomingDamageFactor = ReadFloat(el, "incomingDamageFactor"),
                globalLearningFactor = ReadFloat(el, "globalLearningFactor"),
                mentalBreakThreshold = ReadFloat(el, "mentalBreakThreshold"),
                workSpeedGlobal = ReadFloat(el, "workSpeedGlobal")
            };

            var weightsEl = el.Element("classWeights");
            if (weightsEl != null)
            {
                foreach (var w in weightsEl.Elements("w"))
                {
                    string key = (string)w.Attribute("key");
                    string rawVal = (string)w.Attribute("val");
                    if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(rawVal)) continue;
                    if (float.TryParse(rawVal, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    {
                        t.SetClassWeight(key.Trim(), parsed);
                    }
                }
            }

            var preset = new CustomRacePreset
            {
                id = Guid.NewGuid().ToString("N"),
                name = name,
                template = t
            };
            preset.EnsureValid();
            return preset;
        }

        private static void AddIfChanged(XElement parent, string name, float value)
        {
            if (RaceProfile.IsNeutral(value)) return;
            parent.Add(new XElement(name, Fmt(value)));
        }

        private static float ReadFloat(XElement parent, string name)
        {
            var child = parent.Element(name);
            if (child == null) return 1f;
            return float.TryParse(child.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 1f;
        }

        private static string Fmt(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
