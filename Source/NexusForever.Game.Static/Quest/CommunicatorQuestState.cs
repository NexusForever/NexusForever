namespace NexusForever.Game.Static.Quest
{
    /// <summary>
    /// State a quest needs to have for a communicator message, the first values are the same as <see cref="QuestState"/>.
    /// </summary>
    public enum CommunicatorQuestState
    {
        /// <summary>
        /// Quest isn't active, failed or completed, it can be mentioned, abandoned or ignored.
        /// </summary>
        None                   = 0,
        Accepted               = 1,
        Achieved               = 2,
        Completed              = 3,
        Botched                = 4,
        Objective0Complete     = 5,
        Objective1Complete     = 6,
        Objective2Complete     = 7,
        Objective3Complete     = 8,
        Objective4Complete     = 9,
        Objective5Complete     = 10,

        /// <summary>
        /// Quest can be taken, this includes a failed quest and a completed quest which is repeatable.
        /// </summary>
        Available              = 11,

        /// <summary>
        /// Quest is accepted or achieved.
        /// </summary>
        Active                 = 12,

        /// <summary>
        /// Quest is achieved or completed.
        /// </summary>
        AchievedOrCompleted    = 13,
        Objective0NotComplete  = 14,
        Objective1NotComplete  = 15,
        Objective2NotComplete  = 16,
        Objective3NotComplete  = 17,
        Objective4NotComplete  = 18,
        Objective5NotComplete  = 19
    }
}
