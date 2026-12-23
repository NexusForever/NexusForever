using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Volume;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPlayerInstancePortalManager
    {
        /// <summary>
        /// Initialise <see cref="IPlayerInstancePortalManager"/> with owner <see cref="IPlayer"/>.
        /// </summary>
        void Initialise(IPlayer player);

        /// <summary>
        /// Add tracked <see cref="IInstancePortalEntity"/> that is in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        void AddVisible(IInstancePortalEntity entity);

        /// <summary>
        /// Remove tracked <see cref="IInstancePortalEntity"/> that is no longer in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        void RemoveVisible(IInstancePortalEntity entity);

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        void OnRemoveFromMap();

        /// <summary>
        /// Set the active <see cref="IInstancePortalEntity"/>.
        /// </summary>
        /// <returns>
        /// Returns <see langword="true"/> if the suppled <see cref="IInstancePortalEntity"/> is successfully set as the active instance portal, else returns <see langword="false"/>.
        /// </returns>
        bool SetActiveEntrance(IInstancePortalEntity entity);

        /// <summary>
        /// Return the <see cref="IInstancePortalEntrance"/> from the active instance portal <see cref="IInstancePortalEntity"/>. 
        /// </summary>
        IInstancePortalEntrance GetActiveEntrance(uint guid);

        /// <summary>
        /// Remove the active instance portal <see cref="IInstancePortalEntity"/>.
        /// </summary>
        /// <remarks>
        /// This can be triggered forcefully by the server or gracefully by the client.
        /// </remarks>
        void RemoveActiveEntrance(uint guid);

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> enters a new <see cref="ITriggerVolume"/>.
        /// </summary>
        void OnEnterTriggerVolume(ITriggerVolume triggerVolume);

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> leaves an existing <see cref="ITriggerVolume"/>.
        /// </summary>
        void OnLeaveTriggerVolume(ITriggerVolume triggerVolume);

    }
}
