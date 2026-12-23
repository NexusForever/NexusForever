namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolumeWorldManager
    {
        void Initialise();

        /// <summary>
        /// Add a new <see cref="ITriggerVolume"/> that overlaps the map.
        /// </summary>
        /// <remarks>
        /// This will calculate any maps that overlap with any bounds in the trigger and add them to the appropriate <see cref="ITriggerVolumeBoundWorld"/>.
        /// </remarks>
        void AddTriggerVolume(ITriggerVolume triggerVolume);

        /// <summary>
        /// Return <see cref="ITriggerVolumeBoundWorld"/> associated with supplied world.
        /// </summary>
        ITriggerVolumeBoundWorld GetTriggerVolumeWorld(ushort worldId);
    }
}
