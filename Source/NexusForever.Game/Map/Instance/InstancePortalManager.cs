using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Map.Instance
{
    public class InstancePortalManager : IInstancePortalManager
    {
        private FrozenDictionary<uint, IInstancePortal> instancePortals;
        private FrozenDictionary<uint, IInstancePortal> instancePortalTriggerVolumes;

        #region Dependency Injection

        private readonly ILogger<InstancePortalManager> log;
        private readonly IDatabaseManager databaseManager;
        private readonly IGameTableManager gameTableManager;
        private readonly IFactoryInterface<IInstancePortal> instancePortalFactory;

        public InstancePortalManager(
            ILogger<InstancePortalManager> log,
            IDatabaseManager databaseManager,
            IGameTableManager gameTableManager,
            IFactoryInterface<IInstancePortal> instancePortalFactory)
        {
            this.log                   = log;
            this.databaseManager       = databaseManager;
            this.gameTableManager      = gameTableManager;
            this.instancePortalFactory = instancePortalFactory;
        }

        #endregion

        /// <summary>
        /// Initialise instance portal manager.
        /// </summary>
        /// <remarks>
        /// This will build an <see cref="IInstancePortal"/> for each <see cref="InstancePortalEntry"/>.
        /// For <see cref="InstancePortalType.Entrance"/> or <see cref="InstancePortalType.EntranceInteract"/> an <see cref="IInstancePortalEntrance"/>
        /// will also be built if a defined <see cref="InstancePortalModel"/> from the database also exists. 
        /// </remarks>
        public void Initialise()
        {
            var instancePortalModels = databaseManager.GetDatabase<WorldDatabase>()
                .GetInstancePortals()
                .ToDictionary(i => i.Id, i => i);

            var instancePortals = new Dictionary<uint, IInstancePortal>();
            var instancePortalTriggerVolumes = new Dictionary<uint, IInstancePortal>();

            foreach (InstancePortalEntry instancePortalEntry in gameTableManager.InstancePortal.Entries)
            {
                instancePortalModels.TryGetValue(instancePortalEntry.Id, out InstancePortalModel instancePortalModel);

                IInstancePortal instancePortal = Initialise(instancePortalEntry, instancePortalModel);
                if (instancePortal == null)
                    continue;

                instancePortals.Add(instancePortalEntry.Id, instancePortal);

                if (instancePortal.TriggerVolumeId != null)
                    instancePortalTriggerVolumes.Add(instancePortal.TriggerVolumeId.Value, instancePortal);
            }

            this.instancePortals              = instancePortals.ToFrozenDictionary();
            this.instancePortalTriggerVolumes = instancePortalTriggerVolumes.ToFrozenDictionary();
        }

        private IInstancePortal Initialise(InstancePortalEntry instancePortalEntry, InstancePortalModel instancePortalModel)
        {
            IInstancePortal instancePortal;

            // instance portals of type Entrance or EntranceInteract need to have the target world defined for the server to teleport
            if (instancePortalEntry.InstancePortalTypeEnum is InstancePortalType.Entrance or InstancePortalType.EntranceInteract)
            {
                if (instancePortalModel == null
                    || instancePortalModel.WorldId == null)
                {
                    log.LogWarning("Instance portal {id} of type {type} has no target world!", instancePortalEntry.Id, instancePortalEntry.InstancePortalTypeEnum);
                    return null;
                }

                WorldEntry worldEntry = gameTableManager.World.GetEntry(instancePortalModel.WorldId.Value);
                if (worldEntry == null)
                {
                    log.LogWarning("Instance portal {id} of type {type} has an invalid target world!", instancePortalEntry.Id, instancePortalEntry.InstancePortalTypeEnum);
                    return null;
                }

                var instancePortalEntrance = instancePortalFactory.Resolve<IInstancePortalEntrance>();
                instancePortalEntrance.Initialise(worldEntry);

                if (instancePortalEntrance.MapEntrance == null)
                {
                    log.LogWarning("Instance portal {id} of type {type} has target world {worldId} with no entrance!", instancePortalEntry.Id, instancePortalEntry.InstancePortalTypeEnum, worldEntry.Id);
                    return null;
                }

                instancePortal = instancePortalEntrance;
            }
            else
                instancePortal = instancePortalFactory.Resolve<IInstancePortal>();

            // instance portals of type Entrance and Exit are not automatically invoked by the client and require a volume for the server to trigger
            if (instancePortalEntry.InstancePortalTypeEnum is InstancePortalType.Entrance or InstancePortalType.Exit)
            {
                if (instancePortalModel == null
                    || instancePortalModel.TriggerVolumeId == null)
                {
                    log.LogWarning("Instance portal {id} of type {type} has no trigger volume!", instancePortalEntry.Id, instancePortalEntry.InstancePortalTypeEnum);
                    return null;
                }
            }

            instancePortal.Initialise(instancePortalEntry, instancePortalModel);

            return instancePortal;
        }

        /// <summary>
        /// Return <see cref="IInstancePortal"/> with the supplied instance portal id.
        /// </summary>
        public IInstancePortal GetInstancePortal(uint id)
        {
            return instancePortals.TryGetValue(id, out IInstancePortal instancePortal) ? instancePortal : null;
        }

        /// <summary>
        /// Return <see cref="IInstancePortal"/> with the supplied trigger volume id.
        /// </summary>
        public IInstancePortal GetInstancePortalByTriggerVolume(uint triggerVolumeId)
        {
            return instancePortalTriggerVolumes.TryGetValue(triggerVolumeId, out IInstancePortal instancePortal) ? instancePortal : null;
        }
    }
}
