using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Taxi;

namespace NexusForever.GameTable.Model
{
    public class TaxiNodeEntry
    {
        public uint Id;
        public uint LocalizedTextId;
        public TaxiNodeType TaxiNodeTypeEnum;
        public TaxiNodeFlags Flags;
        public FlightPathType FlightPathTypeEnum;
        public TaxiNodeFaction TaxiNodeFactionEnum;
        public uint WorldLocation2Id;
        public uint ContentTier;
        public uint AutoUnlockLevel;
        public uint RecommendedMinLevel;
        public uint RecommendedMaxLevel;
    }
}
