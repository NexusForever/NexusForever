namespace NexusForever.Game.Abstract.Spell.Execute
{
    /// <summary>
    /// Spell executor for new targets entering an aura.
    /// </summary>
    public interface IAuraSpellExecutor : ISpellExecutor
    {
        void Initialise(IAuraSpellExecutorContext executorContext);
    }
}
