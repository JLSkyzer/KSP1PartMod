using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KSP1PartMod.Animation.Settings;
using KSP1PartMod.Native.Warnings;
using Redux.Ksp1Import;
using Redux.Ksp1Import.Config;

namespace KSP1PartMod.Game
{
    /// <summary>Missing-feature warnings (0.21.0, <c>ksp1_missing_warnings</c>): a postfix on Redux's
    /// <c>Ksp1PartLocalizationBuilder.AddPart</c> adds the marker to the part's title and the red block to its description, in the rows
    /// Redux is about to register. Only the display text changes. Armed before the import; a member that is missing turns it off with one
    /// line.</summary>
    internal static class PartWarnings
    {
        public const string HarmonyId = "KSP1PartMod.PartWarnings";

        private static Func<string, bool> _isOn;
        private static FieldInfo _rows;
        private static ConstructorInfo _rowConstructor;
        private static PropertyInfo _rowKey, _rowEnglish;
        private static readonly HashSet<string> Unknown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static int _flagged, _decorative, _failures;
        private static bool _summaryLogged;

        public static bool TryApply(Harmony harmony, AnimationSettings settings)
        {
            if (settings == null || !settings.Ksp1MissingWarnings) return false;
            try
            {
                var add = AccessTools.Method(typeof(Ksp1PartLocalizationBuilder), "AddPart", new[] { typeof(Ksp1ConfigNode), typeof(string) });
                _rows = AccessTools.Field(typeof(Ksp1PartLocalizationBuilder), "_rows");
                var rowType = _rows?.FieldType.IsGenericType == true ? _rows.FieldType.GetGenericArguments()[0] : null;
                _rowKey = rowType == null ? null : AccessTools.Property(rowType, "Key");
                _rowEnglish = rowType == null ? null : AccessTools.Property(rowType, "English");
                _rowConstructor = rowType == null ? null : AccessTools.Constructor(rowType, new[] { typeof(string), typeof(string) });
                if (add == null || _rows == null || _rowKey == null || _rowEnglish == null || _rowConstructor == null)
                {
                    KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] warnings: a member of Redux's part localization was not found, missing-feature warnings off");
                    return false;
                }
                _isOn = SwitchesOf(settings);
                harmony.Patch(add, postfix: new HarmonyMethod(typeof(PartWarnings), nameof(AfterAddPart)));
                KSP1PartModPlugin.Log?.LogInfo("[KSP1PartMod] warnings: armed");
                return true;
            }
            catch (Exception e)
            {
                KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] warnings: not armed: " + e.Message);
                return false;
            }
        }

        /// <summary>Each table switch read from the settings. Animation features also need <c>enabled</c>.</summary>
        internal static Func<string, bool> SwitchesOf(AnimationSettings s) => name =>
        {
            switch (name)
            {
                case FeatureTable.Switches.Animations: return s.Enabled;
                case FeatureTable.Switches.Plugins: return s.Enabled && s.PluginModules;
                case FeatureTable.Switches.Science: return s.Ksp1Science;
                case FeatureTable.Switches.Crossfeed: return s.Ksp1CrossfeedToggle;
                case FeatureTable.Switches.Heatshields: return s.Ksp1Heatshields;
                case FeatureTable.Switches.Converters: return s.Ksp1Converters;
                case FeatureTable.Switches.Drills: return s.Ksp1Drills;
                case FeatureTable.Switches.SurveyScanners: return s.Ksp1SurveyScanners;
                case FeatureTable.Switches.ResourceScanners: return s.Ksp1ResourceScanners;
                case FeatureTable.Switches.Radiators: return s.Ksp1Radiators;
                case FeatureTable.Switches.Wheels: return s.Ksp1Wheels;
                case FeatureTable.Switches.ProceduralFairings: return s.Ksp1ProceduralFairings;
                case FeatureTable.Switches.SafFairings: return s.Ksp1SafFairings;
                case FeatureTable.Switches.Clamps: return s.Ksp1LaunchClamps;
                case FeatureTable.Switches.Structural: return s.Enabled && s.Ksp1StructuralNodes;
                case FeatureTable.Switches.Servos: return s.Enabled && s.Ksp1Servos;
                case FeatureTable.Switches.BdbDecouplers: return s.Ksp1BdbDecouplers;
                default: return true;
            }
        };

        private static void AfterAddPart(object __instance, Ksp1ConfigNode partNode, string partName)
        {
            if (partNode == null || partName == null || _failures > 3) return;
            try
            {
                var names = partNode.GetNodes("MODULE").Select(m => m.GetValue("name")).ToList();
                var warning = PartWarning.Of(names, _isOn, partNode.GetNodes("RESOURCE").Any());
                foreach (var u in warning.Unknown) Unknown.Add(u);
                if (!warning.Flagged) return;
                if (!(_rows.GetValue(__instance) is IList rows)) return;
                Rewrite(rows, "Parts/Title/" + partName, warning.Title);
                Rewrite(rows, "Parts/Description/" + partName, warning.Description);
                _flagged++;
                if (warning.Decorative) _decorative++;
            }
            catch (Exception e)
            {
                if (_failures++ == 0) KSP1PartModPlugin.Log?.LogWarning($"[KSP1PartMod] warnings: {partName}: {e.Message}");
            }
        }

        /// <summary>The last row with this key (the one AddPart just added) gets its text replaced.</summary>
        private static void Rewrite(IList rows, string key, Func<string, string> change)
        {
            for (var i = rows.Count - 1; i >= 0; i--)
            {
                var row = rows[i];
                if ((string)_rowKey.GetValue(row) != key) continue;
                rows[i] = _rowConstructor.Invoke(new object[] { key, change((string)_rowEnglish.GetValue(row)) });
                return;
            }
        }

        /// <summary>One line after the import, once.</summary>
        public static void LogImportSummaryOnce()
        {
            if (_summaryLogged || _isOn == null) return;
            _summaryLogged = true;
            KSP1PartModPlugin.Log?.LogInfo(
                $"[KSP1PartMod] warnings: {_flagged} part(s) marked, {_decorative} of them decorative; unlisted module(s), never shown: " +
                (Unknown.Count == 0 ? "none" : string.Join(", ", Unknown.OrderBy(u => u, StringComparer.OrdinalIgnoreCase))));
        }
    }
}
