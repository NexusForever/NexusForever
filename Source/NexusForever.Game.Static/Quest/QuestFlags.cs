namespace NexusForever.Game.Static.Quest
{
    [Flags]
    public enum QuestFlags
    {
        None             = 0x0000,
        AutoComplete     = 0x0001,
        Optional         = 0x0008,

        /// <summary>
        /// Quest can be taken again after it was completed, even without a repeat period.
        /// </summary>
        Repeatable       = 0x0020,

        /// <summary>
        /// Quest is offered by the communicator, a unit or an item only offers it once the player knows it.
        /// </summary>
        CommunicatorOnly = 0x0400
    }
}
