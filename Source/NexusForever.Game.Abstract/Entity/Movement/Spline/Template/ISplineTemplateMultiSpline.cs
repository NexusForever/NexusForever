using NexusForever.Game.Static.Entity.Movement.Spline;

namespace NexusForever.Game.Abstract.Entity.Movement.Spline.Template
{
    public interface ISplineTemplateMultiSpline : ISplineTemplate
    {
        /// <summary>
        /// Combine ordered table splines into one timeline with frame times in seconds.
        /// </summary>
        void Initialise(List<ushort> splineIds, float speed, MultiSplineFlags flags = MultiSplineFlags.None,
            float takeoffLocationHeight = 0f, float landingLocationHeight = 0f);
    }
}
