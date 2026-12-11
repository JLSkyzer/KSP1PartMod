using System.Collections.Generic;
using System.IO;
using System.Linq;
using KSP1PartMod.Animation.Behaviours;
using KSP1PartMod.Animation.Cfg;
using KSP1PartMod.Animation.Runtime;
using NUnit.Framework;

namespace KSP1PartMod.Tests.Animation.Cfg
{
    /// <summary>Visual robotics (0.20.0): the parser, the motion and lock rules, the planner wiring and a census of the installed
    /// cfg files. The cfg texts are written here, in the shape of the stock Breaking Ground parts.</summary>
    public class ServoTests
    {
        private static IReadOnlyList<IKsp1Node> Mods(params string[] modules) =>
            CfgText.Parse(string.Concat(modules)).GetNodes("MODULE").ToList();

        private static string Module(string name, string body) => "MODULE\n{\nname = " + name + "\n" + body + "\n}\n";

        private static string HingeModule(string extra = "") =>
            Module("ModuleRoboticServoHinge", "servoTransformName = TopJoint\nservoAttachNodes = top\nmainAxis = X\n" +
                   "softMinMaxAngles = -90, 90\nhardMinMaxLimits = -90, 90\ntraverseVelocityLimits = 1, 180\ntargetAngle = 0\n" + extra);

        private static AnimEntryDef Parse(string module) => ServoParser.Parse(Mods(module)[0], 2, 0);

        [Test] public void Hinge_GoesToTheSoftMaximum_AtTheModsSpeed()
        {
            var e = Parse(HingeModule());
            Assert.AreEqual(EntryKind.Servo, e.Kind);
            Assert.AreEqual(ServoMotion.Hinge, e.Motion);
            Assert.AreEqual(90f, e.DeployedPosition);
            Assert.AreEqual(ServoParser.AngleSpeed, e.Rate);
            CollectionAssert.AreEqual(new[] { "TopJoint" }, e.TransformNames);
            CollectionAssert.AreEqual(new[] { "top" }, e.TargetNames);
            CollectionAssert.AreEqual(new[] { 1f, 0f, 0f }, e.AxisScales);
            Assert.AreEqual("servo:TopJoint:0", e.Key);
        }

        [Test] public void Hinge_TargetAngleWins_AndNegativeOnlyLimitsAreUsed()
        {
            var target = Parse(Module("ModuleRoboticServoHinge", "servoTransformName = T\nsoftMinMaxAngles = 0, 180\ntargetAngle = 90"));
            Assert.AreEqual(90f, target.DeployedPosition);
            var negative = Parse(Module("ModuleRoboticServoHinge", "servoTransformName = T\nsoftMinMaxAngles = -180, 0\ntraverseVelocityLimits = 1, 10"));
            Assert.AreEqual(-180f, negative.DeployedPosition);
            Assert.AreEqual(10f, negative.Rate, "capped by the cfg's maximum");
            CollectionAssert.AreEqual(new[] { 1f, 0f, 0f }, negative.AxisScales, "a hinge without mainAxis turns about X");
        }

        [Test] public void Piston_SlidesToTheSoftExtension()
        {
            var e = Parse(Module("ModuleRoboticServoPiston", "servoTransformName = TopJoint\nmainAxis = Y\nsoftMinMaxExtension = 0, 1.6\ntraverseVelocityLimits = 0.05, 5"));
            Assert.AreEqual(ServoMotion.Piston, e.Motion);
            Assert.AreEqual(1.6f, e.DeployedPosition);
            Assert.AreEqual(ServoParser.LinearSpeed, e.Rate);
        }

        [Test] public void Rotor_IsCappedSoThatItReadsAsSpinning()
        {
            var e = Parse(Module("ModuleRoboticServoRotor", "servoTransformName = TopJoint\nmainAxis = Y\nrpmLimit = 460"));
            Assert.AreEqual(ServoMotion.Rotor, e.Motion);
            Assert.AreEqual(ServoParser.MaxVisualRpm, e.DeployedPosition);
            Assert.AreEqual("Start rotor", ControlLabels.Button(e, false));
            Assert.AreEqual("Stop rotor", ControlLabels.Button(e, true));
        }

        [Test] public void NowhereToGoOrNoTransform_NoEntry()
        {
            Assert.IsNull(Parse(Module("ModuleRoboticServoHinge", "servoTransformName = T\nsoftMinMaxAngles = 0, 0")));
            Assert.IsNull(Parse(Module("ModuleRoboticServoHinge", "softMinMaxAngles = 0, 90")));
            Assert.IsNull(Parse(Module("ModuleRoboticController", "x = 1")));
        }

        // ---- machine ----

