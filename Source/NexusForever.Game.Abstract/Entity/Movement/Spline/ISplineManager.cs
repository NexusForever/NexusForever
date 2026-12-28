using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Entity.Movement.Spline
{
    public interface ISplineManager
    {
        void Initialise();

        /// <summary>
        /// Returns the table nodes for a spline in ordinal order.
        /// </summary>
        IEnumerable<Spline2NodeEntry> GetNodes(uint splineId);
    }
}
