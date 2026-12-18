using NexusForever.Network.Message;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Network.World.Message.Model.Spell
{
    // After a client initialises a spell cast, the server confirms the cast with this message.
    // Not used when spell casts are initiated by other sources.
    // Used by CastMethod: 5

    [Message(GameMessageOpcode.ServerSpellConfirmCast)] 
    public class ServerSpellConfirmCast : IWritable
    {
        public uint ClientSpellCastUniqueId { get; set; }
        public uint CastingId { get; set; }
        public uint PrimaryTargetId { get; set; }
        public Position Position { get; set; } = new Position();
        public float Yaw { get; set; }

        public List<InitialPosition> InitialPositionData { get; set; } = new List<InitialPosition>();
        public List<TelegraphPosition> TelegraphPositionData { get; set; } = new List<TelegraphPosition>();

        public void Write(GamePacketWriter writer)
        {
            writer.Write(ClientSpellCastUniqueId);
            writer.Write(CastingId);
            writer.Write(PrimaryTargetId);
            Position.Write(writer);
            writer.Write(Yaw);

            writer.Write(InitialPositionData.Count, 8u);
            InitialPositionData.ForEach(u => u.Write(writer));

            writer.Write(TelegraphPositionData.Count, 8u);
            TelegraphPositionData.ForEach(u => u.Write(writer));
        }
    }
}