using NexusForever.Game.Abstract.Group;
using NexusForever.Game.Abstract.Housing;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Map.Lock;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.Setting;

namespace NexusForever.Game.Abstract.Map.Lock
{
    public interface IMapLockManager
    {
        void Initialise();

        /// <summary>
        /// Create a new solo <see cref="IMapLock"/> for supplied character id and world id.
        /// </summary>
        IContentMapLock CreateSoloLock(Identity identity, uint worldId, WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel);

        /// <summary>
        /// Create a new group <see cref="IMapLock"/> for supplied group id and world id.
        /// </summary>
        IContentMapLock CreateGroupLock(IGroup group, uint worldId, WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel);

        /// <summary>
        /// Create a new match <see cref="IMapLock"/> for supplied <see cref="IMatch"/>.
        /// </summary>
        IMapLock CreateMatchLock(IMatch match);

        /// <summary>
        /// Return <see cref="IMapLock"/> for supplied character id and world id.
        /// </summary>
        IContentMapLock GetSoloLock(Identity identity, uint worldId);

        IContentMapLock GetGroupLock(ulong id, uint worldId);

        /// <summary>
        /// Return <see cref="IMapLock"/> for supplied match guid and world id.
        /// </summary>
        IMapLock GetMatchLock(Guid guid, uint worldId);

        /// <summary>
        /// Return <see cref="IResidenceMapLock"/> for supplied <see cref="IResidence"/>.
        /// </summary>
        IResidenceMapLock GetResidenceLock(IResidence residence);

        /// <summary>
        /// Return <see cref="ITutorialMapLock"/> for supplied faction.
        /// </summary>
        IMapLock GetTutorialLock(Faction faction);
    }
}
