using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Entity.Stat;
using NexusForever.Game.Abstract.Group;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Map;
using NexusForever.Game.Static.Setting;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;
using NexusForever.Network.World.Message.Model.Instance;

namespace NexusForever.Game.Entity
{
    public class InstancePortalEntity : UnitEntity, IInstancePortalEntity
    {
        public override EntityType Type => EntityType.InstancePortal;
        public IInstancePortal InstancePortal { get; private set; }

        #region Dependency Injection

        private readonly IInstancePortalManager instancePortalManager;
        private readonly IMapLockManager mapLockManager;
        private readonly IGroupManager groupManager;

        public InstancePortalEntity(
            IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory,
            IStatUpdateManager<IUnitEntity> statUpdateManager,
            ISpellFactory spellFactory,
            IInstancePortalManager instancePortalManager,
            IMapLockManager mapLockManager,
            IGroupManager groupManager)
            : base(movementManager, entitySummonFactory, statUpdateManager, spellFactory, null)
        {
            this.instancePortalManager = instancePortalManager;
            this.mapLockManager        = mapLockManager;
            this.groupManager          = groupManager;

            statUpdateManager.Initialise(this);
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="IInstancePortalEntity"/> with supplied <see cref="ICreatureInfo"/>.
        /// </summary>
        public override void Initialise(ICreatureInfo creatureInfo)
        {
            base.Initialise(creatureInfo);

            InstancePortal = instancePortalManager.GetInstancePortal(CreatureInfo.Entry.InstancePortalId);
        }

        /// <summary>
        /// Initialise <see cref="IInstancePortalEntity"/> from an existing database model.
        /// </summary>
        public override void Initialise(ICreatureInfo creatureInfo, EntityModel model)
        {
            base.Initialise(creatureInfo, model);

            InstancePortal = instancePortalManager.GetInstancePortal(CreatureInfo.Entry.InstancePortalId);
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new InstancePortalEntityModel
            {
                CreatureId = CreatureId
            };
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> enters trigger volume for <see cref="IInstancePortalEntity"/>.
        /// </summary>
        public void OnEnterTriggerVolume(IPlayer activator)
        {
            if (InstancePortal == null)
                return;

            switch (InstancePortal.InstancePortalEntry.InstancePortalTypeEnum)
            {
                case InstancePortalType.Entrance:
                    HandleEnter(activator);
                    break;
                case InstancePortalType.Exit:
                    HandleExit(activator);
                    break;
            }
        }

        /// <summary>
        /// Invoked when <see cref="IInstancePortalEntity"/> is activated.
        /// </summary>
        public override void OnActivateSuccess(IPlayer activator)
        {
            base.OnActivateSuccess(activator);

            if (InstancePortal == null)
                return;

            switch (InstancePortal.InstancePortalEntry.InstancePortalTypeEnum)
            {
                case InstancePortalType.EntranceInteract:
                    HandleEnter(activator);
                    break;
                case InstancePortalType.ExitInteract:
                    HandleExit(activator);
                    break;
            }
        }

        private void HandleEnter(IPlayer activator)
        {
            if (InstancePortal is not IInstancePortalEntrance instancePortalEntrance)
                return;

            byte? scalingLevel = null;

            IContentMapLock mapLock;
            if (activator.GroupAssociation != 0)
            {
                IGroup group = groupManager.GetGroup(activator.GroupAssociation);
                if (group == null)
                    return;

                mapLock = mapLockManager.GetGroupLock(activator.GroupAssociation, instancePortalEntrance.WorldEntry.Id);
                scalingLevel = group.Min(m => m.Level);
            }
            else
                mapLock = mapLockManager.GetSoloLock(activator.Identity, instancePortalEntrance.WorldEntry.Id);

            if (!activator.InstancePortalManager.SetActiveEntrance(this))
                return;

            // TODO: some instance portals don't send this, they just send ServerHideInstanceGameModeDialog and teleport the player
            // identify how to determine which portals do this and which don't
            activator.Session.EnqueueMessageEncrypted(
                new ServerShowInstanceGameModeDialog
                {
                    InstancePortalUnitId = Guid,
                    Difficulty           = instancePortalEntrance.GetDifficulty(activator),
                    Parameters           = instancePortalEntrance.Parameters,
                    ExistingDifficulty   = mapLock?.Difficulty ?? WorldDifficulty.Count,
                    MaxPrimeLevelWorld   = (byte)instancePortalEntrance.WorldEntry.PrimeLevelMax,
                    MaxPrimeLevelGroup   = instancePortalEntrance.GetMaxPrimeLevel(activator),
                    ScalingLevel         = scalingLevel ?? 0,
                    ExistingScaling      = mapLock?.ScalingLevel.HasValue ?? false,
                    ExistingPrimeLevel   = mapLock?.PrimeLevel ?? 0,
                    IsRaid               = instancePortalEntrance.WorldEntry.Type == MapType.Raid,
                    PrimeAllowed         = instancePortalEntrance.IsPrimeAllowed(scalingLevel ?? (byte)activator.Level)
                });
        }

        private void HandleExit(IPlayer activator)
        {
            if (InstancePortal is IInstancePortalEntrance)
                return;

            // TODO
        }
    }
}
