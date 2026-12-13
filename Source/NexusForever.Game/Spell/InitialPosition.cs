using System.Numerics;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.World.Entity;
using NetworkInitialPosition = NexusForever.Network.World.Message.Model.Shared.InitialPosition;

namespace NexusForever.Game.Spell
{
    public class InitialPosition : IInitialPosition
    {
        public uint Guid { get; private set; }
        public SpellEffectTargetFlags TargetFlags { get; private set; }
        public Vector3 Position { get; private set; }
        public float Yaw { get; private set; }
        public uint RelativeToGuid { get; private set; }

        public void Initialise(ISpellTarget spellTarget)
        {
            Guid           = spellTarget.Entity.Guid;
            TargetFlags    = spellTarget.Flags;
            Position       = spellTarget.Entity.Position;
            Yaw            = spellTarget.Entity.Rotation.X;
            RelativeToGuid = spellTarget.Entity.PlatformGuid ?? 0;
        }

        public NetworkInitialPosition Build()
        {
            return new NetworkInitialPosition
            {
                UnitId           = Guid,
                TargetFlags      = TargetFlags,
                Position         = new Position(Position),
                Yaw              = Yaw,
                RelativeToUnitId = RelativeToGuid
            };
        }
    }
}
