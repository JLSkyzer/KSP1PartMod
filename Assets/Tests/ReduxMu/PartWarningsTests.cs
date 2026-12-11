using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using KSP1PartMod.Animation.Cfg;
using KSP1PartMod.Animation.Settings;
using KSP1PartMod.Game;
using KSP1PartMod.Native.Warnings;
using KSP1PartMod.Tests.Animation;
using NUnit.Framework;
using Redux.Ksp1Import;
using Redux.Ksp1Import.Config;

namespace KSP1PartMod.Tests.ReduxMu
{
    /// <summary>Missing-feature warnings (0.21.0): the table, the text, Redux's real localization builder with our patch, and a census of
    /// the installed modules.</summary>
    public class PartWarningsTests
    {
        [TearDown] public void Disarm() => new Harmony(PartWarnings.HarmonyId).UnpatchAll(PartWarnings.HarmonyId);

        private static PartWarning Of(params string[] modules) => PartWarning.Of(modules, _ => true);

        [Test] public void NothingMissing_NoWarning()
        {
            var w = Of("ModuleEnginesFX", "ModuleCargoPart", "ModuleColorChanger", "ModuleScienceExperiment");
            Assert.IsFalse(w.Flagged);
            Assert.AreEqual("Title", w.Title("Title"));
            Assert.AreEqual("Text", w.Description("Text"));
        }

        [Test] public void MissingFunction_IsMarkedAndListedOnce()
        {
            var w = Of("ModuleCommand", "ModuleScienceLab", "ModuleScienceConverter");
            Assert.IsTrue(w.Flagged);
            Assert.IsFalse(w.Decorative, "the part still has a command module");
            CollectionAssert.AreEqual(new[] { "Laboratoire de recherche" }, w.Lines);
            Assert.AreEqual("Title (!)", w.Title("Title"));
            Assert.AreEqual("<color=#FF5A5A>Non reproduit : Laboratoire de recherche.</color> Old text", w.Description("Old text"));
        }

        [Test] public void OnlyMissingFunctions_IsDecorative()
        {
            var w = Of("ModuleCargoPart", "ModuleScienceLab");
            Assert.IsTrue(w.Decorative);
            StringAssert.StartsWith("<color=#FF5A5A>Pièce décorative, non reproduit : ", w.Description(""));
        }

        [Test] public void ATankWithMissingExtras_IsNotDecorative()
        {
            var w = PartWarning.Of(new[] { "ModuleResourceDrain" }, _ => true, hasResources: true);
            Assert.IsTrue(w.Flagged);
            Assert.IsFalse(w.Decorative, "its resources work");
        }

        [Test] public void SwitchOff_OursBecomesMissing()
        {
            var w = PartWarning.Of(new[] { "LaunchClamp" }, s => s != FeatureTable.Switches.Clamps);
            Assert.IsTrue(w.Flagged);
            Assert.IsTrue(w.Decorative);
            CollectionAssert.AreEqual(new[] { "Pince de lancement" }, w.Lines);
        }

        [Test] public void Servo_IsPartial_SaidButNotDecorative()
        {
            var w = Of("ModuleRoboticServoHinge");
            Assert.IsTrue(w.Flagged);
            Assert.IsFalse(w.Decorative);
        }

        [Test] public void ManyLines_AreCut()
        {
            var w = Of("ModuleScienceLab", "ModuleEnviroSensor", "KerbalSeat", "ModuleGrappleNode", "CModuleStrut", "CModuleFuelLine");
            StringAssert.Contains("et 2 autre(s)", w.Description(""));
        }

        [Test] public void UnknownModule_IsCountedNotShown()
        {
            var w = Of("ModuleSomethingNew");
            Assert.IsFalse(w.Flagged);
            CollectionAssert.AreEqual(new[] { "ModuleSomethingNew" }, w.Unknown);
        }

        private static Ksp1ConfigNode Part(string body) =>
            Ksp1ConfigNode.Parse("PART\n{\nname = warnPart\ntitle = Lab\ndescription = A lab.\n" + body + "}\n").GetNodes("PART").First();

        [Test] public void RealBuilder_GetsTheMarkedRows()
        {
            Assert.IsTrue(PartWarnings.TryApply(new Harmony(PartWarnings.HarmonyId), AnimationSettings.Parse("{}", out _)));
            var builder = new Ksp1PartLocalizationBuilder(new Ksp1LocalizationCatalog());
            builder.AddPart(Part("MODULE\n{\nname = ModuleScienceLab\n}\n"), "warnPart");
            var csv = builder.BuildCsv();
            StringAssert.Contains("Lab (!)", csv);
            StringAssert.Contains("<color=#FF5A5A>Pièce décorative, non reproduit : Laboratoire de recherche.</color> A lab.", csv);
        }

        [Test] public void SwitchOff_NotArmed() =>
            Assert.IsFalse(PartWarnings.TryApply(new Harmony(PartWarnings.HarmonyId), AnimationSettings.Parse("{\"ksp1_missing_warnings\": false}", out _)));

        [Test] public void Census_InstalledCfg_EveryModuleIsListed()
        {
            var unknown = new SortedSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var files = InstalledKsp1.AllCfg().ToArray();
            if (files.Length == 0) Assert.Ignore("no KSP1 cfg files installed");
            var parts = 0;
            var flagged = 0;
            var decorative = new List<string>();
            foreach (var f in files)
                foreach (var part in CfgText.Parse(File.ReadAllText(f)).AllNodes.Where(n => n.Name.StartsWith("PART")))
                {
                    var w = PartWarning.Of(part.GetNodes("MODULE").Select(m => m.GetValue("name")), _ => true,
                        part.AllNodes.Any(n => n.Name == "RESOURCE"));
                    parts++;
                    if (w.Flagged) flagged++;
                    if (w.Decorative) decorative.Add(part.GetValue("name"));
                    foreach (var u in w.Unknown) unknown.Add(u);
                }
            TestContext.WriteLine($"warning census: {flagged} of {parts} part(s) flagged, {decorative.Count} decorative: {string.Join(" ", decorative)}; unlisted: {string.Join(", ", unknown)}");
            CollectionAssert.IsEmpty(unknown, "every installed module has a row in FeatureTable");
        }
    }
}
