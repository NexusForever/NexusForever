using NexusForever.Database.World.Model;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Map.Instance
{
    public interface IInstancePortal
    {
        InstancePortalEntry InstancePortalEntry { get; }
        uint? TriggerVolumeId { get; }

        /// <summary>
        /// Initialise instance portal supplied with <see cref="GameTable.Model.InstancePortalEntry"/>.
        /// </summary>
        void Initialise(InstancePortalEntry instancePortalEntry, InstancePortalModel instancePortalModel);
    }
}
