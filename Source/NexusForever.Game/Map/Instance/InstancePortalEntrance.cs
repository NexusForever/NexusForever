using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Matching;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Matching;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Map.Instance
{
    public class InstancePortalEntrance : InstancePortal, IInstancePortalEntrance
    {
        public WorldEntry WorldEntry { get; private set; }
        public InstanceParameterFlags Parameters { get; private set; }
        public IMapEntrance MapEntrance { get; private set; }

        private List<IMatchingMap> matchingMaps;

        #region Dependency Injection

        private readonly IMatchingDataManager matchingDataManager;
        private readonly IPrerequisiteManager prerequisiteManager;

        public InstancePortalEntrance(
            IMatchingDataManager matchingDataManager,
            IPrerequisiteManager prerequisiteManager)
        {
            this.matchingDataManager = matchingDataManager;
            this.prerequisiteManager = prerequisiteManager;
        }

        #endregion

        /// <summary>
        /// Initialise instance portal entrance supplied with <see cref="GameTable.Model.WorldEntry"/>.
        /// </summary>
        public void Initialise(WorldEntry entry)
        {
            WorldEntry  = entry;
            MapEntrance = matchingDataManager.GetMapEntrance(WorldEntry.Id, 0);

            if (WorldEntry.PrimeLevelMax > 0)
                Parameters |= InstanceParameterFlags.HasPrimeLevels;

            matchingMaps = matchingDataManager.GetMatchingMapsForWorld(WorldEntry.Id).ToList();
        }

        /// <summary>
        /// Return <see cref="WorldDifficultyFlags"/> the <see cref="IPlayer"/> can use at this instance portal entrance.
        /// </summary>
        public WorldDifficultyFlags GetDifficulty(IPlayer player)
        {
            // retail might have been different but this allows for any instances that can be queued through the content finder to also be entered from the instance portal
            // for instances that can't be queued through the content finder default to normal
            // this could potentally change in the future to an explicit list for each instance portal but for the time being this works
            if (matchingMaps.Count == 0)
                return WorldDifficultyFlags.Normal;

            WorldDifficultyFlags difficulty = WorldDifficultyFlags.None;
            foreach (IMatchingMap matchingMap in matchingMaps)
            {
                if (player.Level < matchingMap.GameTypeEntry.MinLevel
                    || player.Level > matchingMap.GameTypeEntry.MaxLevel)
                    continue;

                if (matchingMap.GameMapEntry.PrerequisiteId != 0
                    && !prerequisiteManager.Meets(player, matchingMap.GameMapEntry.PrerequisiteId))
                    continue;

                if ((matchingMap.GameTypeEntry.MatchingGameTypeEnumFlags & MatchingGameTypeFlags.Veteran) != 0)
                    difficulty |= WorldDifficultyFlags.Veteran;
                else
                    difficulty |= WorldDifficultyFlags.Normal;
            }

            return difficulty;
        }

        public byte GetMaxPrimeLevel(IPlayer player)
        {
            // TODO: placeholder... determine unlocked Prime levels from player and group progression.
            return 0;
        }

        /// <summary>
        /// Return if prime is allowed to be used at this instance portal entrance.
        /// </summary>
        public bool IsPrimeAllowed(byte level)
        {
            // retail server also seems to send PrimeAllowed when an instance has no prime levels...
            return (Parameters & InstanceParameterFlags.HasPrimeLevels) == 0 || level >= 50;
        }
    }
}
