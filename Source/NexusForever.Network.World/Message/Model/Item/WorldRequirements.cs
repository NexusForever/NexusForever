using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model.Item
{
    public class WorldRequirements : IWritable
    {
        public byte ItemLevel { get; set; }
        public byte Unused1 { get; set; }
        public byte Unknown { get; set; } // might be ItemQualityId
        public byte Unused2 { get; set; }

        public void Write(GamePacketWriter writer)
        {
            uint reqData = ItemLevel | ((uint)Unused1 << 8) | ((uint)Unknown << 16) | ((uint)Unused2 << 24);
            writer.Write(reqData);
        }
    }
}
