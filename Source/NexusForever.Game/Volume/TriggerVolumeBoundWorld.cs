using System.Numerics;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Game.Map;
using NexusForever.Shared;

namespace NexusForever.Game.Volume
{
    public class TriggerVolumeBoundWorld : ITriggerVolumeBoundWorld
    {
        private readonly Dictionary<(int, int), ITriggerVolumeBoundCell> triggerVolumeBoundCells = [];

        #region Dependency Injection

        private readonly IFactory<ITriggerVolumeBoundCell> triggerVolumeBoundCellFactory;

        public TriggerVolumeBoundWorld(
            IFactory<ITriggerVolumeBoundCell> triggerVolumeBoundCellFactory)
        {
            this.triggerVolumeBoundCellFactory = triggerVolumeBoundCellFactory;
        }

        #endregion

        /// <summary>
        /// Add a new <see cref="ITriggerVolumeBound"/> that overlaps the map.
        /// </summary>
        /// <remarks>
        /// This will calculate any map cells that overlap with the bound and add them to the appropriate <see cref="ITriggerVolumeBoundCell"/>.
        /// </remarks>
        public void AddTriggerVolumeBound(ITriggerVolumeBound triggerVolumeBound)
        {
            (Vector3 min, Vector3 max) = triggerVolumeBound.GetBoundingBox();

            (int minCellX, int minCellZ) = MapCell.GetWorldCellCoord(min);
            (int maxCellX, int maxCellZ) = MapCell.GetWorldCellCoord(max);
            for (int z = minCellZ; z <= maxCellZ; z++)
            {
                for (int x = minCellX; x <= maxCellX; x++)
                {
                    if (!triggerVolumeBoundCells.TryGetValue((x, z), out ITriggerVolumeBoundCell triggerVolumeBoundCell))
                    {
                        triggerVolumeBoundCell = triggerVolumeBoundCellFactory.Resolve();
                        triggerVolumeBoundCells.Add((x, z), triggerVolumeBoundCell);
                    }

                    triggerVolumeBoundCell.AddTriggerVolumeBound(triggerVolumeBound);
                }
            }
        }

        /// <summary>
        /// Return <see cref="ITriggerVolumeBoundCell"/> associated with supplied cell.
        /// </summary>
        public ITriggerVolumeBoundCell GetTriggerVolumeBoundCell((int X, int Z) cell)
        {
            return triggerVolumeBoundCells.TryGetValue((cell.X, cell.Z), out ITriggerVolumeBoundCell value) ? value : null;
        }
    }
}
