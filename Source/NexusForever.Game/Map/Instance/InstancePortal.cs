using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Map.Instance
{
    public class InstancePortal : IInstancePortal
    {
        public InstancePortalEntry InstancePortalEntry { get; private set; }

        /// <summary>
        /// Initialise instance portal supplied with <see cref="GameTable.Model.InstancePortalEntry"/>.
        /// </summary>
        public void Initialise(InstancePortalEntry entry)
        {
            InstancePortalEntry = entry; 
        }
    }
}
