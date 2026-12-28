using System.Numerics;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Entity.Movement.Spline;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Template;
using NexusForever.Game.Static.Entity.Movement.Command;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Command;

namespace NexusForever.Game.Entity.Movement.Command.Position
{
    public class PositionMultiSplineCommand : IPositionCommand
    {
        public EntityCommand Command => EntityCommand.SetPositionMultiSpline;
        public bool IsFinalised => spline.IsFinalised;

        private List<uint> splineIds;
        private float speed;
        private MultiSplineFlags flags;
        private float takeoffLocationHeight;
        private float landingLocationHeight;

        private IPositionCommandGroup positionCommandGroup;
        private Action<SplineEvent> onEvent;

        private int nextPoint = 1;

        #region Dependency Injection

        private readonly ISplineTemplateMultiSpline template;
        private readonly ISpline spline;

        public PositionMultiSplineCommand(
            ISplineTemplateMultiSpline template,
            ISpline spline)
        {
            this.template = template;
            this.spline   = spline;
        }

        #endregion

        public void Initialise(IPositionCommandGroup positionCommandGroup, List<ushort> splineIds, SplineMode mode, float speed,
            MultiSplineFlags flags, float takeoffLocationHeight, float landingLocationHeight, Action<SplineEvent> onEvent)
        {
            if (onEvent != null && mode != SplineMode.OneShot)
                throw new ArgumentException("Point callbacks require a forward one-shot spline.", nameof(mode));

            // match the precision of the packed speed used by the client.
            speed = (float)(Half)speed;

            template.Initialise(splineIds, speed, flags, takeoffLocationHeight, landingLocationHeight);
            spline.Initialise(template, mode, -1f, 0f);

            this.positionCommandGroup  = positionCommandGroup;
            this.splineIds             = splineIds.ConvertAll(id => (uint)id);
            this.speed                 = speed;
            this.flags                 = flags;
            this.takeoffLocationHeight = takeoffLocationHeight;
            this.landingLocationHeight = landingLocationHeight;
            this.onEvent               = onEvent;
        }

        public void Update(double lastTick)
        {
            if (IsFinalised)
                return;

            spline.Update(lastTick);

            if (onEvent != null)
                DispatchPointEvents();
        }

        private void DispatchPointEvents()
        {
            while (nextPoint < template.Points.Count - 1)
            {
                ISplineTemplatePoint point = template.Points[nextPoint];
                if (!IsFinalised && point.FrameTime > spline.Elapsed)
                    break;

                nextPoint++;
                if (point.EventId == SplineEvent.None)
                    continue;

                onEvent(point.EventId);

                // this is probably shouldn't happen but is here incase a callback sets a new position command
                if (positionCommandGroup.Command != this)
                    return;
            }
        }

        public INetworkEntityCommand GetNetworkEntityCommand()
        {
            return new NetworkEntityCommand
            {
                Command = Command,
                Model   = new SetPositionMultiSplineCommand
                {
                    SplineIds             = splineIds,
                    Speed                 = speed,
                    TakeoffLocationHeight = takeoffLocationHeight,
                    LandingLocationHeight = landingLocationHeight,
                    Mode                  = spline.Mode.Mode,
                    Offset                = (uint)(spline.Elapsed * 1000d),
                    MultiSplineFlags      = (uint)flags
                }
            };
        }

        /// <summary>
        /// Returns the current <see cref="Vector3"/> position for the entity command.
        /// </summary>
        public Vector3 GetPosition()
        {
            return spline.GetPosition();
        }

        /// <summary>
        /// Returns the current <see cref="Vector3"/> rotation for the entity command.
        /// </summary>
        /// <remarks>
        /// This is used to calculate the direction of travel for movement commands.
        /// </remarks>
        public Vector3 GetRotation()
        {
            return spline.GetRotation();
        }
    }
}
