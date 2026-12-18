using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Entity;

namespace NexusForever.Network.World.Message.Model.Shared
{
    public class InitialPosition : IWritable
    {
        public uint UnitId { get; set; }
        public SpellEffectTargetFlags TargetFlags { get; set; }
        public Position Position { get; set; } = new Position();
        public float Yaw { get; set; }
        public uint RelativeToUnitId { get; set; }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(UnitId);
            writer.Write(TargetFlags);
            Position.Write(writer);
            writer.Write(Yaw);
            writer.Write(RelativeToUnitId);
        }
    }
}
