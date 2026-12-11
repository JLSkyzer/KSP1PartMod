using KSP.OAB;
using KSP.Sim;
using KSP.Sim.Definitions;

namespace KSP1PartMod.Game.Animation
{
    /// <summary>Which of a list of attach nodes carry a part (structure roots 0.17.0, servos 0.20.0): VAB
    /// <c>OABPart.FindNodeWithTag(name).ConnectedPart</c>, flight <c>part.Model.TryGetAttachment(name).AttachedPart</c>. Nodes are
    /// looked up once and again while missing or destroyed. Allocation-free once found.</summary>
    internal sealed class NodeWatch
    {
        private readonly string[] _names;
        private readonly IObjectAssemblyPartNode[] _oab;
        private readonly AttachNodeData[] _flight;

        public NodeWatch(string[] names)
        {
            _names = names ?? new string[0];
            _oab = new IObjectAssemblyPartNode[_names.Length];
            _flight = new AttachNodeData[_names.Length];
        }

        public int Count => _names.Length;

        /// <summary>How many of the nodes exist on this part.</summary>
        public int Found(Module_Ksp1Animations module, bool inEditor)
        {
            var found = 0;
            for (var i = 0; i < _names.Length; i++)
                if (Find(module, i, inEditor)) found++;
            return found;
        }

        /// <summary>True when a part is attached to at least one of the nodes.</summary>
        public bool AnyAttached(Module_Ksp1Animations module, bool inEditor)
        {
            for (var i = 0; i < _names.Length; i++)
            {
                if (!Find(module, i, inEditor)) continue;
                if (inEditor ? _oab[i].ConnectedPart != null : _flight[i].AttachedPart != null) return true;
            }
            return false;
        }

        private bool Find(Module_Ksp1Animations module, int i, bool inEditor)
        {
            if (inEditor)
            {
                var node = _oab[i];
                if (node == null || node is UnityEngine.Object o && o == null)
                    node = _oab[i] = module.EditorPart?.FindNodeWithTag(_names[i]);
                return node != null;
            }
            if (_flight[i] != null) return true;
            var model = module.FlightModel;
            if (model != null && model.TryGetAttachment(_names[i], out var data)) _flight[i] = data;
            return _flight[i] != null;
        }
    }
}
