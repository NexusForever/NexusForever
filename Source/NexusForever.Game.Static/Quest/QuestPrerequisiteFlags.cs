namespace NexusForever.Game.Static.Quest
{
    [Flags]
    public enum QuestPrerequisiteFlags
    {
        None               = 0x0000,

        /// <summary>
        /// One of the prerequisite quests is enough, otherwise all of them are needed.
        /// </summary>
        AnyQuest           = 0x0001,

        /// <summary>
        /// Either the level or the prerequisite quests are enough, otherwise both are needed.
        /// </summary>
        LevelOrQuests      = 0x0002,

        /// <summary>
        /// The quest is only closed when all of the exclusion quests are taken, otherwise one is enough.
        /// </summary>
        AllExclusionQuests = 0x0020
    }
}
