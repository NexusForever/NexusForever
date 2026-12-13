namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface IDelayedSpellExecutor : ISpellExecutor
    {
        void Initialise(IDelayedSpellExecutorContext executorContext);
    }
}
