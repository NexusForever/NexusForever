using NexusForever.Database.World.Model;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Map.Instance
{
    public interface IInstancePortalManager
    {
        /// <summary>
        /// Initialise instance portal manager.
        /// </summary>
        /// <remarks>
        /// This will build an <see cref="IInstancePortal"/> for each <see cref="InstancePortalEntry"/>.
        /// For <see cref="InstancePortalType.Entrance"/> or <see cref="InstancePortalType.EntranceInteract"/> an <see cref="IInstancePortalEntrance"/>
        /// will also be built if a defined <see cref="InstancePortalModel"/> from the database also exists. 
        /// </remarks>
        void Initialise();

        /// <summary>
        /// Return <see cref="IInstancePortal"/> with the supplied instance portal id.
        /// </summary>
        IInstancePortal GetInstancePortal(uint id);

        /// <summary>
        /// Return <see cref="IInstancePortal"/> with the supplied trigger volume id.
        /// </summary>
        IInstancePortal GetInstancePortalByTriggerVolume(uint triggerVolumeId);
    }
}
