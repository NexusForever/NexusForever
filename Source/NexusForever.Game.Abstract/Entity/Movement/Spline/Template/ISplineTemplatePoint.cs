using System.Numerics;
using NexusForever.Game.Static.Entity.Movement.Spline;

namespace NexusForever.Game.Abstract.Entity.Movement.Spline.Template
{
    public interface ISplineTemplatePoint
    {
        Vector3 Position { get; init; }
        Quaternion? Rotation { get; init; }
        float? Delay { get; init; }
        SplineEvent EventId { get; init; }
        float? FrameTime { get; init; }
    }
}
