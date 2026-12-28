using System.Collections.Frozen;
using NexusForever.Game.Abstract.Entity.Movement.Spline;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Entity.Movement.Spline
{
    public class SplineManager : ISplineManager
    {
        private FrozenDictionary<uint, Spline2NodeEntry[]> nodes;

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public SplineManager(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public void Initialise()
        {
            nodes = gameTableManager.Spline2Node.Entries
                .GroupBy(node => node.SplineId)
                .ToFrozenDictionary(group => group.Key,
                    group => group.OrderBy(node => node.Ordinal).ToArray());
        }

        /// <summary>
        /// Returns the table nodes for a spline in ordinal order.
        /// </summary>
        public IEnumerable<Spline2NodeEntry> GetNodes(uint splineId)
        {
            return nodes.TryGetValue(splineId, out var entries) ? entries : [];
        }
    }
}
