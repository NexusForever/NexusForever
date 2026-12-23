using NexusForever.Game.Abstract.Volume;
using NexusForever.Shared;

namespace NexusForever.Game.Volume
{
    public class TriggerVolumeWorldManager : ITriggerVolumeWorldManager
    {
        private readonly Dictionary<ushort, ITriggerVolumeBoundWorld> triggerVolumeBoundWorlds = [];

        #region Dependency Injection

        private readonly ITriggerVolumeManager triggerVolumeManager;
        private readonly IFactory<ITriggerVolumeBoundWorld> triggerVolumeBoundWorldFactory;

        public TriggerVolumeWorldManager(
            ITriggerVolumeManager triggerVolumeManager,
            IFactory<ITriggerVolumeBoundWorld> triggerVolumeBoundWorldFactory)
        {
            this.triggerVolumeManager           = triggerVolumeManager;
            this.triggerVolumeBoundWorldFactory = triggerVolumeBoundWorldFactory;
        }

        #endregion

        public void Initialise()
        {
            foreach (ITriggerVolume triggerVolume in triggerVolumeManager.GetTriggerVolumes())
                AddTriggerVolume(triggerVolume);
        }

        /// <summary>
        /// Add a new <see cref="ITriggerVolume"/> that overlaps the map.
        /// </summary>
        /// <remarks>
        /// This will calculate any maps that overlap with any bounds in the trigger and add them to the appropriate <see cref="ITriggerVolumeBoundWorld"/>.
        /// </remarks>
        public void AddTriggerVolume(ITriggerVolume triggerVolume)
        {
            foreach (ITriggerVolumeBound triggerVolumeBound in triggerVolume.GetVolumeBounds())
            {
                if (!triggerVolumeBoundWorlds.TryGetValue(triggerVolumeBound.WorldId, out ITriggerVolumeBoundWorld triggerVolumeBoundWorld))
                {
                    triggerVolumeBoundWorld = triggerVolumeBoundWorldFactory.Resolve();
                    triggerVolumeBoundWorlds.Add(triggerVolumeBound.WorldId, triggerVolumeBoundWorld);
                }

                triggerVolumeBoundWorld.AddTriggerVolumeBound(triggerVolumeBound);
            }
        }

        /// <summary>
        /// Return <see cref="ITriggerVolumeBoundWorld"/> associated with supplied world.
        /// </summary>
        public ITriggerVolumeBoundWorld GetTriggerVolumeWorld(ushort worldId)
        {
            return triggerVolumeBoundWorlds.TryGetValue(worldId, out ITriggerVolumeBoundWorld triggerVolumeBoundWorld)
                ? triggerVolumeBoundWorld
                : null;
        }
    }
}
