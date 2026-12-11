using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KSP1PartMod.Animation.Cfg
{
    /// <summary>Reads the KSP1 robotic servo modules (Breaking Ground, and Bluedog_DB hinges and slider) into a
    /// <see cref="EntryKind.Servo"/> entry (0.20.0, visual robotics): the moving transform, the axis, the position the toggle goes
    /// to, the speed and the attach nodes the moving part carries. KSP2 and Redux have no servo: each vessel is one rigidbody, so a
    /// servo cannot carry parts. Nothing is read from the game.
    /// <list type="bullet">
    /// <item>hinge and rotation servo: the toggle goes from 0 to <c>targetAngle</c> when it is not 0, else to the soft (else hard)
    /// limit that is not 0;</item>
    /// <item>piston: from 0 to <c>targetExtension</c> when set, else the soft (else hard) maximum, in metres;</item>
    /// <item>rotor: spins at <c>rpmLimit</c>, capped at <see cref="MaxVisualRpm"/> so that it reads as spinning;</item>
    /// <item>speeds are the mod's choice (<see cref="AngleSpeed"/>, <see cref="LinearSpeed"/>), capped by the cfg's
    /// <c>traverseVelocityLimits</c> maximum.</item>
    /// </list></summary>
    public static class ServoParser
    {
        public const string Hinge = "ModuleRoboticServoHinge";
        public const string Rotation = "ModuleRoboticRotationServo";
        public const string Piston = "ModuleRoboticServoPiston";
        public const string Rotor = "ModuleRoboticServoRotor";

        public const float AngleSpeed = 30f;
        public const float LinearSpeed = 0.3f;
        public const float MaxVisualRpm = 120f;

        public static bool Handles(IKsp1Node module) => MotionOf(module) != null;

        private static ServoMotion? MotionOf(IKsp1Node module)
        {
            var name = module?.GetValue("name")?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            if (name.Equals(Hinge, StringComparison.OrdinalIgnoreCase)) return ServoMotion.Hinge;
            if (name.Equals(Rotation, StringComparison.OrdinalIgnoreCase)) return ServoMotion.Rotation;
            if (name.Equals(Piston, StringComparison.OrdinalIgnoreCase)) return ServoMotion.Piston;
            if (name.Equals(Rotor, StringComparison.OrdinalIgnoreCase)) return ServoMotion.Rotor;
            return null;
        }

        /// <summary>The servo entry, or null for another module, without a <c>servoTransformName</c>, or with nowhere to go.</summary>
        public static AnimEntryDef Parse(IKsp1Node module, int moduleIndex, int ordinal)
        {
            var motion = MotionOf(module);
            if (motion == null) return null;
            var transform = module.GetValue("servoTransformName")?.Trim();
            if (string.IsNullOrEmpty(transform)) return null;
            float target, speed;
            var velocity = Pair(module.GetValue("traverseVelocityLimits"));
            var max = velocity != null && velocity.Value.max > 0 ? velocity.Value.max : float.MaxValue;
            switch (motion.Value)
            {
                case ServoMotion.Piston:
                    var ext = Number(module.GetValue("targetExtension"));
                    target = ext.HasValue && ext.Value != 0 ? ext.Value : Reach(module, "softMinMaxExtension");
                    speed = Math.Min(LinearSpeed, max);
                    break;
                case ServoMotion.Rotor:
                    var rpm = Number(module.GetValue("rpmLimit"));
                    target = Math.Min(rpm.HasValue && rpm.Value > 0 ? rpm.Value : MaxVisualRpm, MaxVisualRpm);
                    speed = 0;
                    break;
                default:
                    var angle = Number(module.GetValue("targetAngle"));
                    target = angle.HasValue && angle.Value != 0 ? angle.Value : Reach(module, "softMinMaxAngles");
                    speed = Math.Min(AngleSpeed, max);
                    break;
            }
            if (target == 0) return null;
            var nodes = StructureParser.Split(module.GetValue("servoAttachNodes"));
            var label = motion == ServoMotion.Rotor ? "rotor" : motion == ServoMotion.Piston ? "piston" : motion == ServoMotion.Hinge ? "hinge" : "servo";
            var e = new AnimEntryDef
            {
                Kind = EntryKind.Servo,
                ModuleIndex = moduleIndex,
                TransformNames = new[] { transform },
                TargetNames = nodes,
                Motion = motion.Value,
                AxisScales = Axis(module.GetValue("mainAxis"), motion.Value),
                DeployedPosition = target,
                Rate = speed,
                StartLabel = motion == ServoMotion.Rotor ? "Start rotor" : "Move " + label,
                EndLabel = motion == ServoMotion.Rotor ? "Stop rotor" : "Reset " + label,
                ActionLabel = "Toggle " + label,
            };
            EntryParser.SetKey(e, ordinal);
            return e;
        }

        /// <summary>The unit vector of <c>mainAxis</c> (X, Y or Z, in the servo transform's own frame); missing: X for a hinge, Y for
        /// the others (the stock cfgs without it are hinges).</summary>
        public static float[] Axis(string value, ServoMotion motion)
        {
            switch (value?.Trim().ToUpperInvariant())
            {
                case "X": return new[] { 1f, 0f, 0f };
                case "Y": return new[] { 0f, 1f, 0f };
                case "Z": return new[] { 0f, 0f, 1f };
                default: return motion == ServoMotion.Hinge ? new[] { 1f, 0f, 0f } : new[] { 0f, 1f, 0f };
            }
        }

        /// <summary>The soft limit (else the hard one) that is not 0: the maximum first.</summary>
        private static float Reach(IKsp1Node module, string softKey)
        {
            var limits = Pair(module.GetValue(softKey)) ?? Pair(module.GetValue("hardMinMaxLimits"));
            if (limits == null) return 0;
            return limits.Value.max != 0 ? limits.Value.max : limits.Value.min;
        }

        private static (float min, float max)? Pair(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var parts = raw.Split(',').Select(p => Number(p)).ToArray();
            return parts.Length >= 2 && parts[0].HasValue && parts[1].HasValue ? (parts[0].Value, parts[1].Value) : ((float, float)?)null;
        }

        private static float? Number(string raw) =>
            float.TryParse(raw?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && !float.IsNaN(v) && !float.IsInfinity(v)
                ? v : (float?)null;
    }
}
