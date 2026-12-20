using NexusForever.Game.Static.Matching;

namespace NexusForever.GameTable.Model
{
    public class MatchingGameMapEntry
    {
        public uint Id;
        public MatchingGameTypeFlags MatchingGameMapEnumFlags;
        public uint LocalizedTextIdName;
        public uint LocalizedTextIdDescription;
        public uint MatchingGameTypeId;
        public uint WorldId;
        public uint RecommendedItemLevel;
        public uint AchievementCategoryId;
        public uint PrerequisiteId;
    }
}
