using System.Collections.Concurrent;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Group;
using NexusForever.Game.Abstract.Housing;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Static.Map.Lock;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.Setting;
using NexusForever.Shared;

namespace NexusForever.Game.Map.Lock
{
    // legacy singleton still required for guild operations which don't use dependency injection yet...
    public class MapLockManager : Singleton<IMapLockManager>, IMapLockManager
    {
        private readonly ConcurrentDictionary<Identity, IMapLockCollection> soloLocks = [];
        private readonly ConcurrentDictionary<ulong, IMapLockCollection> groupLocks = [];
        private readonly ConcurrentDictionary<Guid, IMapLockCollection> matchLocks = [];
        private readonly ConcurrentDictionary<Identity, IResidenceMapLock> residenceLocks = [];
        private readonly ConcurrentDictionary<Faction, ITutorialMapLock> tutorialLocks = [];

        #region Dependency Injection

        private readonly IFactoryInterface<IMapLock> mapLockFactory;
        private readonly IFactory<IMapLockCollection> mapLockCollectionFactory;

        public MapLockManager(
            IFactoryInterface<IMapLock> mapLockFactory,
            IFactory<IMapLockCollection> mapLockCollectionFactory)
        {
            this.mapLockFactory           = mapLockFactory;
            this.mapLockCollectionFactory = mapLockCollectionFactory;
        }

        #endregion

        public void Initialise()
        {
            // TODO: load locks from database
        }

        /// <summary>
        /// Create a new solo <see cref="IMapLock"/> for supplied character id and world id.
        /// </summary>
        public IContentMapLock CreateSoloLock(Identity identity, uint worldId, WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel)
        {
            IContentMapLock mapLock = CreateLock<IContentMapLock>(MapLockType.Solo, worldId);
            mapLock.Initialise(difficulty, primeLevel, scalingLevel);

            mapLock.AddCharacer(identity);

            if (!soloLocks.TryGetValue(identity, out IMapLockCollection mapLockCollection))
            {
                mapLockCollection = mapLockCollectionFactory.Resolve();
                soloLocks[identity] = mapLockCollection;
            }

            mapLockCollection.AddMapLock(mapLock);
            return mapLock;
        }

        /// <summary>
        /// Create a new group <see cref="IMapLock"/> for supplied group id and world id.
        /// </summary>
        public IContentMapLock CreateGroupLock(IGroup group, uint worldId, WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel)
        {
            IContentMapLock mapLock = CreateLock<IContentMapLock>(MapLockType.Group, worldId);
            mapLock.Initialise(difficulty, primeLevel, scalingLevel);

            foreach (IGroupMember groupMember in group)
                mapLock.AddCharacer(groupMember.Identity);

            if (!groupLocks.TryGetValue(group.Id, out IMapLockCollection mapLockCollection))
            {
                mapLockCollection = mapLockCollectionFactory.Resolve();
                groupLocks[group.Id] = mapLockCollection;
            }

            mapLockCollection.AddMapLock(mapLock);
            return mapLock;
        }

        /// <summary>
        /// Create a new match <see cref="IMapLock"/> for supplied <see cref="IMatch"/>.
        /// </summary>
        public IMapLock CreateMatchLock(IMatch match)
        {
            IMapLock mapLock = CreateLock<IMapLock>(MapLockType.Match, match.MatchingMap.GameMapEntry.WorldId);

            foreach (IMatchTeam matchTeam in match.GetTeams())
                foreach (IMatchTeamMember matchTeamMember in matchTeam.GetMembers())
                    mapLock.AddCharacer(matchTeamMember.Identity);

            if (!matchLocks.TryGetValue(match.Guid, out IMapLockCollection mapLockCollection))
            {
                mapLockCollection = mapLockCollectionFactory.Resolve();
                matchLocks[match.Guid] = mapLockCollection;
            }

            mapLockCollection.AddMapLock(mapLock);
            return mapLock;
        }

        private T CreateLock<T>(MapLockType lockType, uint worldId) where T : IMapLock
        {
            IMapLock mapLock = mapLockFactory.Resolve<T>();
            mapLock.Initialise(lockType, worldId);
            return (T)mapLock;
        }

        /// <summary>
        /// Return <see cref="IMapLock"/> for supplied character id and world id.
        /// </summary>
        public IContentMapLock GetSoloLock(Identity identity, uint worldId)
        {
            return soloLocks.TryGetValue(identity, out IMapLockCollection mapLockCollection)
                ? mapLockCollection.GetMapLock<IContentMapLock>(worldId)
                : null;
        }

        public IContentMapLock GetGroupLock(ulong id, uint worldId)
        {
            return groupLocks.TryGetValue(id, out IMapLockCollection mapLockCollection)
                ? mapLockCollection.GetMapLock<IContentMapLock>(worldId)
                : null;
        }

        /// <summary>
        /// Return <see cref="IMapLock"/> for supplied match guid and world id.
        /// </summary>
        public IMapLock GetMatchLock(Guid guid, uint worldId)
        {
            return matchLocks.TryGetValue(guid, out IMapLockCollection mapLockCollection)
                ? mapLockCollection.GetMapLock<IMapLock>(worldId)
                : null;
        }

        /// <summary>
        /// Return <see cref="IResidenceMapLock"/> for supplied <see cref="IResidence"/>.
        /// </summary>
        public IResidenceMapLock GetResidenceLock(IResidence residence)
        {
            if (residenceLocks.TryGetValue(residence.Identity, out IResidenceMapLock mapLock))
                return mapLock;

            mapLock = CreateLock<IResidenceMapLock>(MapLockType.Residence, 0u);
            mapLock.Initialise(residence.Identity);
            residenceLocks[residence.Identity] = mapLock;
            return mapLock;
        }

        /// <summary>
        /// Return <see cref="ITutorialMapLock"/> for supplied faction.
        /// </summary>
        public IMapLock GetTutorialLock(Faction faction)
        {
            if (tutorialLocks.TryGetValue(faction, out ITutorialMapLock mapLock))
                return mapLock;

            mapLock = CreateLock<ITutorialMapLock>(MapLockType.Tutorial, 3460u);
            mapLock.Initialise(faction);
            tutorialLocks[faction] = mapLock;
            return mapLock;
        }
    }
}
