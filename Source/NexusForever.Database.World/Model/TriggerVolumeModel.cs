using System.Collections.Generic;

namespace NexusForever.Database.World.Model
{
    public class TriggerVolumeModel
    {
        public uint Id { get; }
        public string Description { get; }

        public List<TriggerVolumeBoundModel> Bounds { get; }
    }
}
