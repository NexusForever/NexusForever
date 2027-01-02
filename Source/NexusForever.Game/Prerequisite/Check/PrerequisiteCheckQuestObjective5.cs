using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective5)]
    public class PrerequisiteCheckQuestObjective5 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective5;
        protected override uint Index => 5u;

        public PrerequisiteCheckQuestObjective5(
            ILogger<PrerequisiteCheckQuestObjective5> log)
            : base(log)
        {
        }
    }
}
