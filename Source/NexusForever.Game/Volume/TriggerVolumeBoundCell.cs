using NexusForever.Game.Abstract.Volume;

namespace NexusForever.Game.Volume
{
    public class TriggerVolumeBoundCell : ITriggerVolumeBoundCell
    {
        private readonly List<ITriggerVolumeBound> triggerVolumeBounds = [];

        /// <summary>
        /// Add a new <see cref="ITriggerVolumeBound"/> that overlaps the map cell.
        /// </summary>
        public void AddTriggerVolumeBound(ITriggerVolumeBound triggerVolumeBound)
        {
            triggerVolumeBounds.Add(triggerVolumeBound);
        }

        /// <summary>
        /// Return all <see cref="ITriggerVolumeBound"/> associated with the map cell.
        /// </summary>
        public IEnumerable<ITriggerVolumeBound> GetTriggerVolumeBounds()
        {
            return triggerVolumeBounds;
        }
    }
}
