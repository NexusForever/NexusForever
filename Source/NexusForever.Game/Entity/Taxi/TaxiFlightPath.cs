using NexusForever.Game.Abstract.Entity.Taxi;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Entity.Taxi
{
    public class TaxiFlightPath : ITaxiFlightPath
    {
        public IReadOnlyList<ITaxiFlightPathLeg> Legs { get; private set; } = [];
        public TaxiNodeEntry SourceNode => Legs.Count == 0 ? null : Legs[0].Source;
        public TaxiNodeEntry DestinationNode => Legs.Count == 0 ? null : Legs[^1].Destination;
        public ulong Fare { get; private set; }

        #region Dependency Injection

        private readonly IFactory<ITaxiFlightPathLeg> legFactory;

        public TaxiFlightPath(
            IFactory<ITaxiFlightPathLeg> legFactory)
        {
            this.legFactory = legFactory;
        }

        #endregion

        /// <summary>
        /// Resolve and price an ordered chain of taxi routes.
        /// </summary>
        public bool TryInitialise(IReadOnlyList<uint> routeIds)
        {
            if (Legs.Count != 0)
                throw new InvalidOperationException("TaxiFlightPath already initialised!");

            if (routeIds.Count == 0)
                return false;

            var legs = new ITaxiFlightPathLeg[routeIds.Count];
            TaxiNodeEntry previousDestination = null;
            ulong fare = 0;

            for (int i = 0; i < routeIds.Count; i++)
            {
                ITaxiFlightPathLeg leg = legFactory.Resolve();
                if (!leg.TryInitialise(routeIds[i], previousDestination))
                    return false;

                legs[i] = leg;
                fare += leg.Fare;
                previousDestination = leg.Destination;
            }

            Legs = Array.AsReadOnly(legs);
            Fare = fare;

            return true;
        }
    }
}
