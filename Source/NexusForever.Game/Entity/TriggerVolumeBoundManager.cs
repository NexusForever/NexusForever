using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Game.Map;

namespace NexusForever.Game.Entity
{
    public class TriggerVolumeBoundManager : ITriggerVolumeBoundManager
    {
        /// <summary>
        /// Enable debug addon visualisations for trigger volumes.
        /// </summary>
        public bool DebugEnabled
        {
            get;
            set
            {
                field = value;
                if (field)
                {
                    OnRelocateCell();
                    foreach (ITriggerVolume volume in triggerVolumes.Values)
                        triggerVolumeBoundDebugManager.OnEnterTriggerVolume(volume);
                }
                else
                    triggerVolumeBoundDebugManager.ClearDebugBounds();
            }
        }

        private IPlayer player;

        private (int x, int z)? cell;
        private ITriggerVolumeBoundCell triggerVolumeBoundCell;
        private Dictionary<uint, ITriggerVolume> triggerVolumes = [];
        private Dictionary<uint, ITriggerVolume> newTriggerVolumes = [];

        #region Dependency Injection

        private readonly ITriggerVolumeWorldManager triggerVolumeWorldManager;
        private readonly ITriggerVolumeBoundDebugManager triggerVolumeBoundDebugManager;

        public TriggerVolumeBoundManager(
            ITriggerVolumeWorldManager triggerVolumeWorldManager,
            ITriggerVolumeBoundDebugManager triggerVolumeBoundDebugManager)
        {
            this.triggerVolumeWorldManager      = triggerVolumeWorldManager;
            this.triggerVolumeBoundDebugManager = triggerVolumeBoundDebugManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ITriggerVolumeBoundManager"/> with owner <see cref="IPlayer"/>.
        /// </summary>
        public void Initialise(IPlayer player)
        {
            if (this.player != null)
                throw new InvalidOperationException("TriggerVolumeBoundManager already initialised!");

            this.player = player;

            triggerVolumeBoundDebugManager.Initialise(player.Session);
        }

        /// <summary>
        /// Reurn if owner <see cref="IPlayer"/> is inside the supplied volume id.
        /// </summary>
        public bool InTriggerVolume(uint id)
        {
            return triggerVolumes.ContainsKey(id);
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is added to a new map.
        /// </summary>
        public void OnAddToMap()
        {
            OnRelocate(player.Position);
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        public void OnRemoveFromMap()
        {
            cell = null;
            triggerVolumeBoundCell = null;

            triggerVolumes.Clear();
            newTriggerVolumes.Clear();

            if (DebugEnabled)
                triggerVolumeBoundDebugManager.ClearDebugBounds();
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is relocated on an existing map.
        /// </summary>
        public void OnRelocate(Vector3 vector)
        {
            var newCell = MapCell.GetWorldCellCoord(vector);
            if (cell != newCell)
            {
                cell = newCell;
                OnRelocateCell();
            }

            UpdateTriggerVolumes(vector);
        }

        private void OnRelocateCell()
        {
            ITriggerVolumeBoundWorld triggerVolumeBoundWorld = triggerVolumeWorldManager.GetTriggerVolumeWorld((ushort)player.Map.Entry.Id);
            triggerVolumeBoundCell = triggerVolumeBoundWorld?.GetTriggerVolumeBoundCell(cell.Value);

            if (DebugEnabled)
                triggerVolumeBoundDebugManager.UpdateDebugBounds(triggerVolumeBoundWorld, cell);
        }

        private void UpdateTriggerVolumes(Vector3 vector)
        {
            if (triggerVolumeBoundCell == null && triggerVolumes.Count == 0)
                return;

            newTriggerVolumes.Clear();

            if (triggerVolumeBoundCell != null)
                foreach (ITriggerVolumeBound triggerVolumeBound in triggerVolumeBoundCell.GetTriggerVolumeBounds())
                    if (triggerVolumeBound.InsideBounds(vector))
                        newTriggerVolumes.TryAdd(triggerVolumeBound.Volume.Id, triggerVolumeBound.Volume);

            (triggerVolumes, newTriggerVolumes) = (newTriggerVolumes, triggerVolumes);

            foreach ((uint id, ITriggerVolume triggerVolume) in newTriggerVolumes)
                if (!triggerVolumes.ContainsKey(id))
                    OnLeaveTriggerVolume(triggerVolume);

            foreach ((uint id, ITriggerVolume triggerVolume) in triggerVolumes)
                if (!newTriggerVolumes.ContainsKey(id))
                    OnEnterTriggerVolume(triggerVolume);
        }

        private void OnEnterTriggerVolume(ITriggerVolume triggerVolume)
        {
            if (DebugEnabled)
                triggerVolumeBoundDebugManager.OnEnterTriggerVolume(triggerVolume);

            player.OnEnterTriggerVolume(triggerVolume);
        }

        private void OnLeaveTriggerVolume(ITriggerVolume triggerVolume)
        {
            if (DebugEnabled)
                triggerVolumeBoundDebugManager.OnLeaveTriggerVolume(triggerVolume);

            player.OnLeaveTriggerVolume(triggerVolume);
        }
    }
}
