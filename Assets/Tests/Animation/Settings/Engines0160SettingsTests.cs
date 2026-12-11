using System.IO;
using KSP1PartMod.Animation.Settings;
using NUnit.Framework;
using UnityEngine;

namespace KSP1PartMod.Tests.Animation.Settings
{
    /// <summary>The engine, size and rescale keys of 0.16.0.</summary>
    public class Engines0160SettingsTests
    {
        private static readonly string ShippedPath =
            Path.Combine(Application.dataPath, "KSP1PartMod", "Copied", "animations.json");

        private static readonly string[] Keys = { "sep_procedural_engines", "ksp1_engine_modes_fallback", "ksp1_size_from_nodes", "ksp1_default_rescale", "ksp1_legacy_node_scale",
            "ksp1_model_position_rescale", "wheel_radius_rescale", "fast_texture_lookup", "ksp1_structural_nodes", "ksp1_antenna_gating", "ksp1_launch_clamps", "ksp1_servos", "ksp1_missing_warnings", "ksp1_bdb_decouplers" };

        private static bool[] Values(AnimationSettings s) => new[] { s.SepProceduralEngines, s.Ksp1EngineModesFallback, s.Ksp1SizeFromNodes, s.Ksp1DefaultRescale, s.Ksp1LegacyNodeScale,
            s.Ksp1ModelPositionRescale, s.WheelRadiusRescale, s.FastTextureLookup, s.Ksp1StructuralNodes, s.Ksp1AntennaGating, s.Ksp1LaunchClamps, s.Ksp1Servos, s.Ksp1MissingWarnings, s.Ksp1BdbDecouplers };

        private static void AssertDefaults(AnimationSettings s)
        {
            var v = Values(s);
            for (var i = 0; i < Keys.Length; i++) Assert.IsTrue(v[i], Keys[i]);
        }

        [Test] public void Defaults() => AssertDefaults(AnimationSettings.Defaults);

        [Test] public void OldFileWithoutTheKeys_Defaults()
        {
            var s = AnimationSettings.Parse("{\"enabled\": false, \"perf_counter\": true}", out var e);
            Assert.IsNull(e);
            AssertDefaults(s);
            Assert.IsFalse(s.Enabled, "the older keys are read as before");
        }

        [Test] public void EachKey_ReadAlone()
        {
            for (var i = 0; i < Keys.Length; i++)
            {
                var s = AnimationSettings.Parse("{\"" + Keys[i] + "\": false}", out var e);
                Assert.IsNull(e, Keys[i]);
                var v = Values(s);
                for (var j = 0; j < Keys.Length; j++) Assert.AreEqual(i != j, v[j], Keys[i] + " -> " + Keys[j]);
            }
        }

        [Test] public void WrongTypes_KeepTheDefault()
        {
            var s = AnimationSettings.Parse("{\"sep_procedural_engines\": 0, \"ksp1_engine_modes_fallback\": \"no\", \"ksp1_size_from_nodes\": null, \"ksp1_default_rescale\": 1, \"ksp1_legacy_node_scale\": \"x\", \"ksp1_model_position_rescale\": [], \"wheel_radius_rescale\": {}, \"fast_texture_lookup\": 7, \"ksp1_structural_nodes\": 3, \"ksp1_antenna_gating\": 4, \"ksp1_launch_clamps\": 5, \"ksp1_servos\": 6, \"ksp1_missing_warnings\": 7, \"ksp1_bdb_decouplers\": 8}", out var e);
            AssertDefaults(s);
            foreach (var key in Keys) StringAssert.Contains(key, e);
        }

        [Test] public void ShippedFile_DefaultsAndDocumented()
        {
            var text = File.ReadAllText(ShippedPath);
            var s = AnimationSettings.Parse(text, out var e);
            Assert.IsNull(e);
            AssertDefaults(s);
            var note = text.Substring(0, text.IndexOf("\"enabled\"", System.StringComparison.Ordinal));
            foreach (var key in Keys)
            {
                StringAssert.Contains(key + ":", note, "documented in _note");
                StringAssert.Contains("\"" + key + "\":", text, "present in the file");
            }
        }
    }
}
