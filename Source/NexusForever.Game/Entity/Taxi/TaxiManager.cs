using System.Numerics;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Taxi;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Taxi;
using NexusForever.Game.Static.Reputation;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Entity.Taxi
{
    public class TaxiManager : ITaxiManager
    {
        /// <summary>
        /// Distance in units at which a taxi kiosk is discovered by walking past it.
        /// </summary>
        private const float DiscoveryRange = 30f;
        private const float KioskRange     = 15f;

        private IPlayer player;
        private readonly HashSet<uint> taxiNodes = [];
        private readonly HashSet<uint> unsavedTaxiNodes = [];

        private readonly HashSet<IWorldEntity> kiosks = [];
        private readonly UpdateTimer discoveryTimer = new(TimeSpan.FromSeconds(2), false);

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public TaxiManager(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        /// <summary>
        /// Create a new <see cref="ITaxiManager"/> from existing <see cref="CharacterModel"/> database model.
        /// </summary>
        public void Initialise(IPlayer owner, CharacterModel model)
        {
            if (player != null)
                throw new InvalidOperationException("TaxiManager already initialised!");

            player = owner;

            foreach (CharacterTaxiNodeModel taxiNodeModel in model.TaxiNode)
                taxiNodes.Add(taxiNodeModel.TaxiNodeId);
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            discoveryTimer.Update(lastTick);
            if (!discoveryTimer.HasElapsed)
                return;

            discoveryTimer.Reset();
            foreach (IWorldEntity kiosk in kiosks)
                DiscoverTaxiNode(kiosk);
        }

        public void Save(CharacterContext context)
        {
            foreach (uint taxiNodeId in unsavedTaxiNodes)
            {
                context.Add(new CharacterTaxiNodeModel
                {
                    Id         = player.CharacterId,
                    TaxiNodeId = (ushort)taxiNodeId
                });
            }

            unsavedTaxiNodes.Clear();
        }

        /// <summary>
        /// Send the discovered taxi nodes to the client.
        /// </summary>
        public void SendInitialPackets()
        {
            player.Session.EnqueueMessageEncrypted(new ServerFlightPathUpdate
            {
                TaxiNodeIds = taxiNodes.ToList()
            });
        }

        /// <summary>
        /// Add tracked <see cref="IWorldEntity"/> that is in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        public void AddVisible(IWorldEntity kiosk)
        {
            if (kiosks.Add(kiosk))
                discoveryTimer.Resume();
        }

        /// <summary>
        /// Remove tracked <see cref="IWorldEntity"/> that is no longer in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        public void RemoveVisible(IWorldEntity kiosk)
        {
            if (kiosks.Remove(kiosk) && kiosks.Count == 0)
                discoveryTimer.Pause();
        }

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        public void OnRemoveFromMap()
        {
            kiosks.Clear();
            discoveryTimer.Pause();
        }

        /// <summary>
        /// Discover the supplied taxi node, the taxi map offers routes through it from now on.
        /// </summary>
        public void DiscoverTaxiNode(IWorldEntity kiosk)
        {
            if (player.IsLoading)
                return;

            if (!kiosks.Contains(kiosk) || !IsInRange(kiosk, DiscoveryRange))
                return;

            TaxiNodeEntry nodeEntry = gameTableManager.TaxiNode.GetEntry(kiosk.CreatureInfo?.Entry?.TaxiNodeId ?? 0);
            if (nodeEntry == null)
                return;

            WorldLocation2Entry destinationEntry = gameTableManager.WorldLocation2.GetEntry(nodeEntry.WorldLocation2Id);
            if (destinationEntry == null)
                return;

            if (player.Map.Entry.Id != destinationEntry.WorldId)
                return;

            DiscoverTaxiNode(nodeEntry);
        }

        private void DiscoverTaxiNode(TaxiNodeEntry entry)
        {
            if (!IsDiscoverable(entry) || IsUnlocked(entry))
                return;

            if (!taxiNodes.Add(entry.Id))
                return;

            unsavedTaxiNodes.Add(entry.Id);

            player.Session.EnqueueMessageEncrypted(new ServerTaxiNodeUnlock
            {
                TaxiNodeId = (ushort)entry.Id
            });
        }

        private bool IsUnlocked(TaxiNodeEntry entry)
        {
            if ((entry.Flags & TaxiNodeFlags.AlwaysUnlocked) != 0)
                return true;

            if (entry.AutoUnlockLevel != 0 && player.Level >= entry.AutoUnlockLevel)
                return true;

            return taxiNodes.Contains(entry.Id);
        }

        private bool IsDiscoverable(TaxiNodeEntry entry)
        {
            if (!IsTaxiNodeAvailable(entry))
                return false;

            return (entry.Flags & (TaxiNodeFlags.AlwaysUnlocked | TaxiNodeFlags.Hidden | TaxiNodeFlags.LocalNetwork)) == 0;
        }

        /// <summary>
        /// Validate the entire flight for the owner <see cref="IPlayer"/>.
        /// </summary>
        public bool CanFly(ITaxiFlightPath flightPath)
        {
            if (player.IsLoading || player.Map?.Entry == null)
                return false;

            if (flightPath == null || flightPath.Legs.Count == 0)
                return false;

            TaxiNodeEntry sourceEntry = flightPath.SourceNode;
            if (!IsTaxiNodeAvailable(sourceEntry)
                || !IsNearTaxiNode(sourceEntry.Id, KioskRange))
                return false;

            // hidden nodes can be traversed but cannot be selected as endpoints
            if ((sourceEntry.Flags & TaxiNodeFlags.Hidden) != 0
                || (flightPath.DestinationNode.Flags & TaxiNodeFlags.Hidden) != 0)
                return false;

            WorldLocation2Entry sourceLocationEntry = gameTableManager.WorldLocation2.GetEntry(sourceEntry.WorldLocation2Id);
            if (sourceLocationEntry == null)
                return false;

            if (sourceLocationEntry.WorldId != player.Map.Entry.Id)
                return false;

            bool localNetwork = (sourceEntry.Flags & TaxiNodeFlags.LocalNetwork) != 0;
            bool transfer     = sourceEntry.FlightPathTypeEnum == FlightPathType.Transfer;

            // local networks and transfers only support direct flights
            if ((localNetwork || transfer) && flightPath.Legs.Count != 1)
                return false;

            // local networks offer direct neighbours without permanently unlocking the nodes
            if (!localNetwork && !IsUnlocked(sourceEntry))
                return false;

            HashSet<uint> visited = [sourceEntry.Id];
            foreach (ITaxiFlightPathLeg leg in flightPath.Legs)
            {
                TaxiNodeEntry legEntry = leg.Destination;
                if (!CanTraverse(legEntry, sourceEntry))
                    return false;

                if (!visited.Add(legEntry.Id))
                    return false;

                WorldLocation2Entry legLocationEntry = gameTableManager.WorldLocation2.GetEntry(legEntry.WorldLocation2Id);
                if (legLocationEntry == null)
                    return false;

                bool changesWorld = legLocationEntry.WorldId != sourceLocationEntry.WorldId;
                if (changesWorld != transfer)
                    return false;
            }

            return true;
        }

        private bool CanTraverse(TaxiNodeEntry node, TaxiNodeEntry source)
        {
            if (!IsTaxiNodeAvailable(node))
                return false;

            if (node.FlightPathTypeEnum != source.FlightPathTypeEnum)
                return false;

            if (node.FlightPathTypeEnum == FlightPathType.Local && (node.Flags & TaxiNodeFlags.LocalNetwork) != 0)
                return (source.Flags & TaxiNodeFlags.LocalNetwork) != 0;

            return IsUnlocked(node);
        }

        private bool IsNearTaxiNode(uint taxiNodeId, float range)
        {
            foreach (IWorldEntity kiosk in kiosks)
            {
                if (kiosk.CreatureInfo?.Entry?.TaxiNodeId == taxiNodeId
                    && IsInRange(kiosk, range))
                    return true;
            }

            return false;
        }

        private bool IsInRange(IWorldEntity kiosk, float range)
        {
            if (player.Map == null)
                return false;

            // in theory should never happen...
            if (player.Map != kiosk.Map)
                return false;

            return Vector3.DistanceSquared(kiosk.Position, player.Position) <= range * range;
        }

        private bool IsTaxiNodeAvailable(TaxiNodeEntry entry)
        {
            if (entry.TaxiNodeTypeEnum is not (TaxiNodeType.TaxiAndRapidTransport or TaxiNodeType.TaxiOnly))
                return false;

            if (entry.FlightPathTypeEnum is not (FlightPathType.Local or FlightPathType.Transfer))
                return false;

            return entry.TaxiNodeFactionEnum switch
            {
                TaxiNodeFaction.Neutral  => true,
                TaxiNodeFaction.Exile    => player.Faction1 == Faction.Exile,
                TaxiNodeFaction.Dominion => player.Faction1 == Faction.Dominion,
                _                        => false
            };
        }
    }
}
