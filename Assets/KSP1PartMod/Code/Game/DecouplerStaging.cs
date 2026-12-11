using System;
using System.Linq;
using HarmonyLib;
using KSP.OAB;
using KSP.Sim;
using KSP.Sim.Definitions;
using KSP1PartMod.Animation.Settings;
using KSP1PartMod.Game.Animation;
using KSP1PartMod.Native;
using Redux.Ksp1Import;
using Redux.Ksp1Import.Config;

namespace KSP1PartMod.Game
{
    /// <summary>The stage type and staging icon of the parts we turn into decouplers (0.22.0): Redux's
    /// <c>Ksp1PartTranslator.InferStageType</c> only looks for the stock decoupler names, so a Bluedog_DB decoupler or a KSP1 launch
    /// clamp had none. Postfixes that fill an empty answer, nothing else.</summary>
    internal static class DecouplerStaging
    {
        public const string HarmonyId = "KSP1PartMod.DecouplerStaging";
        public const string RadialIcon = "Staging-ICO-Radial.png";

        private static bool _decouplers, _clamps;

        public static bool TryApply(Harmony harmony, AnimationSettings settings)
        {
            if (settings == null) return false;
            _decouplers = settings.Ksp1BdbDecouplers;
            _clamps = settings.Ksp1LaunchClamps;
            if (!_decouplers && !_clamps) return false;
            try
            {
                var stage = AccessTools.Method(typeof(Ksp1PartTranslator), "InferStageType", new[] { typeof(Ksp1ConfigNode) });
                var icon = AccessTools.Method(typeof(Ksp1PartTranslator), "InferStagingIconAssetAddress", new[] { typeof(Ksp1ConfigNode) });
                if (stage == null || stage.ReturnType != typeof(AssemblyPartStageType) || icon == null || icon.ReturnType != typeof(string))
                {
                    KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] native: decoupler staging: Redux's stage inference was not found, left as is");
                    return false;
                }
                harmony.Patch(stage, postfix: new HarmonyMethod(typeof(DecouplerStaging), nameof(AfterStageType)));
                harmony.Patch(icon, postfix: new HarmonyMethod(typeof(DecouplerStaging), nameof(AfterIcon)));
                return true;
            }
            catch (Exception e)
            {
                KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] native: decoupler staging not armed: " + e.Message);
                return false;
            }
        }

        /// <summary>The module name that makes this part one of our decouplers, or null.</summary>
        internal static string Ours(Ksp1ConfigNode partNode, bool decouplers, bool clamps)
        {
            if (partNode == null) return null;
            var modules = Ksp1NodeAdapter.Modules(partNode);
            if (decouplers)
            {
                var chosen = BdbDecouplerMapping.Chosen(modules);
                if (chosen != null) return chosen.GetValue("name")?.Trim();
            }
            if (clamps && modules.Any(m => LaunchClampMapping.Ksp1Module.Equals(m.GetValue("name")?.Trim(), StringComparison.OrdinalIgnoreCase)))
                return LaunchClampMapping.Ksp1Module;
            return null;
        }

        private static void AfterStageType(Ksp1ConfigNode partNode, ref AssemblyPartStageType __result)
        {
            try
            {
                if (__result == AssemblyPartStageType.None && Ours(partNode, _decouplers, _clamps) != null)
                    __result = AssemblyPartStageType.DecouplerVertical;
            }
            catch (Exception e)
            {
                KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] native: decoupler stage type: " + e.Message);
            }
        }

        private static void AfterIcon(Ksp1ConfigNode partNode, ref string __result)
        {
            try
            {
                if (!string.IsNullOrEmpty(__result)) return;
                var ours = Ours(partNode, _decouplers, _clamps);
                if (ours != null && BdbDecouplerMapping.IsAnchored(ours)) __result = RadialIcon;
            }
            catch (Exception e)
            {
                KSP1PartModPlugin.Log?.LogWarning("[KSP1PartMod] native: decoupler staging icon: " + e.Message);
            }
        }
    }
}
