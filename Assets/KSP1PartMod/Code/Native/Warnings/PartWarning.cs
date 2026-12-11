using System;
using System.Collections.Generic;
using System.Linq;

namespace KSP1PartMod.Native.Warnings
{
    /// <summary>The red warning of one KSP1 part (0.21.0): what its modules do not reproduce, from <see cref="FeatureTable"/> and the
    /// switches that are on. Pure.
    /// <list type="bullet">
    /// <item>a part with nothing missing or partial gets nothing;</item>
    /// <item>missing lines are listed once each, in the module order, at most <see cref="MaxLines"/>;</item>
    /// <item>a part with a missing function, no working one at all (no Redux or enabled mod module) and no resource of its own (a tank
    /// works without modules) is called decorative;</item>
    /// <item>the title gets <see cref="TitleMarker"/>, the description the coloured block.</item>
    /// </list></summary>
    public sealed class PartWarning
    {
        public const int MaxLines = 4;
        public const string TitleMarker = " (!)";
        public const string Colour = "#FF5A5A";

        public IReadOnlyList<string> Lines { get; private set; }
        public bool Decorative { get; private set; }
        /// <summary>The module names the table does not know (counted for the log, never shown).</summary>
        public IReadOnlyList<string> Unknown { get; private set; }
        public bool Flagged => Lines.Count > 0;

        public static PartWarning Of(IEnumerable<string> modules, Func<string, bool> isOn, bool hasResources = false)
        {
            var lines = new List<string>();
            var unknown = new List<string>();
            var works = false;
            var missing = false;
            foreach (var module in modules ?? new string[0])
            {
                var e = FeatureTable.Of(module);
                var on = e.Switch == null || isOn == null || isOn(e.Switch);
                switch (e.Support)
                {
                    case Support.Redux:
                        works = true;
                        break;
                    case Support.Ours:
                        if (on) works = true;
                        else { missing = true; Add(lines, e.Label); }
                        break;
                    case Support.Partial:
                        if (on) { works = true; Add(lines, e.Label); }
                        else { missing = true; Add(lines, e.Label); }
                        break;
                    case Support.Missing:
                        missing = true;
                        Add(lines, e.Label);
                        break;
                    case Support.Unknown:
                        if (!string.IsNullOrWhiteSpace(module)) unknown.Add(module.Trim());
                        break;
                }
            }
            return new PartWarning { Lines = lines, Decorative = missing && !works && !hasResources, Unknown = unknown };
        }

        private static void Add(List<string> lines, string label)
        {
            if (!string.IsNullOrEmpty(label) && !lines.Contains(label)) lines.Add(label);
        }

        public string Title(string title) => Flagged ? title + TitleMarker : title;

        public string Description(string description)
        {
            if (!Flagged) return description;
            var shown = Lines.Take(MaxLines).ToList();
            var more = Lines.Count - shown.Count;
            var text = (Decorative ? "Pièce décorative, non reproduit : " : "Non reproduit : ")
                       + string.Join(" ; ", shown) + (more > 0 ? " ; et " + more + " autre(s)" : "") + ".";
            var block = "<color=" + Colour + ">" + text + "</color>";
            return string.IsNullOrWhiteSpace(description) ? block : block + " " + description;
        }
    }
}
