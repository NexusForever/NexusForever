using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Taxi;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;
using NexusForever.Shared;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity.Player
{
    /// <summary>
    /// Taxi kiosk flights and shuttles, the player pays for the route and is moved to the destination of its last leg.
    /// </summary>
    /// <remarks>
    /// Retail flew the player along the route splines, for now the player is teleported to the destination.
    /// </remarks>
    public class ClientTaxiFlightHandler : IMessageHandler<IWorldSession, ClientTaxiFlight>
    {
        private const int MaxRouteLength = 30;

        #region Dependency Injection

        private readonly ILogger<ClientTaxiFlightHandler> log;
        private readonly IGameTableManager gameTableManager;
        private readonly IFactory<ITaxiFlightPath> flightPathFactory;

        public ClientTaxiFlightHandler(
            ILogger<ClientTaxiFlightHandler> log,
            IGameTableManager gameTableManager,
            IFactory<ITaxiFlightPath> flightPathFactory)
        {
            this.log               = log;
            this.gameTableManager  = gameTableManager;
            this.flightPathFactory = flightPathFactory;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientTaxiFlight taxiFlight)
        {
            IPlayer player = session.Player;
            if (taxiFlight.Route.Count == 0
                || taxiFlight.Route.Count > MaxRouteLength)
                return;

            ITaxiFlightPath flightPath = flightPathFactory.Resolve();
            if (!flightPath.TryInitialise(taxiFlight.Route))
            {
                log.LogWarning($"Taxi request from {player.Name} refused, route {string.Join(",", taxiFlight.Route)} could not be resolved or priced.");
                return;
            }

            if (!player.TaxiManager.CanFly(flightPath))
            {
                log.LogWarning($"Taxi request from {player.Name} refused, route {string.Join(",", taxiFlight.Route)} is not a valid route.");
                return;
            }

            WorldLocation2Entry location = gameTableManager.WorldLocation2.GetEntry(flightPath.DestinationNode.WorldLocation2Id);
            if (location == null)
            {
                log.LogWarning($"Taxi request from {player.Name} refused, node {flightPath.DestinationNode.Id} has no valid world location.");
                return;
            }

            // TODO: replace this with multispline launch
            if (!player.CanTeleport())
                return;

            if (!player.CurrencyManager.CanAfford(CurrencyType.Credits, flightPath.Fare))
                return;

            player.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, flightPath.Fare);

            var rotation = new Quaternion(location.Facing0, location.Facing1, location.Facing2, location.Facing3);
            player.Rotation = rotation.ToEuler();
            player.TeleportTo((ushort)location.WorldId, location.Position0, location.Position1, location.Position2);
        }
    }
}
