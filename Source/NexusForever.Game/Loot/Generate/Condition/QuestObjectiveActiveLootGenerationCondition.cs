using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Loot.Generate.Condition;

namespace NexusForever.Game.Loot.Generate.Condition
{
    public class QuestObjectiveActiveLootGenerationCondition : ILootGenerationCondition
    {
        /// <summary>
        /// Checks if <see cref="IPlayer"/> has an active quest where the objective with the supplied id can be progressed.
        /// </summary>
        public bool Meets(IPlayer player, uint condition)
        {
            return player.QuestManager.GetActiveQuests().Any(q => q.IsObjectiveActive(condition));
        }
    }
}
