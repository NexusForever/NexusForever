using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Map.Instance
{
    public class InstancePortal : IInstancePortal
    {
        public InstancePortalEntry InstancePortalEntry { get; private set; }
        public uint? TriggerVolumeId { get; private set; }

        /// <summary>
        /// Initialise instance portal supplied with <see cref="GameTable.Model.InstancePortalEntry"/>.
        /// </summary>
        public void Initialise(InstancePortalEntry entry, InstancePortalModel instancePortalModel)
        {
            InstancePortalEntry = entry;

            if (entry.InstancePortalTypeEnum is InstancePortalType.Entrance or InstancePortalType.Exit)
                TriggerVolumeId = instancePortalModel?.TriggerVolumeId;
        }
    }
}
