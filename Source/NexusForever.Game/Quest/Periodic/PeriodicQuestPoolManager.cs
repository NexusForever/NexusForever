using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Quest.Periodic
{
    public class PeriodicQuestPoolManager : IPeriodicQuestPoolManager
    {
        private const uint DefaultGroupId = 1;

        private readonly SortedDictionary<uint, PeriodicQuestPool> categories = [];
        private readonly Dictionary<uint, PeriodicQuestPool> sets = [];
        private readonly Dictionary<uint, PeriodicQuestPool> groups = [];

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;
        
        public PeriodicQuestPoolManager(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public void Initialise()
        {
            foreach (PeriodicQuestSetCategoryEntry category in gameTableManager.PeriodicQuestSetCategory.Entries)
                categories.Add(category.Id, new PeriodicQuestPool(category.Id, category.PeriodicSetsOffered));

            foreach (PeriodicQuestGroupEntry group in gameTableManager.PeriodicQuestGroup.Entries)
            {
                if (!sets.TryGetValue(group.PeriodicQuestSetId, out PeriodicQuestPool setPool))
                {
                    PeriodicQuestSetEntry set = gameTableManager.PeriodicQuestSet.GetEntry(group.PeriodicQuestSetId);
                    if (set == null || !categories.TryGetValue(set.PeriodicQuestSetCategoryId, out PeriodicQuestPool categoryPool))
                        continue;

                    setPool = new PeriodicQuestPool(set.Id, set.PeriodicGroupsOffered);
                    sets.Add(set.Id, setPool);
                    categoryPool.AddChild(set.Id, set.Weight);
                }

                groups.Add(group.Id, new PeriodicQuestPool(group.Id, group.PeriodicQuestsOffered));
                setPool.AddChild(group.Id, group.Weight);
            }

            foreach (Quest2Entry quest in gameTableManager.Quest2.Entries)
            {
                if (quest.QuestRepeatPeriodEnum == 0 || quest.PeriodicQuestWeight == 0)
                    continue;

                if (!groups.TryGetValue(quest.PeriodicQuestGroupId, out PeriodicQuestPool groupPool)
                    && !groups.TryGetValue(DefaultGroupId, out groupPool))
                    continue;

                groupPool.AddChild(quest.Id, quest.PeriodicQuestWeight);
            }
        }

        public void Draw(IPeriodicQuestRotation rotation)
        {
            foreach (PeriodicQuestPool category in categories.Values)
                foreach (uint setId in category.Draw(rotation.Seed))
                    foreach (uint groupId in sets[setId].Draw(rotation.Seed))
                        rotation.AddGroup(groupId, groups[groupId].Draw(rotation.Seed));
        }
    }
}
