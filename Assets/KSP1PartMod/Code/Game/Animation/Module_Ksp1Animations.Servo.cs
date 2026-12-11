using System;
using KSP.OAB;
using KSP.Sim;
using KSP.Sim.Definitions;
using KSP.Sim.impl;
using KSP1PartMod.Animation.Behaviours;
using KSP1PartMod.Animation.Cfg;
using KSP1PartMod.Animation.Runtime;
using KSP1PartMod.Animation.Tracks;
using KSP1PartMod.Game.Audit;
using UnityEngine;

namespace KSP1PartMod.Game.Animation
{
    /// <summary>Visual robotics (0.20.0): the KSP1 servo's moving transform turns, slides or spins when the player toggles it, from the
    /// pose of the model. A part attached to the moving side locks it at rest (<see cref="ServoMachine"/>): KSP2 cannot move
    /// attached parts. Visual only: the transform's local rotation or position, no joint, no resource, no force.</summary>
    public partial class Module_Ksp1Animations
    {
        /// <summary>For <see cref="NodeWatch"/>: the VAB part and the flight model.</summary>
        internal IObjectAssemblyPart EditorPart => OABPart;
        internal PartComponent FlightModel => part != null ? part.Model : null;

        private sealed class ServoRuntime
        {
            public readonly ServoMachine Machine;
            public readonly NodeWatch Nodes;
            /// <summary>Null when the servo transform was not found: the entry does nothing.</summary>
            public Transform Moving;
            public Quaternion RestRotation;
            public Vector3 RestPosition;
            public bool LastLocked;

            public ServoRuntime(AnimEntryDef def)
            {
                Machine = new ServoMachine(def);
                Nodes = new NodeWatch(def.TargetNames);
            }
        }

        private void ResolveServos()
        {
            foreach (var e in _entries)
            {
                if (e.ServoRt == null || e.Disabled) continue;
                try
                {
                    ResolveServo(e);
                }
                catch (Exception ex)
                {
                    Disable(e, ex);
                }
            }
        }

        private void ResolveServo(Entry e)
        {
            var def = e.Def;
            var rt = e.ServoRt;
            var inEditor = PartBackingMode == PartBackingModes.OAB;
            var name = def.TransformNames != null && def.TransformNames.Length > 0 ? def.TransformNames[0] : "";
            rt.Moving = FirstNamed(name);
            if (rt.Moving != null)
            {
                rt.RestRotation = rt.Moving.localRotation;
                rt.RestPosition = rt.Moving.localPosition;
            }
            var found = rt.Nodes.Found(this, inEditor);
            if (LoggedPluginLine.First(_name + "|" + def.Key + "|" + PartBackingMode + "|servo", TrackCache.Generation))
                KSP1PartModPlugin.Log?.LogInfo(ServoLines.Resolved(_name, def.Motion, name, rt.Moving != null, found, rt.Nodes.Count, def.DeployedPosition));
            if (rt.Moving != null) AuditProbe.Note("servo_kept");
            else AuditProbe.Note("servo_missing");
            // A loaded "on" servo is shown at once, unless something is attached to it.
            StepServo(e, 0f, inEditor);
        }

        /// <summary>One frame of a servo entry, active or not. Allocation-free.</summary>
        private void StepServo(Entry e, float dt, bool inEditor)
        {
            var rt = e.ServoRt;
            if (rt?.Moving == null) return;
            var machine = rt.Machine;
            var moved = machine.Tick(dt, rt.Nodes.AnyAttached(this, inEditor), !Inactive(e));
            if (machine.Locked != rt.LastLocked)
            {
                rt.LastLocked = machine.Locked;
                if (LoggedPluginLine.First(_name + "|" + e.Def.Key + "|" + PartBackingMode + "|servolock|" + machine.Locked, TrackCache.Generation))
                    KSP1PartModPlugin.Log?.LogInfo(ServoLines.Locked(_name, e.Def.TransformNames[0], machine.Locked));
                moved = true;
            }
            if (!moved && dt > 0) return;
            Pose(rt, e.Def, machine.Position);
        }

        private static void Pose(ServoRuntime rt, AnimEntryDef def, float position)
        {
            var axis = new Vector3(def.AxisScales[0], def.AxisScales[1], def.AxisScales[2]);
            var t = rt.Moving;
            if (def.Motion == ServoMotion.Piston)
            {
                // Metres along the servo's axis, whatever the model's scale.
                var parent = t.parent;
                var local = rt.RestRotation * axis;
                var offset = parent != null ? parent.InverseTransformVector(parent.TransformDirection(local).normalized * position) : local * position;
                t.localPosition = rt.RestPosition + offset;
            }
            else t.localRotation = rt.RestRotation * Quaternion.AngleAxis(position, axis);
        }
    }
}
