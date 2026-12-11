using System;
using System.Collections.Generic;
using System.Linq;
using KSP.Modules;
using KSP.Sim.Definitions;
using KSP1PartMod.Animation.Cfg;
using KSP1PartMod.Game.Animation;
using KSP1PartMod.Native;
using Redux.Ksp1Import.Config;
using Redux.Ksp1Import.Modules;

namespace KSP1PartMod.Game
{
    /// <summary>Bluedog_DB decouplers → KSP2's <c>Module_Decouple</c> (<c>ksp1_bdb_decouplers</c>, 0.22.0,
    /// <see cref="BdbDecouplerMapping"/>), with the module's <c>ejectionForce</c>. Any failure leaves the part as Redux imports it.</summary>
    internal sealed class BdbDecouplerImporter : IKsp1PartModuleImporter
    {
        public static List<string> MissingMembers() => LaunchClampImporter.MissingMembers();

        public bool TryImport(Ksp1ConfigNode moduleNode, Ksp1PartImportContext context, out SerializedPartModule serializedModule)
        {
            serializedModule = default;
            var part = context?.PartName ?? "?";
            var added = -1;
            var name = moduleNode?.GetValue("name")?.Trim();
            try
            {
                if (context == null || moduleNode == null) return false;
                var module = new Ksp1NodeAdapter(moduleNode);
                IReadOnlyList<IKsp1Node> partModules = context.PartNode != null ? Ksp1NodeAdapter.Modules(context.PartNode) : new List<IKsp1Node> { module };
                var chosen = BdbDecouplerMapping.Chosen(partModules);
                if (chosen == null || !BdbDecouplerMapping.IsChosen(module, chosen) || context.ModuleData.Any(d => d is Data_Decouple))
                {
                    NativeModules.Note(part, name + ": not imported (the part has another decoupler)");
                    return false;
                }
                var ids = context.PartData?.attachNodes?.Select(n => n.nodeID).ToList() ?? new List<string>();
                var data = new Data_Decouple
                {
                    isOmniDecoupler = BdbDecouplerMapping.IsAnchored(name),
                    IsStageable = true,
                    explosiveNodeID = BdbDecouplerMapping.Node(BdbDecouplerMapping.Requested(module), ids),
                };
                moduleNode.TryGetFloat("ejectionForce", out data.ejectionForce, data.ejectionForce);
                added = context.ModuleData.Count;
                serializedModule = NativeModules.CreateSerialized(typeof(Module_Decouple), data, context);
                NativeModules.Record.AddConversion(part, BdbDecouplerMapping.NativeModule + " (BDB)");
                added = -1;
                return true;
            }
            catch (Exception e)
            {
                if (added >= 0 && context != null)
                    while (context.ModuleData.Count > added) context.ModuleData.RemoveAt(context.ModuleData.Count - 1);
                serializedModule = default;
                NativeModules.ImporterFailed(part, name, e);
                return false;
            }
        }

        /// <summary>The <c>native: BDB decouplers:</c> line of the session.</summary>
        internal static string Summary() =>
            NativeLines.BdbDecouplerSummary(NativeModules.Record.PartsWith(BdbDecouplerMapping.NativeModule + " (BDB)"));
    }
}
