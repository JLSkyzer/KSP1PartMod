using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using KSP.Modules;
using KSP.OAB;
using KSP.Sim;
using KSP.Sim.Definitions;
using KSP1PartMod.Animation.Cfg;
using KSP1PartMod.Animation.Settings;
using KSP1PartMod.Game;
using KSP1PartMod.Native;
using KSP1PartMod.Tests.Animation;
using NUnit.Framework;
using Redux.Ksp1Import;
using Redux.Ksp1Import.Config;
using Redux.Ksp1Import.Modules;

namespace KSP1PartMod.Tests.ReduxMu
{
    /// <summary>Bluedog_DB decouplers (0.22.0): the choice of module and node, Redux's real registry and stage inference with our
    /// patches, and a census of the installed parts.</summary>
    public class BdbDecouplerTests
    {
        [SetUp] public void Clean() => Disarm();

        [TearDown] public void Disarm()
        {
            new Harmony(NativeModules.HarmonyId).UnpatchAll(NativeModules.HarmonyId);
            new Harmony(DecouplerStaging.HarmonyId).UnpatchAll(DecouplerStaging.HarmonyId);
            NativeModules.Reset();
        }

        private static string Module(string name, string body = "") => "MODULE\n{\nname = " + name + "\n" + body + "\n}\n";

        private static Ksp1ConfigNode Part(string modules) =>
            Ksp1ConfigNode.Parse("PART\n{\nname = bdbPart\n" + modules + "}\n").GetNodes("PART").First();

        private static IReadOnlyList<IKsp1Node> Mods(params string[] modules) =>
            CfgText.Parse(string.Concat(modules)).GetNodes("MODULE").ToList();

        private static string Radial(string node) => Module(BdbDecouplerMapping.Anchored, "ejectionForce = 400\nexplosiveNodeID = " + node);

        [Test] public void TwoModules_TheSurfaceOneIsKept()
        {
            var modules = Mods(Radial("srm_decoupler_node"), Radial("srf"));
            var chosen = BdbDecouplerMapping.Chosen(modules);
            Assert.AreEqual("srf", BdbDecouplerMapping.Requested(chosen));
            Assert.IsFalse(BdbDecouplerMapping.IsChosen(modules[0], chosen));
            Assert.IsTrue(BdbDecouplerMapping.IsChosen(modules[1], chosen));
        }

        [Test] public void AStockDecoupler_LeavesThePartToRedux() =>
            Assert.IsNull(BdbDecouplerMapping.Chosen(Mods(Module("ModuleDecouple"), Module(BdbDecouplerMapping.AfterBurn, "explosiveNodeID = top"))));

        [Test] public void Node_MatchedAsReduxDoes()
        {
            var ids = new[] { "top", "srfAttach" };
            Assert.AreEqual("srfAttach", BdbDecouplerMapping.Node("srf", ids));
            Assert.AreEqual("top", BdbDecouplerMapping.Node("top", ids));
            Assert.AreEqual("srfAttach", BdbDecouplerMapping.Node("nowhere", ids));
        }

        private static Ksp1PartImportContext Context(Ksp1ConfigNode part, params string[] nodes) =>
            new Ksp1PartImportContext("bdbPart", new Ksp1ImportReport())
            {
                PartNode = part,
                PartData = new PartData { attachNodes = nodes.Select(n => new AttachNodeDefinition { nodeID = n }).ToList() },
            };

        [Test] public void RealRegistry_BuildsOneRadialDecoupler_OnTheSurfaceNode()
        {
            Assert.IsTrue(NativeModules.TryApply(new Harmony(NativeModules.HarmonyId), AnimationSettings.Parse("{}", out _)));
            var registry = new Ksp1PartModuleImporterRegistry();
            var part = Part(Radial("srm_decoupler_node") + Radial("srf"));
            var context = Context(part, "srm_decoupler_node", "srfAttach");
            var modules = part.GetNodes("MODULE").ToList();

            Assert.IsFalse(registry.TryImport(modules[0], context, out _), "the node decoupler is not the one kept");
            Assert.IsTrue(registry.TryImport(modules[1], context, out var module));

            Assert.AreEqual(typeof(Module_Decouple), module.BehaviourType);
            var data = context.ModuleData.OfType<Data_Decouple>().Single();
            Assert.IsTrue(data.isOmniDecoupler);
            Assert.IsTrue(data.IsStageable);
            Assert.AreEqual(400f, data.ejectionForce);
            Assert.AreEqual("srfAttach", data.explosiveNodeID);
        }

        [Test] public void ReduxStageInference_GetsADecouplerStageAndARadialIcon()
        {
            var stage = AccessTools.Method(typeof(Ksp1PartTranslator), "InferStageType", new[] { typeof(Ksp1ConfigNode) });
            var icon = AccessTools.Method(typeof(Ksp1PartTranslator), "InferStagingIconAssetAddress", new[] { typeof(Ksp1ConfigNode) });
            var radial = Part(Radial("srf"));
            Assert.AreEqual(AssemblyPartStageType.None, stage.Invoke(null, new object[] { radial }), "Redux alone does not know it");

            Assert.IsTrue(DecouplerStaging.TryApply(new Harmony(DecouplerStaging.HarmonyId), AnimationSettings.Parse("{}", out _)));

            Assert.AreEqual(AssemblyPartStageType.DecouplerVertical, stage.Invoke(null, new object[] { radial }));
            Assert.AreEqual(DecouplerStaging.RadialIcon, icon.Invoke(null, new object[] { radial }));
            Assert.AreEqual(AssemblyPartStageType.DecouplerVertical, stage.Invoke(null, new object[] { Part(Module(LaunchClampMapping.Ksp1Module)) }));
            Assert.AreEqual(AssemblyPartStageType.None, stage.Invoke(null, new object[] { Part(Module("ModuleCommand")) }));
        }

        [Test] public void Census_InstalledCfg_EveryBdbOnlyDecouplerIsChosen()
        {
            var files = InstalledKsp1.AllCfg().Where(f => BdbDecouplerMapping.Modules.Any(m => File.ReadAllText(f).Contains(m))).ToArray();
            if (files.Length == 0) Assert.Ignore("no KSP1 cfg files installed");
            var ours = new List<string>();
            foreach (var f in files)
                foreach (var part in CfgText.Parse(File.ReadAllText(f)).AllNodes.Where(n => n.Name.StartsWith("PART")))
                    if (BdbDecouplerMapping.Chosen(part.GetNodes("MODULE").ToList()) != null) ours.Add(part.GetValue("name"));
            TestContext.WriteLine($"bdb decoupler census: {ours.Count} part(s): {string.Join(" ", ours)}");
            CollectionAssert.Contains(ours, "bluedog_RadialDecoupler_Medium");
            CollectionAssert.Contains(ours, "bluedog_GeminiB_AdapterModule");
            Assert.AreEqual(8, ours.Count, "6 radial decouplers, the S-IVB ullage motor and the Gemini B adapter (2026-12-11)");
        }
    }
}
