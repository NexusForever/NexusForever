using System.Numerics;
using NexusForever.Game.Abstract.Entity.Movement.Spline;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Template;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Type;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Shared;

namespace NexusForever.Game.Entity.Movement.Spline.Template
{
    public class SplineTemplateMultiSpline : ISplineTemplateMultiSpline
    {
        // hardcoded in the client
        private const float TakeoffDelaySeconds = 2f;
        private const float LiftStartSeconds = 0.3f;
        private const float LiftEndSeconds = 0.9f;
        private const float TakeoffDurationSeconds = 2f;
        private const float TouchdownSeconds = 2f;
        private const float LandingDurationSeconds = 4f;

        public SplineType Type { get; private set; }
        public List<ISplineTemplatePoint> Points { get; } = [];

        #region Dependency Injection

        private readonly IFactory<ISplineTemplateTbl> templateFactory;
        private readonly IFactory<ISpline> splineFactory;
        private readonly ISplineTypeFactory typeFactory;

        public SplineTemplateMultiSpline(
            IFactory<ISplineTemplateTbl> templateFactory,
            IFactory<ISpline> splineFactory,
            ISplineTypeFactory typeFactory)
        {
            this.templateFactory = templateFactory;
            this.splineFactory   = splineFactory;
            this.typeFactory     = typeFactory;
        }

        #endregion

        /// <summary>
        /// Build one curve. Only the outside control points survive the joins.
        /// </summary>
        public void Initialise(List<ushort> splineIds, float speed, MultiSplineFlags flags = MultiSplineFlags.None,
            float takeoffLocationHeight = 0f, float landingLocationHeight = 0f)
        {
            ISpline current = CreateLeg(splineIds[0], speed);
            Type = current.Type.Type;

            float time = AddTakeoff(current, flags, takeoffLocationHeight);
            int start = 1;

            for (int i = 1; i < splineIds.Count; i++)
            {
                ISpline next = CreateLeg(splineIds[i], speed);
                if (next.Type.Type != Type)
                    throw new ArgumentException("All legs must have the same spline type.", nameof(splineIds));

                (int exit, int entry) = FindJoin(current, start, next);
                time = AddLeg(current, start, exit, time);
                time = AddJoin(current, exit, next, entry, time);

                current = next;
                start = entry;
            }

            time = AddLeg(current, start, current.Points.Count - 2, time);
            AddLanding(current, time, flags, landingLocationHeight);
        }

        private ISpline CreateLeg(ushort id, float speed)
        {
            ISplineTemplateTbl template = templateFactory.Resolve();
            template.Initialise(id);

            // the first and last points are tangent controls.
            if (template.Points.Count < 4 || template.Points[1].FrameTime != 0f)
                throw new ArgumentException($"Spline {id} has invalid control points.");

            ISpline spline = splineFactory.Resolve();
            spline.Initialise(template, SplineMode.OneShot, speed, 0f);
            return spline;
        }

        private static (int Exit, int Entry) FindJoin(ISpline current, int start, ISpline next)
        {
            int exit  = current.Points.FindIndex(start + 1, p => p.TemplatePoint.EventId == SplineEvent.LegEnd);
            int entry = next.Points.FindIndex(p => p.TemplatePoint.EventId == SplineEvent.LegStart);

            // a join needs two neighbours on each side, if either marker is missing connect the last and first playable points instead.
            if (exit < 2 || exit >= current.Points.Count - 1
                || entry < 1 || entry + 2 >= next.Points.Count)
                return (current.Points.Count - 2, 1);

            return (exit, entry);
        }

        private static float GetArrivalTime(ISpline leg, int index)
        {
            if (index == leg.Points.Count - 2)
                return leg.Duration - (leg.Points[index].TemplatePoint.Delay ?? 0f);

            return leg.Points[index].Offsets[0] * leg.Duration;
        }

