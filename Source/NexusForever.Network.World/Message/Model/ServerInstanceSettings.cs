using NexusForever.Game.Static.Setting;
using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model
{
    [Message(GameMessageOpcode.ServerInstanceSettings)]
    public class ServerInstanceSettings : IWritable
    {
        public WorldDifficulty Difficulty { get; set; }
        public uint PrimeLevel { get; set; }
        public WorldSettingFlags Flags { get; set; }
        public uint ClientEntitySendUpdateInterval { get; set; }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Difficulty, 2u);
            writer.Write(PrimeLevel);
            writer.Write(Flags, 8u);
            writer.Write(ClientEntitySendUpdateInterval);
        }
    }
}
