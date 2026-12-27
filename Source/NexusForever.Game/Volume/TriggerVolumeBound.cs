using System.Numerics;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Game.Static.Volume;

namespace NexusForever.Game.Volume
{
    public class TriggerVolumeBound : ITriggerVolumeBound
    {
        public ITriggerVolume Volume { get; private set; }
        public byte Index { get; private set; }
        public ushort WorldId { get; private set; }
        public TriggerVolumeBoundType Type { get; private set; }
        public Vector3 Min { get; private set; }
        public Vector3 Max { get; private set; }
        public float Radius { get; private set; }

        /// <summary>
        /// Initialise <see cref="ITriggerVolumeBound"/> with supplied <see cref="TriggerVolumeBoundModel"/> database model.
        /// </summary>
        public void Initialise(ITriggerVolume volume, TriggerVolumeBoundModel model)
        {
            if (Volume != null)
                throw new InvalidOperationException("TriggerVolumeBound already initialised!");

            Volume  = volume;
            Index   = model.Index;
            WorldId = model.WorldId;
            Type    = model.Type;
            Min     = new Vector3(model.MinX, model.MinY, model.MinZ);
            Max     = new Vector3(model.MaxX, model.MaxY, model.MaxZ);
            Radius  = model.Radius;
        }

        /// <summary>
        /// Return if position is inside <see cref="ITriggerVolumeBound"/>.
        /// </summary>
        public bool InsideBounds(Vector3 position)
        {
            return Type switch
            {
                TriggerVolumeBoundType.Box      => InsideBox(position),
                TriggerVolumeBoundType.Sphere   => InsideSphere(position),
                TriggerVolumeBoundType.Cylinder => InsideCylinder(position),
                _ => false
            };
        }

        private bool InsideBox(Vector3 position)
        {
            return position.X >= Min.X && position.X < Max.X
                && position.Y >= Min.Y && position.Y < Max.Y
                && position.Z >= Min.Z && position.Z < Max.Z;
        }

        private bool InsideSphere(Vector3 position)
        {
            return Vector3.DistanceSquared(position, Min) <= Radius * Radius;
        }

        private bool InsideCylinder(Vector3 position)
        {
            if (position.Y < Min.Y || position.Y >= Max.Y)
                return false;

            float deltaX = position.X - Min.X;
            float deltaZ = position.Z - Min.Z;

            return deltaX * deltaX + deltaZ * deltaZ <= Radius * Radius;
        }

        /// <summary>
        /// Return the minimum and maximum points of the bounding box.
        /// </summary>
        /// <returns>
        /// A tuple containing the minimum and maximum points of the bounding box.
        /// </returns>
        public (Vector3 Min, Vector3 Max) GetBoundingBox()
        {
            switch (Type)
            {
                case TriggerVolumeBoundType.Box:
                    return (Min, Max);
                case TriggerVolumeBoundType.Sphere:
                {
                    var radius = new Vector3(Radius);
                    return (Min - radius, Min + radius);
                }
                case TriggerVolumeBoundType.Cylinder:
                    return (new Vector3(Min.X - Radius, Min.Y, Min.Z - Radius),
                        new Vector3(Min.X + Radius, Max.Y, Min.Z + Radius));
                default:
                    throw new NotSupportedException();
            }
        }

        public string DebugMessage()
        {
            return $"{Volume.Id}|{Index}|{WorldId}|{Type}|{Min}|{Max}|{Radius}";
        }
    }
}
