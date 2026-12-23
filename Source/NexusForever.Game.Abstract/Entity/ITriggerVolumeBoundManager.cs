using System.Numerics;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ITriggerVolumeBoundManager
    {
        /// <summary>
        /// Enable debug addon visualisations for trigger volumes.
        /// </summary>
        bool DebugEnabled { get; set; }

        /// <summary>
        /// Initialise <see cref="ITriggerVolumeBoundManager"/> with owner <see cref="IPlayer"/>.
        /// </summary>
        void Initialise(IPlayer player);

        /// <summary>
        /// Reurn if owner <see cref="IPlayer"/> is inside the supplied volume id.
        /// </summary>
        bool InTriggerVolume(uint id);

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is added to a new map.
        /// </summary>
        void OnAddToMap();

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        void OnRemoveFromMap();

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is relocated on an existing map.
        /// </summary>
        void OnRelocate(Vector3 vector);
    }
}
