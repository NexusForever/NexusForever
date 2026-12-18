namespace NexusForever.Game.Abstract.Spell.Execute
{
    /// <summary>
    /// Spell executor for initial spell execution for all spell types.
    /// </summary>
    public interface IStandardSpellExecutor : ISpellExecutor
    {
        void Initialise(IStandardSpellExecutorContext executorContext);
    }
}
