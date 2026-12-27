namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolumeBoundWorld
    {
        /// <summary>
        /// Add a new <see cref="ITriggerVolumeBound"/> that overlaps the map.
        /// </summary>
        /// <remarks>
        /// This will calculate any map cells that overlap with the bound and add them to the appropriate <see cref="ITriggerVolumeBoundCell"/>.
        /// </remarks>
        void AddTriggerVolumeBound(ITriggerVolumeBound triggerVolumeBound);

        /// <summary>
        /// Return <see cref="ITriggerVolumeBoundCell"/> associated with supplied cell.
        /// </summary>
        ITriggerVolumeBoundCell GetTriggerVolumeBoundCell((int X, int Z) cell);
    }
}
