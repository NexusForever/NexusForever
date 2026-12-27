using NexusForever.Game.Abstract.Addon;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Network.Session;

namespace NexusForever.Game.Entity
{
    public class TriggerVolumeBoundDebugManager : ITriggerVolumeBoundDebugManager
    {
        private const int DebugCellRadius = 2;

        private IGameSession session;

        private HashSet<ITriggerVolumeBound> debugBounds = [];
        private HashSet<ITriggerVolumeBound> newDebugBounds = [];

        #region Dependency Injection

        private readonly INexusForeverAddonMessageManager nexusForeverAddonMessageManager;

        public TriggerVolumeBoundDebugManager(
            INexusForeverAddonMessageManager nexusForeverAddonMessageManager)
        {
            this.nexusForeverAddonMessageManager = nexusForeverAddonMessageManager;
        }

        #endregion

        public void Initialise(IGameSession session)
        {
            this.session = session;
        }

        public void ClearDebugBounds()
        {
            debugBounds.Clear();
            newDebugBounds.Clear();

            nexusForeverAddonMessageManager.SendMessage(session, "TRIGGER|CLEAR");
        }

        public void UpdateDebugBounds(ITriggerVolumeBoundWorld triggerVolumeBoundWorld, (int x, int z)? cell)
        {
            newDebugBounds.Clear();

            if (triggerVolumeBoundWorld != null)
            {
                (int cellX, int cellZ) = cell.Value;

                for (int z = cellZ - DebugCellRadius; z <= cellZ + DebugCellRadius; z++)
                {
                    for (int x = cellX - DebugCellRadius; x <= cellX + DebugCellRadius; x++)
                    {
                        ITriggerVolumeBoundCell boundCell = triggerVolumeBoundWorld.GetTriggerVolumeBoundCell((x, z));
                        if (boundCell != null)
                            newDebugBounds.UnionWith(boundCell.GetTriggerVolumeBounds());
                    }
                }
            }

            (debugBounds, newDebugBounds) = (newDebugBounds, debugBounds);

            foreach (ITriggerVolumeBound bound in newDebugBounds)
                if (!debugBounds.Contains(bound))
                    nexusForeverAddonMessageManager.SendMessage(session, $"TRIGGER|REMOVE|{bound.Volume.Id}|{bound.Index}");

            foreach (ITriggerVolumeBound bound in debugBounds)
                if (!newDebugBounds.Contains(bound))
                    nexusForeverAddonMessageManager.SendMessage(session, $"TRIGGER|ADD|{bound.DebugMessage()}");
        }

        public void OnEnterTriggerVolume(ITriggerVolume triggerVolume)
        {
            nexusForeverAddonMessageManager.SendMessage(session, $"TRIGGER|ENTER|{triggerVolume.Id}");
        }

        public void OnLeaveTriggerVolume(ITriggerVolume triggerVolume)
        {
            nexusForeverAddonMessageManager.SendMessage(session, $"TRIGGER|LEAVE|{triggerVolume.Id}");
        }
    }
}
