using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Trigger;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Instance.LiveEvent.ProtostarSuperMall
{
    [ScriptFilterOwnerId(679)]
    public class ProtostarSuperMallEventScript : IPublicEventScript, IUpdate, IOwnedScript<IPublicEvent>
    {
        private IPublicEvent publicEvent;
        private IMapInstance mapInstance;

        private uint gatherMarkerGuid;
        private uint gatherMarketTriggerGuid;

        private Queue<PublicEventPhase> randomEvents = [];

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;
        private readonly IScriptEventManager scriptEventManager;
        private readonly IScriptEventFactory scriptEventFactory;

        public ProtostarSuperMallEventScript(
            IGameTableManager gameTableManager,
            IScriptEventManager scriptEventManager,
            IScriptEventFactory scriptEventFactory)
        {
            this.gameTableManager   = gameTableManager;
            this.scriptEventManager = scriptEventManager;
            this.scriptEventFactory = scriptEventFactory;
        }

        #endregion

        /// <summary>
        /// Invoked when <see cref="IScript"/> is loaded.
        /// </summary>
        public void OnLoad(IPublicEvent owner)
        {
            publicEvent = owner;
            mapInstance = publicEvent.Map as IMapInstance;

            publicEvent.SetPhase(PublicEventPhase.GatherMarkerMallGreeter);

            ChooseRandomEvents();
        }


        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            scriptEventManager.Update(lastTick);
        }

        /// <summary>
        /// Invoked when a <see cref="IGridEntity"/> is added to the map the public event is on.
        /// </summary>
        public void OnAddToMap(IGridEntity entity)
        {
            switch (entity)
            {
                case IWorldEntity worldEntity:
                    OnAddToMapWorldEntity(worldEntity);
                    break;
                case IWorldLocationVolumeGridTriggerEntity worldLocationEntity:
                    OnAddToMapWorldLocationEntity(worldLocationEntity);
                    break;
            }
        }

        private void OnAddToMapWorldEntity(IWorldEntity worldEntity)
        {
            switch ((PublicEventCreature)worldEntity.CreatureId)
            {
                case PublicEventCreature.GatherMarkerAutoMaina:
                case PublicEventCreature.GatherMarkerDoorbuster:
                case PublicEventCreature.GatherMarkerBatteriesNotIncluded:
                case PublicEventCreature.GatherMarkerFerrisWheel:
                case PublicEventCreature.GatherMarkerBuyOneGetOne:
                case PublicEventCreature.GatherMarkerGiftTowerCentre:
                case PublicEventCreature.GatherMarkerFireSale:
                case PublicEventCreature.GatherMarketMainEvent:
                case PublicEventCreature.GatherMarkerShopTillYouDrop:
                case PublicEventCreature.GatherMarkerMallGreeter:
                case PublicEventCreature.GatherMarker:
                    gatherMarkerGuid = worldEntity.Guid;
                    break;
                case PublicEventCreature.DoorAutoMaina:
                case PublicEventCreature.DoorBatteriesNotIncluded:
                case PublicEventCreature.DoorShopTillYouDrop:
                case PublicEventCreature.Door when worldEntity.ActivePropId != 6758645:
                case PublicEventCreature.DoorBuyOneGetOne:
                case PublicEventCreature.DoorFireSale:
                case PublicEventCreature.DoorMain:
                {
                    if (worldEntity is IDoorEntity door)
                        door.OpenDoor();
                    break;
                }
            }
        }

        private void OnAddToMapWorldLocationEntity(IWorldLocationVolumeGridTriggerEntity worldLocationEntity)
        {
            switch (worldLocationEntity.Entry.Id)
            {
                case 48958:
                case 48965:
                case 49011:
                case 49035:
                case 49063:
                case 49064:
                case 49065:
                case 49113:
                case 49187:
                case 49197:
                case 49199:
                case 49273:
                case 49280:
                    gatherMarketTriggerGuid = worldLocationEntity.Guid;
                    break;
            }
        }

        /// <summary>
        /// Invoked when a <see cref="IGridEntity"/> is removed from the map the public event is on.
        /// </summary>
        public void OnRemoveFromMap(IGridEntity entity)
        {
            switch (entity)
            {
                case IWorldEntity worldEntity:
                    OnRemoveFromMapWorldEntity(worldEntity);
                    break;
                case IWorldLocationVolumeGridTriggerEntity worldLocationEntity:
                    OnRemoveFromMapWorldLocationEntity(worldLocationEntity);
                    break;
            }
        }

        private void OnRemoveFromMapWorldEntity(IWorldEntity worldEntity)
        {
            switch ((PublicEventCreature)worldEntity.CreatureId)
            {
                case PublicEventCreature.GatherMarkerAutoMaina:
                case PublicEventCreature.GatherMarkerDoorbuster:
                case PublicEventCreature.GatherMarkerBatteriesNotIncluded:
                case PublicEventCreature.GatherMarkerFerrisWheel:
                case PublicEventCreature.GatherMarkerBuyOneGetOne:
                case PublicEventCreature.GatherMarkerGiftTowerCentre:
                case PublicEventCreature.GatherMarkerFireSale:
                case PublicEventCreature.GatherMarketMainEvent:
                case PublicEventCreature.GatherMarkerShopTillYouDrop:
                case PublicEventCreature.GatherMarkerMallGreeter:
                case PublicEventCreature.GatherMarker:
                    gatherMarkerGuid = 0;
                    break;
            }
        }

        private void OnRemoveFromMapWorldLocationEntity(IWorldLocationVolumeGridTriggerEntity worldLocationEntity)
        {
            switch (worldLocationEntity.Entry.Id)
            {
                case 48958:
                case 48965:
                case 49011:
                case 49035:
                case 49063:
                case 49064:
                case 49065:
                case 49113:
                case 49187:
                case 49197:
                case 49199:
                case 49273:
                case 49280:
                    gatherMarketTriggerGuid = 0;
                    break;
            }
        }

        /// <summary>
        /// Invoked when the public event phase changes.
        /// </summary>
        public void OnPublicEventPhase(uint phase)
        {
            switch ((PublicEventPhase)phase)
            {
                case PublicEventPhase.GatherMarkerMallGreeter:
                    OnPhaseGatherMarkerMallGreeter();
                    break;
                case PublicEventPhase.GatherFireSale:
                    OnPhaseGatherFireSale();
                    break;
                case PublicEventPhase.GatherBatteriesNotIncluded:
                    OnPhaseGatherBatteriesNotIncluded();
                    break;
                case PublicEventPhase.GatherChainStore:
                    OnPhaseGatherChainStore();
                    break;
                case PublicEventPhase.GatherDoorbuster:
                    OnPhaseGatherDoorbuster();
                    break;
                case PublicEventPhase.GatherShopTillYouDrop:
                    OnPhaseGatherShopTillYouDrop();
                    break;
                case PublicEventPhase.GatherGiftTowerCentre:
                    OnPhaseGatherGiftTowerCentre();
                    break;
                case PublicEventPhase.GatherBuyOneGetOne:
                    OnPhaseGatherBuyOneGetOne();
                    break;
                case PublicEventPhase.GatherAutoMaina:
                    OnPhaseGatherAutoMaina();
                    break;
                case PublicEventPhase.GatherFerrisWheel:
                    OnPhaseGatherFerrisWheel();
                    break;
                case PublicEventPhase.GatherBargainBasement:
                    OnPhaseGatherBargainBasement();
                    break;
                case PublicEventPhase.GatherSlashingPrices:
                    OnPhaseGatherSlashingPrices();
                    break;
                case PublicEventPhase.GatherMainEvent:
                    OnPhaseGatherMainEvent();
                    break;
                // TESTING
                case PublicEventPhase.FireSale:
                case PublicEventPhase.BatteriesNotIncluded:
                case PublicEventPhase.ChainStore:
                case PublicEventPhase.Doorbuster:
                case PublicEventPhase.ShopTillYouDrop:
                case PublicEventPhase.GiftTowerCentre:
                case PublicEventPhase.BuyOneGetOne:
                case PublicEventPhase.AutoMaina:
                case PublicEventPhase.FerrisWheel:
                case PublicEventPhase.BargainBasement:
                case PublicEventPhase.SlashingPrices:
                    ChooseNextEvent(TimeSpan.FromSeconds(5));
                    break;
            }
        }

        private void SpawnGatherTrigger(uint worldLocationId, uint objectId)
        {
            var triggerEntity = publicEvent.CreateEntity<IWorldLocationVolumeGridTriggerEntity>();
            triggerEntity.Initialise(worldLocationId, objectId);

            WorldLocation2Entry worldLocationEntry = gameTableManager.WorldLocation2.GetEntry(worldLocationId);
            triggerEntity.AddToMap(mapInstance, new Vector3(worldLocationEntry.Position0, worldLocationEntry.Position1, worldLocationEntry.Position2));
        }

        private void OnPhaseGatherMarkerMallGreeter()
        {
            publicEvent.SetObjectiveDynamicMax(PublicEventObjective.GatherMarkerMallGreeter, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49197, 7993);
        }

        private void OnPhaseGatherFireSale()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherFireSale, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49065, 7978);
        }

        private void OnPhaseGatherBatteriesNotIncluded()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherBatteriesNotIncluded, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49011, 7973);
        }

        private void OnPhaseGatherChainStore()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherChainStore, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49273, 8002);
        }

        private void OnPhaseGatherDoorbuster()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherDoorbuster, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(48965, 7956);
        }

        private void OnPhaseGatherShopTillYouDrop()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherShopTillYouDrop, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49187, 7986);
        }

        private void OnPhaseGatherGiftTowerCentre()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherGiftTowerCentre, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49064, 7977);
        }

        private void OnPhaseGatherBuyOneGetOne()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherBuyOneGetOne, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49063, 7976);
        }

        private void OnPhaseGatherAutoMaina()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherAutoMaina, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(48958, 7952);
        }

        private void OnPhaseGatherFerrisWheel()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherFerrisWheel, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49035, 7975);
        }

        private void OnPhaseGatherBargainBasement()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherBargainBasement, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49199, 7995);
        }

        private void OnPhaseGatherSlashingPrices()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherSlashingPrices, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49280, 8003);
        }

        private void OnPhaseGatherMainEvent()
        {
            publicEvent.ActivateObjective(PublicEventObjective.GatherMainEvent, mapInstance.PlayerManager.GetPlayerCount());
            SpawnGatherTrigger(49113, 7983);
        }

        /// <summary>
        /// Invoked when the <see cref="IPublicEventObjective"/> status changes.
        /// </summary>
        public void OnPublicEventObjectiveStatus(IPublicEventObjective objective)
        {
            if (objective.Status != PublicEventStatus.Succeeded)
                return;

            switch ((PublicEventObjective)objective.Entry.Id)
            {
                case PublicEventObjective.GatherMarkerMallGreeter:
                {
                    RemoveGatherMarkerAndTrigger();
                    ChooseNextEvent(TimeSpan.FromSeconds(5));
                    break;
                }
                case PublicEventObjective.GatherAutoMaina:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.AutoMaina);
                    break;
                }
                case PublicEventObjective.GatherDoorbuster:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.Doorbuster);
                    break;
                }
                case PublicEventObjective.GatherBatteriesNotIncluded:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.BatteriesNotIncluded);
                    break;
                }
                case PublicEventObjective.GatherFerrisWheel:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.FerrisWheel);
                    break;
                }
                case PublicEventObjective.GatherBuyOneGetOne:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.BuyOneGetOne);
                    break;
                }
                case PublicEventObjective.GatherGiftTowerCentre:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.GiftTowerCentre);
                    break;
                }
                case PublicEventObjective.GatherFireSale:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.FireSale);
                    break;
                }
                case PublicEventObjective.GatherMainEvent:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.MainEvent);
                    break;
                }
                case PublicEventObjective.GatherShopTillYouDrop:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.ShopTillYouDrop);
                    break;
                }
                case PublicEventObjective.GatherBargainBasement:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.BargainBasement);
                    break;
                }
                case PublicEventObjective.GatherChainStore:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.ChainStore);
                    break;
                }
                case PublicEventObjective.GatherSlashingPrices:
                {
                    RemoveGatherMarkerAndTrigger();
                    publicEvent.SetPhase(PublicEventPhase.SlashingPrices);
                    break;
                }
            }
        }

        private void RemoveGatherMarkerAndTrigger()
        {
            var triggerEntity = mapInstance.GetEntity<IWorldLocationVolumeGridTriggerEntity>(gatherMarketTriggerGuid);
            triggerEntity?.RemoveFromMap();

            var gatherRing = mapInstance.GetEntity<IWorldEntity>(gatherMarkerGuid);
            gatherRing?.RemoveFromMap();
        }

        private void ChooseRandomEvents()
        {
            // TESTING: deliberately not random
            randomEvents.Enqueue(PublicEventPhase.GatherFireSale);
            randomEvents.Enqueue(PublicEventPhase.GatherBatteriesNotIncluded);
            randomEvents.Enqueue(PublicEventPhase.GatherChainStore);
            randomEvents.Enqueue(PublicEventPhase.GatherDoorbuster);
            randomEvents.Enqueue(PublicEventPhase.GatherShopTillYouDrop);
            randomEvents.Enqueue(PublicEventPhase.GatherGiftTowerCentre);
            randomEvents.Enqueue(PublicEventPhase.GatherBuyOneGetOne);
            randomEvents.Enqueue(PublicEventPhase.GatherAutoMaina);
            randomEvents.Enqueue(PublicEventPhase.GatherFerrisWheel);
            randomEvents.Enqueue(PublicEventPhase.GatherBargainBasement);
            randomEvents.Enqueue(PublicEventPhase.GatherSlashingPrices);
        }

        private void ChooseNextEvent(TimeSpan delay)
        {
            PublicEventPhase phase;
            if (randomEvents.Count == 0)
                phase = PublicEventPhase.GatherMainEvent;
            else
                phase = randomEvents.Dequeue();

            var @event = scriptEventFactory.CreateEvent<PublicEventPhaseEvent<PublicEventPhase>>();
            @event.Initialise(publicEvent, phase);

            scriptEventManager.EnqueueEvent(delay, @event);
        }
    }
}
