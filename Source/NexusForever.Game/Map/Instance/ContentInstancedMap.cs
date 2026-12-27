using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Group;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Matching;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Static.Map.Lock;
using NexusForever.Game.Static.Matching;
using NexusForever.Game.Static.Setting;
using NexusForever.Shared;

namespace NexusForever.Game.Map.Instance
{
    public class ContentInstancedMap<T> : InstancedMap<T> where T : class, IContentMapInstance
    {
        #region Dependency Injection;

        private readonly IMapLockManager mapLockManager;
        private readonly IMatchManager matchManager;
        private readonly IFactory<T> instanceFactory;
        private readonly IGroupManager groupManager;
        private readonly IMatchingDataManager matchingDataManager;

        public ContentInstancedMap(
            ILogger<ContentInstancedMap<T>> log,
            IMapLockManager mapLockManager,
            IMatchManager matchManager,
            IFactory<T> instanceFactory,
            IGroupManager groupManager,
            IMatchingDataManager matchingDataManager)
            : base(log)
        {
            this.mapLockManager      = mapLockManager;
            this.matchManager        = matchManager;
            this.instanceFactory     = instanceFactory;
            this.groupManager        = groupManager;
            this.matchingDataManager = matchingDataManager;
        }

        #endregion

        protected override IMapLock GetMapLock(IPlayer player)
        {
            IMatch match = matchManager.GetMatchCharacter(player.Identity).Match;
            if (match != null)
            {
                IMapLock matchMapLock = mapLockManager.GetMatchLock(match.Guid, Entry.Id);
                return matchMapLock ?? mapLockManager.CreateMatchLock(match);
            }

            IGroup group = groupManager.GetGroup(player.Identity);
            if (group != null)
            {
                IMapLock groupMapLock = mapLockManager.GetGroupLock(group.Id, Entry.Id);
                if (groupMapLock == null)
                {
                    (WorldDifficulty difficulty, byte? primeLevel) = GetDifficulty();
                    groupMapLock = mapLockManager.CreateGroupLock(group, Entry.Id, difficulty, primeLevel, null);
                }

                return groupMapLock;
            }

            IMapLock soloMapLock = mapLockManager.GetSoloLock(player.Identity, Entry.Id);
            if (soloMapLock == null)
            {
                (WorldDifficulty difficulty, byte? primeLevel) = GetDifficulty();
                soloMapLock = mapLockManager.CreateSoloLock(player.Identity, Entry.Id, difficulty, primeLevel, null);
            }

            return soloMapLock;
        }

        protected override T CreateInstance(IPlayer player, IMapLock mapLock)
        {
            T instance = instanceFactory.Resolve();
            instance.Initialise(Entry, mapLock);

            // it is possible for a content map lock to not be a match lock
            // this could occur if a player or party enters a map via the instance portal
            if (mapLock.Type == MapLockType.Match)
            {
                IMatch match = matchManager.GetMatchCharacter(player.Identity).Match;
                if (match != null)
                    instance.SetMatch(match);
            }

            if (mapLock is IContentMapLock contentMapLock)
            {
                instance.SetDifficulty(contentMapLock.Difficulty);
                
                if (contentMapLock.PrimeLevel != null)
                    instance.SetPrimeLevel(contentMapLock.PrimeLevel.Value);

                if (contentMapLock.ScalingLevel != null)
                    instance.SetScalingLevel(contentMapLock.ScalingLevel.Value);
            }

            return instance;
        }

        private (WorldDifficulty Difficulty, byte? PrimeLevel) GetDifficulty()
        {
            // ideaily this shouldn't be needed but currently map locks aren't stored so this could happen after a server restart
            // this will return the lowest available difficulty and prime level so a character isn't stuck creating an instance
            WorldDifficultyFlags difficultyFlags = GetDifficultyFlags();

            WorldDifficulty difficulty = difficultyFlags == WorldDifficultyFlags.Veteran
                ? WorldDifficulty.Veteran
                : WorldDifficulty.Normal;

            byte? primeLevel = difficulty == WorldDifficulty.Veteran && Entry.PrimeLevelMax > 0 ? 0 : null;
            return (difficulty, primeLevel);
        }

        private WorldDifficultyFlags GetDifficultyFlags()
        {
            WorldDifficultyFlags difficulty = WorldDifficultyFlags.None;
            foreach (IMatchingMap matchingMap in matchingDataManager.GetMatchingMapsForWorld(Entry.Id))
            {
                difficulty |= (matchingMap.GameTypeEntry.MatchingGameTypeEnumFlags & MatchingGameTypeFlags.Veteran) != 0
                    ? WorldDifficultyFlags.Veteran
                    : WorldDifficultyFlags.Normal;
            }

            return difficulty == WorldDifficultyFlags.None
                ? WorldDifficultyFlags.Normal
                : difficulty;
        }
    }
}
