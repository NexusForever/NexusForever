using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Taxi;
using NexusForever.Game.Abstract.Entity.Trigger;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Entity.Creature;
using NexusForever.Game.Entity.Movement;
using NexusForever.Game.Entity.Stat;
using NexusForever.Game.Entity.Taxi;
using NexusForever.Game.Entity.Trigger;
using NexusForever.Game.Guild;
using NexusForever.Shared;

namespace NexusForever.Game.Entity
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameEntity(this IServiceCollection sc)
        {
            sc.AddGameEntityMovement();
            sc.AddGameEntityStat();

            sc.AddTransient<IEntityFactory, EntityFactory>();
            sc.AddTransient<INonPlayerEntity, NonPlayerEntity>();
            sc.AddTransient<IChestEntity, ChestEntity>();
            sc.AddTransient<IDestructibleEntity, DestructibleEntity>();
            sc.AddTransient<IVehicleEntity, VehicleEntity>();
            sc.AddTransient<IDoorEntity, DoorEntity>();
            sc.AddTransient<IHarvestUnitEntity, HarvestUnitEntity>();
            sc.AddTransient<ICorpseUnitEntity, CorpseUnitEntity>();
            sc.AddTransient<IMountEntity, MountEntity>();
            sc.AddTransient<ICollectableUnitEntity, CollectableUnitEntity>();
            sc.AddTransient<ITaxiEntity, TaxiEntity>();
            sc.AddTransient<ISimpleEntity, SimpleEntity>();
            sc.AddTransient<IPlatformEntity, PlatformEntity>();
            sc.AddTransient<IMailboxEntity, MailboxEntity>();
            sc.AddTransient<IAiTurretEntity, AiTurretEntity>();
            sc.AddTransient<IInstancePortalEntity, InstancePortalEntity>();
            sc.AddTransient<IPlugEntity, PlugEntity>();
            sc.AddTransient<IResidenceEntity, ResidenceEntity>();
            sc.AddTransient<IStructuredPlugEntity, StructuredPlugEntity>();
            sc.AddTransient<IPinataLootEntity, PinataLootEntity>();
            sc.AddTransient<IBindPointEntity, BindPointEntity>();
            sc.AddTransient<IPlayer, Player>();
            sc.AddTransient<IHiddenEntity, HiddenEntity>();
            sc.AddTransient<ITriggerEntity, TriggerEntity>();
            sc.AddTransient<IGhostEntity, GhostEntity>();
            sc.AddTransient<IPetEntity, PetEntity>();
            sc.AddTransient<IEsperPetEntity, EsperPetEntity>();
            sc.AddTransient<IWorldUnitEntity, WorldUnitEntity>();
            sc.AddTransient<IScannerUnitEntity, ScannerUnitEntity>();
            sc.AddTransient<ICameraEntity, CameraEntity>();
            sc.AddTransient<ITrapEntity, TrapEntity>();
            sc.AddTransient<IDestructibleDoorEntity, DestructibleDoorEntity>();
            sc.AddTransient<IPickupEntity, PickupEntity>();
            sc.AddTransient<ISimpleCollidableEntity, SimpleCollidableEntity>();
            sc.AddTransient<IHousingMannequinEntity, HousingMannequinEntity>();
            sc.AddTransient<IHousingHarvestPlugEntity, HousingHarvestPlugEntity>();
            sc.AddTransient<IHousingPlantEntity, HousingPlantEntity>();
            sc.AddTransient<ILockboxEntity, LockboxEntity>();
            sc.AddTransient<ITetherEntity, TetherEntity>();

            sc.AddTransient<IGridTriggerEntity, GridTriggerEntity>();
            sc.AddTransient<ITurnstileGridTriggerEntity, TurnstileTriggerEntity>();
            sc.AddTransient<IVolumeGridTriggerEntity, VolumeGridTriggerEntity>();
            sc.AddTransient<IWorldLocationVolumeGridTriggerEntity, WorldLocationVolumeGridTriggerEntity>();

            sc.AddSingletonLegacy<IBuybackManager, BuybackManager>();
            sc.AddSingletonLegacy<IEntityManager, EntityManager>();
            sc.AddSingletonLegacy<IPlayerManager, PlayerManager>();

            sc.AddTransient<IEntitySummonFactory, EntitySummonFactory>();
            sc.AddSingleton<ICreatureInfoManager, CreatureInfoManager>();
            sc.AddTransientFactory<ICreatureInfo, CreatureInfo>();
            sc.AddTransientFactory<ICreatureInfoProperty, CreatureInfoProperty>();
            sc.AddTransientFactory<ICreatureInfoStat, CreatureInfoStat>();

            sc.AddTransient<ITaxiManager, TaxiManager>();
            sc.AddTransientFactory<ITaxiFlightPath, TaxiFlightPath>();
            sc.AddTransientFactory<ITaxiFlightPathLeg, TaxiFlightPathLeg>();

            sc.AddTransient<ICurrencyManager, CurrencyManager>();
            sc.AddTransient<IResurrectionManager, ResurrectionManager>();
            sc.AddTransient<IGuildManager, GuildManager>();
            sc.AddTransient<IQuestManager, QuestManager>();

            sc.AddTransient<ITriggerVolumeBoundManager, TriggerVolumeBoundManager>();
            sc.AddTransient<ITriggerVolumeBoundDebugManager, TriggerVolumeBoundDebugManager>();
            sc.AddTransient<IPlayerInstancePortalManager, PlayerInstancePortalManager>();
        }
    }
}
