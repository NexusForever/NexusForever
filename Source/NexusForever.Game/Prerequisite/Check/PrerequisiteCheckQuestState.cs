using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.Game.Static.Quest;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestState)]
    public class PrerequisiteCheckQuestState : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckQuestState> log;

        public PrerequisiteCheckQuestState(
            ILogger<PrerequisiteCheckQuestState> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return GetQuestState(player, objectId) == (QuestState)value;
                case PrerequisiteComparison.NotEqual:
                    return GetQuestState(player, objectId) != (QuestState)value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.QuestState}!");
                    return false;
            }
        }

        private static QuestState GetQuestState(IPlayer player, uint questId)
        {
            // a quest which isn't active or completed has no state, even when it has been failed, mentioned, abandoned or ignored
            return player.QuestManager.GetQuestState((ushort)questId) switch
            {
                QuestState.Accepted  => QuestState.Accepted,
                QuestState.Achieved  => QuestState.Achieved,
                QuestState.Completed => QuestState.Completed,
                _                    => QuestState.Unknown
            };
        }
    }
}
