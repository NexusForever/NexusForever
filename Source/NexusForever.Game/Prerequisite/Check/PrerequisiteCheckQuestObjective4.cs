using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective4)]
    public class PrerequisiteCheckQuestObjective4 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective4;
        protected override uint Index => 4u;

        public PrerequisiteCheckQuestObjective4(
            ILogger<PrerequisiteCheckQuestObjective4> log)
            : base(log)
        {
        }
    }
}
