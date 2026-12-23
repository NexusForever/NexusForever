using System.Numerics;
using NexusForever.Database.World.Model;
using NexusForever.Game.Static.Volume;

namespace NexusForever.Game.Abstract.Volume
{
    public interface ITriggerVolumeBound
    {
        ITriggerVolume Volume { get; }
        byte Index { get; }
        ushort WorldId { get; }
        Vector3 Max { get; }
        Vector3 Min { get; }
        float Radius { get; }
        TriggerVolumeBoundType Type { get; }

        /// <summary>
        /// Initialise <see cref="ITriggerVolumeBound"/> with supplied <see cref="TriggerVolumeBoundModel"/> database model.
        /// </summary>
        void Initialise(ITriggerVolume volume, TriggerVolumeBoundModel model);

        /// <summary>
        /// Return if position is inside <see cref="ITriggerVolumeBound"/>.
        /// </summary>
        bool InsideBounds(Vector3 position);

        /// <summary>
        /// Return the minimum and maximum points of the bounding box.
        /// </summary>
        /// <returns>
        /// A tuple containing the minimum and maximum points of the bounding box.
        /// </returns>
        (Vector3 Min, Vector3 Max) GetBoundingBox();

        string DebugMessage();
    }
}
