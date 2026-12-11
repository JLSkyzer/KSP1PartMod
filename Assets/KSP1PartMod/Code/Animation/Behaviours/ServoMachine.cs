using System;
using System.Collections.Generic;
using KSP1PartMod.Animation.Cfg;

namespace KSP1PartMod.Animation.Behaviours
{
    /// <summary>The state of one servo entry (0.20.0): switched on or off by the player, and where the moving transform is. A part
    /// attached to the moving side locks it at rest: KSP2 cannot move the parts a servo carries, so a moved servo would leave them
    /// floating. Saved under <c>&lt;key&gt;.on</c>. No allocation after construction.</summary>
    public sealed class ServoMachine : IEntryMachine
    {
        private readonly string _kOn;
        private readonly bool _rotor;
        private readonly float _target, _speed;

        public ServoMachine(AnimEntryDef def)
        {
            _kOn = def.Key + ".on";
            _rotor = def.Motion == ServoMotion.Rotor;
            _target = def.DeployedPosition;
            _speed = def.Rate;
        }

        public bool On { get; private set; }

        /// <summary>A part is attached to the moving side: the servo stays at rest.</summary>
        public bool Locked { get; private set; }

        /// <summary>The angle in degrees (hinge, rotation, rotor) or the extension in metres (piston), from the rest pose.</summary>
        public float Position { get; private set; }

        public bool Changed { get; private set; }

        public void Load(IReadOnlyDictionary<string, float> saved)
        {
            if (Machine.TryRead(saved, _kOn, out var v)) On = Machine.Bool(v);
            Position = _rotor || !On ? 0 : _target; // a loaded servo is shown where it was, without a move
            Changed = false;
        }

        public void Save(IDictionary<string, float> into)
        {
            into[_kOn] = Machine.Of(On);
            Changed = false;
        }

        /// <summary>True when the switch changed. Refused while locked.</summary>
        public bool Set(bool on)
        {
            if (On == on || (on && Locked)) return false;
            On = on;
            Changed = true;
            return true;
        }

        /// <summary>One frame. <paramref name="carries"/>: a part is attached to the moving side; <paramref name="active"/>: the
        /// entry's B9 gate is open. Returns true when <see cref="Position"/> changed.</summary>
        public bool Tick(float dt, bool carries, bool active)
        {
            Locked = carries || !active;
            var before = Position;
            if (Locked) Position = 0;
            else if (_rotor)
            {
                if (On) Position = (Position + _target * 6f * Math.Max(0, dt)) % 360f; // rpm -> degrees per second
            }
            else
            {
                var goal = On ? _target : 0;
                var step = _speed * Math.Max(0, dt);
                Position = Math.Abs(goal - Position) <= step ? goal : Position + Math.Sign(goal - Position) * step;
            }
            return Position != before;
        }
    }
}
