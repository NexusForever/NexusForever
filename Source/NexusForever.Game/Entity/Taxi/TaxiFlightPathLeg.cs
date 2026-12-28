using NexusForever.Game.Abstract.Entity.Taxi;
using NexusForever.Game.Static.Entity.Taxi;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Entity.Taxi
{
    public class TaxiFlightPathLeg : ITaxiFlightPathLeg
    {
        private const uint TaxiFareFormulaId = 952;

        public TaxiRouteEntry Route { get; private set; }
        public TaxiNodeEntry Source { get; private set; }
        public TaxiNodeEntry Destination { get; private set; }
        public ulong Fare { get; private set; }

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public TaxiFlightPathLeg(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        /// <summary>
        /// Resolve and price one route, checking that it starts at the previous destination when supplied.
        /// </summary>
        public bool TryInitialise(uint routeId, TaxiNodeEntry previousDestination = null)
        {
            if (Route != null)
                throw new InvalidOperationException("TaxiFlightPathLeg already initialised!");

            TaxiRouteEntry route = gameTableManager.TaxiRoute.GetEntry(routeId);
            if (route == null)
                return false;

            TaxiNodeEntry source = previousDestination ?? gameTableManager.TaxiNode.GetEntry(route.TaxiNodeIdSource);
            if (source == null || source.Id != route.TaxiNodeIdSource)
                return false;

            TaxiNodeEntry destination = gameTableManager.TaxiNode.GetEntry(route.TaxiNodeIdDestination);
            if (destination == null)
                return false;

            // transfers bypass the flight map and retain the route's listed price.
            uint fare = route.Price;
            if (source.FlightPathTypeEnum != FlightPathType.Transfer)
            {
                GameFormulaEntry formula = gameTableManager.GameFormula.GetEntry(TaxiFareFormulaId);
                if (formula == null)
                    return false;

                // client truncates each leg before summing the fare.
                fare = (uint)(destination.ContentTier * formula.Datafloat0 * destination.ContentTier);
            }

            Route       = route;
            Source      = source;
            Destination = destination;
            Fare        = fare;

            return true;
        }
    }
}
