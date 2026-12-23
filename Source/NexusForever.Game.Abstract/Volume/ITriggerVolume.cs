using NexusForever.Database.World.Model;

namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolume
    {
        uint Id { get; }

        /// <summary>
        /// Initialise <see cref="ITriggerVolume"/> with supplied <see cref="TriggerVolumeModel"/> database model.
        /// </summary>
        void Initialise(TriggerVolumeModel model);

        /// <summary>
        /// Return any <see cref="ITriggerVolumeBound"/> associated with <see cref="ITriggerVolume"/>.
        /// </summary>
        IEnumerable<ITriggerVolumeBound> GetVolumeBounds();
    }
}