        private float GetJoinDuration(ISpline current, int exit, ISpline next, int entry)
        {
            // re-evaluate the two adjacent segments with their new tangents, the bridge uses the average speed over those two segments.
            var points = new List<ISplinePoint>(6);
            AddPoints(current, exit - 2);
            AddPoints(next, entry);

            void AddPoints(ISpline spline, int start)
            {
                for (int i = start; i < start + 3; i++)
                {
                    points.Add(new SplinePoint
                    {
                        Index         = points.Count,
                        TemplatePoint = spline.Points[i].TemplatePoint
                    });
                }
            }

            ISplineType curve = typeFactory.Create(Type);
            curve.Initialise(points);

            float bridge = points[3].Lengths[0].Distance - points[2].Lengths[0].Distance;
            float adjacent = curve.Length - bridge;
            if (adjacent <= 0f)
                return 0f;

            float GetSegmentDuration(ISpline spline, int index)
            {
                float delay = spline.Points[index].TemplatePoint.Delay ?? 0f;
                return GetArrivalTime(spline, index + 1) - GetArrivalTime(spline, index) - delay;
            }

            float before = GetSegmentDuration(current, exit - 1);
            float after = GetSegmentDuration(next, entry);
            return bridge * MathF.Max(0f, before + after) / adjacent;
        }

        private float AddLeg(ISpline leg, int start, int end, float time)
        {
            float origin = GetArrivalTime(leg, start);
            for (int i = start + 1; i < end; i++)
                AddTablePoint(leg.Points[i].TemplatePoint, time + (GetArrivalTime(leg, i) - origin));

            return time + (GetArrivalTime(leg, end) - origin);
        }

        private float AddJoin(ISpline current, int exit, ISpline next, int entry, float time)
        {
            ISplineTemplatePoint from = current.Points[exit].TemplatePoint;
            AddTablePoint(from, time, SplineEvent.LegEnd);

            time += from.Delay ?? 0f;
            time += GetJoinDuration(current, exit, next, entry);
            AddTablePoint(next.Points[entry].TemplatePoint, time, SplineEvent.LegStart);

            return time;
        }

        private void AddTablePoint(ISplineTemplatePoint point, float time, SplineEvent? eventId = null)
        {
            // table join markers only apply when that junction is actually used.
            SplineEvent original = point.EventId is SplineEvent.LegStart or SplineEvent.LegEnd ? SplineEvent.None : point.EventId;
            AddPoint(point, point.Position, time, eventId ?? original, point.Delay);
        }

        private float AddTakeoff(ISpline leg, MultiSplineFlags flags, float height)
        {
            bool wait = flags.HasFlag(MultiSplineFlags.TakeoffDelay);
            bool lift = flags.HasFlag(MultiSplineFlags.Takeoff);
            if (!wait && !lift)
            {
                Points.Add(leg.Points[0].TemplatePoint);
                AddTablePoint(leg.Points[1].TemplatePoint, 0f);
                return 0f;
            }

            ISplineTemplatePoint start = leg.Points[1].TemplatePoint;
            Vector3 ground = start.Position;
            if (lift)
                ground.Y = height;

            ISplineTemplatePoint control = leg.Points[0].TemplatePoint;
            AddPoint(control, control.Position + (ground - start.Position), 0f);
            if (wait)
                AddPoint(start, ground, 0f);

            float time = wait ? TakeoffDelaySeconds : 0f;
            AddPoint(start, ground, time, SplineEvent.TakeoffStart, lift ? null : start.Delay);
            if (lift)
            {
                AddPoint(start, ground, time + LiftStartSeconds);
                AddPoint(start, start.Position, time + LiftEndSeconds);

                time += TakeoffDurationSeconds;
                AddPoint(start, start.Position, time, SplineEvent.TakeoffEnd, start.Delay);
            }

            return time;
        }

        private void AddLanding(ISpline leg, float time, MultiSplineFlags flags, float height)
        {
            ISplineTemplatePoint end = leg.Points[^2].TemplatePoint;
            ISplineTemplatePoint control = leg.Points[^1].TemplatePoint;
            Vector3 shift = Vector3.Zero;
            if (flags.HasFlag(MultiSplineFlags.Landing))
            {
                AddTablePoint(end, time, SplineEvent.LandingStart);

                var ground = new Vector3(end.Position.X, height, end.Position.Z);

                time += end.Delay ?? 0f;
                AddPoint(end, ground, time + TouchdownSeconds);

                time += LandingDurationSeconds;
                AddPoint(end, ground, time, SplineEvent.LandingEnd);

                shift = ground - end.Position;
            }
            else
                AddTablePoint(end, time);

            AddPoint(control, control.Position + shift, time);
        }

        private void AddPoint(ISplineTemplatePoint source, Vector3 position, float time,
            SplineEvent eventId = SplineEvent.None, float? delay = null)
        {
            Points.Add(new SplineTemplatePoint
            {
                Position  = position,
                Rotation  = source.Rotation,
                FrameTime = time,
                Delay     = delay,
                EventId   = eventId
            });
        }
    }
}
