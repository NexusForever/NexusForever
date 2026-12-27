namespace NexusForever.Game.Abstract.Spell.Execute
{
    /// <summary>
    /// Spell executor for previously scheduled effects such as delayed or periodic.
    /// </summary>
    public interface IScheduledSpellExecutor : ISpellExecutor
    {
        void Initialise(IScheduledSpellExecutorContext executorContext);
    }
}
