using NexusForever.Game.Static.Volume;

namespace NexusForever.Database.World.Model
{
    public class TriggerVolumeBoundModel
    {
        public uint Id { get; }
        public byte Index { get; }
        public TriggerVolumeBoundType Type { get; }
        public ushort WorldId { get; }
        public float MinX { get; }
        public float MinY { get; }
        public float MinZ { get; }
        public float MaxX { get; }
        public float MaxY { get; }
        public float MaxZ { get; }
        public float Radius { get; }

        public TriggerVolumeModel Volume { get; }
    }
}
