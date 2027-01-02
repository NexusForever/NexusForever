using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective1)]
    public class PrerequisiteCheckQuestObjective1 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective1;
        protected override uint Index => 1u;

        public PrerequisiteCheckQuestObjective1(
            ILogger<PrerequisiteCheckQuestObjective1> log)
            : base(log)
        {
        }
    }
}
