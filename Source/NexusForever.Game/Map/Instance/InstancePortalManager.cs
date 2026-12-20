using System.Collections.Frozen;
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

        #region Dependency Injection

        private readonly IDatabaseManager databaseManager;
        private readonly IGameTableManager gameTableManager;
        private readonly IFactoryInterface<IInstancePortal> instancePortalFactory;

        public InstancePortalManager(
            IDatabaseManager databaseManager,
            IGameTableManager gameTableManager,
            IFactoryInterface<IInstancePortal> instancePortalFactory)
        {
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
        /// will also be built if a defined <see cref="InstancePortalEntranceModel"/> from the database also exists. 
        /// </remarks>
        public void Initialise()
        {
            var instancePortalEntrances = databaseManager.GetDatabase<WorldDatabase>()
                .GetInstancePortalEntrances()
                .ToDictionary(i => i.Id, i => i);

            var instancePortals = new Dictionary<uint, IInstancePortal>();
            foreach (InstancePortalEntry instancePortalEntry in gameTableManager.InstancePortal.Entries)
            {
                IInstancePortal instancePortal = null;
                if (instancePortalEntry.InstancePortalTypeEnum is InstancePortalType.Entrance or InstancePortalType.EntranceInteract)
                {
                    if (!instancePortalEntrances.TryGetValue(instancePortalEntry.Id, out InstancePortalEntranceModel instancePortalModel))
                        continue;

                    WorldEntry worldEntry = gameTableManager.World.GetEntry(instancePortalModel.WorldId);
                    if (worldEntry == null)
                        continue;

                    var instancePortalEntrance = instancePortalFactory.Resolve<IInstancePortalEntrance>();
                    instancePortalEntrance.Initialise(worldEntry);

                    if (instancePortalEntrance.MapEntrance == null)
                        continue;

                    instancePortal = instancePortalEntrance;
                }
                else
                    instancePortal = instancePortalFactory.Resolve<IInstancePortal>();

                instancePortal.Initialise(instancePortalEntry);
                instancePortals.Add(instancePortalEntry.Id, instancePortal);
            }

            this.instancePortals = instancePortals.ToFrozenDictionary();
        }

        /// <summary>
        /// Return <see cref="IInstancePortal"/> with the supplied instance portal id.
        /// </summary>
        public IInstancePortal GetInstancePortal(uint id)
        {
            return instancePortals.TryGetValue(id, out IInstancePortal instancePortal) ? instancePortal : null;
        }
    }
}
