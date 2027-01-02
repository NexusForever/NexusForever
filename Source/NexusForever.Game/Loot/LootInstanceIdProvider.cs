using NexusForever.Game.Abstract.Loot;

namespace NexusForever.Game.Loot
{
    public class LootInstanceIdProvider : ILootInstanceIdProvider
    {
        // the client creates a unit for each dropped item, the id must not be in use by an entity
        private uint id = 0x80000000u;

        public uint GetId()
        {
            return id++;
        }
    }
}
