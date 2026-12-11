using KSP1PartMod.Animation.Cfg;

namespace KSP1PartMod.Animation.Runtime
{
    /// <summary>The exact log lines of the visual robotics feature, 0.20.0.</summary>
    public static class ServoLines
    {
        public static string Resolved(string part, ServoMotion motion, string transform, bool found, int nodesFound, int nodes, float target) =>
            $"[KSP1PartMod] anim: {part} servo '{transform}' ({motion}): {(found ? "found" : "not found in the model")}, " +
            $"{nodesFound} of {nodes} attach node(s) found, target {target.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}";

        public static string Locked(string part, string transform, bool locked) =>
            locked
                ? $"[KSP1PartMod] anim: {part} servo '{transform}' locked at rest: a part is attached to its moving side (KSP2 cannot move it)"
                : $"[KSP1PartMod] anim: {part} servo '{transform}' unlocked";
    }
}
