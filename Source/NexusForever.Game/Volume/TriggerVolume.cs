using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Shared;

namespace NexusForever.Game.Volume
{
    public class TriggerVolume : ITriggerVolume
    {
        public uint Id { get; private set; }

        private readonly List<ITriggerVolumeBound> bounds = [];

        #region Dependency Injection

        private readonly IFactory<ITriggerVolumeBound> triggerVolumeBoundFactory;

        public TriggerVolume(
            IFactory<ITriggerVolumeBound> triggerVolumeBoundFactory)
        {
            this.triggerVolumeBoundFactory = triggerVolumeBoundFactory;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ITriggerVolume"/> with supplied <see cref="TriggerVolumeModel"/> database model.
        /// </summary>
        public void Initialise(TriggerVolumeModel model)
        {
            Id = model.Id;

            foreach (TriggerVolumeBoundModel boundModel in model.Bounds)
            {
                ITriggerVolumeBound bound = triggerVolumeBoundFactory.Resolve();
                bound.Initialise(this, boundModel);
                bounds.Add(bound);
            }
        }

        /// <summary>
        /// Return any <see cref="ITriggerVolumeBound"/> associated with <see cref="ITriggerVolume"/>.
        /// </summary>
        public IEnumerable<ITriggerVolumeBound> GetVolumeBounds()
        {
            return bounds;
        }
    }
}
