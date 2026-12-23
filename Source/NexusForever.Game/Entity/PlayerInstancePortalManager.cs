using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Network.World.Message.Model.Instance;

namespace NexusForever.Game.Entity
{
    public class PlayerInstancePortalManager : IPlayerInstancePortalManager
    {
        private IPlayer player;

        private readonly HashSet<IInstancePortalEntity> instancePortalEntities = [];
        private IInstancePortalEntity activeInstancePortal;

        #region Dependency Injection

        private readonly IInstancePortalManager instancePortalManager;

        public PlayerInstancePortalManager(
            IInstancePortalManager instancePortalManager)
        {
            this.instancePortalManager = instancePortalManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="IPlayerInstancePortalManager"/> with owner <see cref="IPlayer"/>.
        /// </summary>
        public void Initialise(IPlayer player)
        {
            if (this.player != null)
                throw new InvalidOperationException("PlayerInstancePortalManager already initialised!");

            this.player = player;
        }

        /// <summary>
        /// Add tracked <see cref="IInstancePortalEntity"/> that is in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        public void AddVisible(IInstancePortalEntity entity)
        {
            instancePortalEntities.Add(entity);
        }

        /// <summary>
        /// Remove tracked <see cref="IInstancePortalEntity"/> that is no longer in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        public void RemoveVisible(IInstancePortalEntity entity)
        {
            instancePortalEntities.Remove(entity);

            if (activeInstancePortal == entity)
                RemoveActiveEntrance(entity.Guid);
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        public void OnRemoveFromMap()
        {
            activeInstancePortal = null;
            instancePortalEntities.Clear();
        }

        /// <summary>
        /// Set the active <see cref="IInstancePortalEntity"/>.
        /// </summary>
        /// <returns>
        /// Returns <see langword="true"/> if the suppled <see cref="IInstancePortalEntity"/> is successfully set as the active instance portal, else returns <see langword="false"/>.
        /// </returns>
        public bool SetActiveEntrance(IInstancePortalEntity entity)
        {
            if (entity.InstancePortal is not IInstancePortalEntrance)
                return false;

            if (entity.PendingRemoval
                || !instancePortalEntities.Contains(entity))
                return false;

            if (activeInstancePortal == entity)
                return false;

            if (activeInstancePortal != null)
                RemoveActiveEntrance(activeInstancePortal.Guid);

            activeInstancePortal = entity;
            return true;
        }

        /// <summary>
        /// Return the <see cref="IInstancePortalEntrance"/> from the active instance portal <see cref="IInstancePortalEntity"/>. 
        /// </summary>
        public IInstancePortalEntrance GetActiveEntrance(uint guid)
        {
            if (activeInstancePortal == null
                || activeInstancePortal.Guid != guid
                || activeInstancePortal.PendingRemoval)
                return null;

            return (IInstancePortalEntrance)activeInstancePortal.InstancePortal;
        }

        /// <summary>
        /// Remove the active instance portal <see cref="IInstancePortalEntity"/>.
        /// </summary>
        /// <remarks>
        /// This can be triggered forcefully by the server or gracefully by the client.
        /// </remarks>
        public void RemoveActiveEntrance(uint guid)
        {
            if (activeInstancePortal?.Guid != guid)
                return;

            activeInstancePortal = null;

            player.Session.EnqueueMessageEncrypted(new ServerHideInstanceGameModeDialog
            {
                InstancePortalUnitId = guid
            });
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> enters a new <see cref="ITriggerVolume"/>.
        /// </summary>
        public void OnEnterTriggerVolume(ITriggerVolume triggerVolume)
        {
            IInstancePortal instancePortal = instancePortalManager.GetInstancePortalByTriggerVolume(triggerVolume.Id);
            if (instancePortal == null)
                return;

            IInstancePortalEntity instancePortalEntity = instancePortalEntities
                .Where(e => !e.PendingRemoval && e.InstancePortal == instancePortal)
                .MinBy(e => Vector3.DistanceSquared(player.Position, e.Position));

            instancePortalEntity?.OnEnterTriggerVolume(player);
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> leaves an existing <see cref="ITriggerVolume"/>.
        /// </summary>
        public void OnLeaveTriggerVolume(ITriggerVolume triggerVolume)
        {
            if (activeInstancePortal?.InstancePortal.TriggerVolumeId == triggerVolume.Id)
                RemoveActiveEntrance(activeInstancePortal.Guid);
        }   
    }
}
