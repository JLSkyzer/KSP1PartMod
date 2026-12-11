using System;
using System.Collections.Generic;
using System.Linq;
using KSP1PartMod.Animation.Cfg;

namespace KSP1PartMod.Native
{
    /// <summary>Bluedog_DB's own decoupler modules read as KSP2's <c>Module_Decouple</c> (0.22.0). Redux only knows the stock names
    /// (<c>IsDecouplerModuleName</c>), so a part whose only decoupler is one of these never separated: six radial decouplers, the
    /// S-IVB ullage motor and the Gemini B adapter. The automatic release after a burn is not reproduced: the part is released by
    /// staging or its button. Pure: no Unity, game or Redux type.
    /// <list type="bullet">
    /// <item>a part that also has a stock decoupler module gets nothing (Redux imports that one; KSP2 has one per part);</item>
    /// <item>with several of these modules, the one on the surface node (<c>srf</c>) is kept, else the first: a radial decoupler
    /// releases itself from the core, with what it carries;</item>
    /// <item>the node id is matched as Redux matches it (exact, then prefix), else the surface node, else the first node.</item>
    /// </list></summary>
    public static class BdbDecouplerMapping
    {
        public const string Anchored = "ModuleAnchoredDecouplerBdb";
        public const string AfterBurn = "ModuleBdbDecoupleAfterBurn";
        public const string AnchoredAfterBurn = "ModuleBdbAnchoredDecoupleAfterBurn";
        public const string NativeModule = "Module_Decouple";
        public const string SurfaceNode = "srfAttach";

        public static readonly IReadOnlyList<string> Modules = new[] { Anchored, AfterBurn, AnchoredAfterBurn };

        private static readonly string[] Stock =
            { "ModuleDecouple", "ModuleAnchoredDecoupler", "ModuleTundraDecoupler", "ModuleAnimatedDecoupler", "ModuleAnimatedAnchoredDecoupler" };

        public static bool IsBdbDecoupler(string name) => name != null && Modules.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

        public static bool IsStockDecoupler(string name) => name != null && Stock.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

        /// <summary>The radial kinds (omni decoupler, radial staging icon).</summary>
        public static bool IsAnchored(string name) =>
            Anchored.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase) || AnchoredAfterBurn.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>The module of the part that becomes its decoupler, or null: none of ours, or a stock one is there.</summary>
        public static IKsp1Node Chosen(IEnumerable<IKsp1Node> partModules)
        {
            var modules = (partModules ?? new IKsp1Node[0]).Where(m => m != null).ToList();
            if (modules.Any(m => IsStockDecoupler(m.GetValue("name")))) return null;
            var ours = modules.Where(m => IsBdbDecoupler(m.GetValue("name"))).ToList();
            return ours.FirstOrDefault(m => IsSurface(m.GetValue("explosiveNodeID"))) ?? ours.FirstOrDefault();
        }

        private static bool IsSurface(string node) => node?.Trim().StartsWith("srf", StringComparison.OrdinalIgnoreCase) == true;

        /// <summary>True when the module is the chosen one (same name and same requested node).</summary>
        public static bool IsChosen(IKsp1Node module, IKsp1Node chosen) =>
            module != null && chosen != null
            && string.Equals(module.GetValue("name")?.Trim(), chosen.GetValue("name")?.Trim(), StringComparison.OrdinalIgnoreCase)
            && string.Equals(Requested(module), Requested(chosen), StringComparison.OrdinalIgnoreCase);

        /// <summary>The module's <c>explosiveNodeID</c>, KSP1's default <c>top</c> (<c>srf</c> for the radial kinds).</summary>
        public static string Requested(IKsp1Node module)
        {
            var raw = module?.GetValue("explosiveNodeID")?.Trim();
            if (!string.IsNullOrEmpty(raw)) return raw;
            return IsAnchored(module?.GetValue("name")) ? "srf" : "top";
        }

        /// <summary>The part's node id for the requested one.</summary>
        public static string Node(string requested, IReadOnlyList<string> ids)
        {
            var list = (ids ?? new string[0]).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            if (list.Count == 0) return requested;
            return list.FirstOrDefault(n => n.Equals(requested, StringComparison.OrdinalIgnoreCase))
                   ?? list.FirstOrDefault(n => n.StartsWith(requested, StringComparison.OrdinalIgnoreCase))
                   ?? list.FirstOrDefault(n => n.Equals(SurfaceNode, StringComparison.OrdinalIgnoreCase))
                   ?? list[0];
        }
    }
}
