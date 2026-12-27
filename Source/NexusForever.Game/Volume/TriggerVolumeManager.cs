using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Shared;

namespace NexusForever.Game.Volume
{
    public class TriggerVolumeManager : ITriggerVolumeManager
    {
        private readonly Dictionary<uint, ITriggerVolume> triggerVolumes = [];

        #region Dependency Injection

        private readonly IFactory<ITriggerVolume> triggerVolumeFactory;
        private readonly IDatabaseManager databaseManager;

        public TriggerVolumeManager(
            IFactory<ITriggerVolume> triggerVolumeFactory,
            IDatabaseManager databaseManager)
        {
            this.triggerVolumeFactory = triggerVolumeFactory;
            this.databaseManager      = databaseManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ITriggerVolume"/>'s from the datastore.
        /// </summary>
        public void Initialise()
        {
            foreach (TriggerVolumeModel model in databaseManager.GetDatabase<WorldDatabase>().GetTriggerVolumes())
            {
                ITriggerVolume triggerVolume = triggerVolumeFactory.Resolve();
                triggerVolume.Initialise(model);
                triggerVolumes.Add(triggerVolume.Id, triggerVolume);
            }
        }

        /// <summary>
        /// Return <see cref="ITriggerVolume"/> with the supplied id.
        /// </summary>
        public ITriggerVolume GetTriggerVolume(uint id)
        {
            return triggerVolumes.TryGetValue(id, out ITriggerVolume triggerVolume) ? triggerVolume : null;
        }

        public IEnumerable<ITriggerVolume> GetTriggerVolumes()
        {
            return triggerVolumes.Values;
        }
    }
}
