namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolumeManager
    {
        /// <summary>
        /// Initialise <see cref="ITriggerVolume"/>'s from the datastore.
        /// </summary>
        void Initialise();

        /// <summary>
        /// Return <see cref="ITriggerVolume"/> with the supplied id.
        /// </summary>
        ITriggerVolume GetTriggerVolume(uint id);

        IEnumerable<ITriggerVolume> GetTriggerVolumes();
    }
}
