using System.Numerics;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Mode;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Template;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Type;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Entity.Movement.Spline
{
    public interface ISpline : IUpdate
    {
        /// <summary>
        /// Returns if the spline has been finalised.
        /// </summary>
        bool IsFinalised { get; }

        List<ISplinePoint> Points { get; }
        ISplineType Type { get; }
        ISplineMode Mode { get; }

        /// <summary>
        /// Speed supplied by the caller, including -1 for playback using the template frame times.
        /// </summary>
        float Speed { get; }

        /// <summary>
        /// Duration of one traversal in seconds, including point delays.
        /// </summary>
        float Duration { get; }

        SplineDirection Direction { get; }

        /// <summary>
        /// Playback time in seconds, including the initial offset and completed cycles.
        /// </summary>
        double Elapsed { get; }

        /// <summary>
        /// Playback position in distance units, including time spent at delayed points.
        /// </summary>
        /// <remarks>
        /// Value will be between 0 and the total length of the spline.
        /// </remarks>
        float Position { get; }

        /// <summary>
        /// Progress in traversals before the spline mode applies wrapping or reversal.
        /// </summary>
        /// <remarks>
        /// Value will be between 0 and t max (usually 1).
        /// </remarks>
        float Offset { get; }

        /// <summary>
        /// Initialise the spline with the supplied <see cref="ISplineTemplate"/>, <see cref="SplineMode"/> and speed.
        /// </summary>
        void Initialise(ISplineTemplate template, SplineMode mode, float speed, float offset);

        /// <summary>
        /// Get current position on the spline.
        /// </summary>
        Vector3 GetPosition();

        /// <summary>
        /// Get current rotation on the spline.
        /// </summary>
        Vector3 GetRotation();
    }
}
