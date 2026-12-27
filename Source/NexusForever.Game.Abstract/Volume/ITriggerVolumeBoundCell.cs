namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolumeBoundCell
    {
        /// <summary>
        /// Add a new <see cref="ITriggerVolumeBound"/> that overlaps the map cell.
        /// </summary>
        void AddTriggerVolumeBound(ITriggerVolumeBound triggerVolumeBound);

        /// <summary>
        /// Return all <see cref="ITriggerVolumeBound"/> associated with the map cell.
        /// </summary>
        IEnumerable<ITriggerVolumeBound> GetTriggerVolumeBounds();
    }
}
