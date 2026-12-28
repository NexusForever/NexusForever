using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Entity.Taxi
{
    public interface ITaxiFlightPathLeg
    {
        TaxiRouteEntry Route { get; }
        TaxiNodeEntry Source { get; }
        TaxiNodeEntry Destination { get; }
        ulong Fare { get; }

        /// <summary>
        /// Resolve and price one route, checking that it starts at the previous destination when supplied.
        /// </summary>
        bool TryInitialise(uint routeId, TaxiNodeEntry previousDestination = null);
    }
}
