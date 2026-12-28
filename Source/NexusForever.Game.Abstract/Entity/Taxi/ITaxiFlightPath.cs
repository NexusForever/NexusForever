using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Entity.Taxi
{
    public interface ITaxiFlightPath
    {
        IReadOnlyList<ITaxiFlightPathLeg> Legs { get; }
        TaxiNodeEntry SourceNode { get; }
        TaxiNodeEntry DestinationNode { get; }
        ulong Fare { get; }

        /// <summary>
        /// Resolve and price an ordered chain of taxi routes.
        /// </summary>
        bool TryInitialise(IReadOnlyList<uint> routeIds);
    }
}