        [Test] public void Machine_MovesAtItsSpeed_AndStopsAtTheTarget()
        {
            var m = new ServoMachine(Parse(HingeModule()));
            Assert.IsTrue(m.Set(true));
            m.Tick(1f, false, true);
            Assert.AreEqual(30f, m.Position);
            m.Tick(10f, false, true);
            Assert.AreEqual(90f, m.Position);
            Assert.IsFalse(m.Tick(1f, false, true), "there already");
            m.Set(false);
            m.Tick(10f, false, true);
            Assert.AreEqual(0f, m.Position);
        }

        [Test] public void Machine_CarryingAPart_StaysAtRest_AndRefusesToStart()
        {
            var m = new ServoMachine(Parse(HingeModule()));
            m.Set(true);
            m.Tick(10f, false, true);
            Assert.IsTrue(m.Tick(0.1f, true, true), "back to rest at once");
            Assert.AreEqual(0f, m.Position);
            Assert.IsTrue(m.Locked);
            m.Set(false);
            Assert.IsFalse(m.Set(true), "refused while locked");
            Assert.IsFalse(m.On);
        }

        [Test] public void Machine_ClosedB9Gate_RestsToo()
        {
            var m = new ServoMachine(Parse(HingeModule()));
            m.Set(true);
            m.Tick(10f, false, false);
            Assert.AreEqual(0f, m.Position);
        }

        [Test] public void Machine_Rotor_TurnsWhileOn()
        {
            var m = new ServoMachine(Parse(Module("ModuleRoboticServoRotor", "servoTransformName = T\nrpmLimit = 60")));
            m.Tick(1f, false, true);
            Assert.AreEqual(0f, m.Position);
            m.Set(true);
            m.Tick(0.25f, false, true);
            Assert.AreEqual(90f, m.Position, 1e-3f, "60 rpm is 360 degrees per second");
        }

        [Test] public void Machine_SavedOn_IsShownThereWithoutAMove()
        {
            var def = Parse(HingeModule());
            var m = new ServoMachine(def);
            m.Set(true);
            var saved = new Dictionary<string, float>();
            m.Save(saved);
            var again = new ServoMachine(def);
            again.Load(saved);
            Assert.IsTrue(again.On);
            Assert.AreEqual(90f, again.Position);
            Assert.IsFalse(again.Changed);
        }

        // ---- planner and controls ----

        private static PartAnimationPlan Plan(IReadOnlyList<IKsp1Node> mods, bool servos = true) =>
            OwnershipPlanner.Plan(mods, false, new HashSet<string>(), false, false, null, true, true, servos: servos);

        [Test] public void Planner_AddsTheServo_OnlyWhenSwitchedOn()
        {
            Assert.AreEqual(1, Plan(Mods(HingeModule())).Entries.Count(e => e.Kind == EntryKind.Servo));
            Assert.AreEqual(0, Plan(Mods(HingeModule()), servos: false).Entries.Count(e => e.Kind == EntryKind.Servo));
        }

        [Test] public void Controls_ButtonAndActionGroup()
        {
            Assert.IsTrue(ControlLabels.HasButton(EntryKind.Servo));
            Assert.IsTrue(ControlLabels.HasAction(EntryKind.Servo));
            Assert.IsTrue(RuntimeKinds.HasBinder(EntryKind.Servo));
        }

        // ---- census of the installed game ----

        [Test] public void Census_InstalledCfg_EveryServoParses()
        {
            var files = InstalledKsp1.AllCfg().Where(f => File.ReadAllText(f).Contains("ModuleRobotic")).ToArray();
            if (files.Length == 0) Assert.Ignore("no KSP1 cfg files installed");
            var counts = new Dictionary<ServoMotion, int>();
            var none = new List<string>();
            foreach (var f in files)
                // PART:NEEDS[...] nodes too (the Bluedog_DB Skylab trusses).
                foreach (var part in CfgText.Parse(File.ReadAllText(f)).AllNodes.Where(n => n.Name.StartsWith("PART")))
                {
                    var mods = part.GetNodes("MODULE").ToList();
                    for (var i = 0; i < mods.Count; i++)
                    {
                        if (!ServoParser.Handles(mods[i])) continue;
                        var e = ServoParser.Parse(mods[i], i, 0);
                        if (e == null) { none.Add(part.GetValue("name")); continue; }
                        counts[e.Motion] = counts.TryGetValue(e.Motion, out var n) ? n + 1 : 1;
                    }
                }
            TestContext.WriteLine("servo census: " + string.Join(", ", counts.Select(p => p.Value + " " + p.Key)) + "; without an entry: " + string.Join(",", none));
            CollectionAssert.IsEmpty(none);
            Assert.AreEqual(28, counts.Values.Sum(), "Breaking Ground and Bluedog_DB servos (2026-12-11)");
        }
    }
}
