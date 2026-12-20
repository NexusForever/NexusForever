using NexusForever.Game.Static.Setting;
using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model.Instance
{
    [Message(GameMessageOpcode.ClientSetInstanceSettings)]
    public class ClientSetInstanceSettings : IReadable
    {
        public uint InstancePortalUnitId { get; private set; }
        public WorldDifficulty Difficulty { get; private set; }
        public byte PrimeLevel { get; private set; }
        public InstanceParameterFlags Parameters { get; private set; }

        public void Read(GamePacketReader reader)
        {
            InstancePortalUnitId = reader.ReadUInt();
            Difficulty           = reader.ReadEnum<WorldDifficulty>(2u);
            PrimeLevel           = reader.ReadByte();
            Parameters           = reader.ReadEnum<InstanceParameterFlags>(11u);
        }
    }
}
