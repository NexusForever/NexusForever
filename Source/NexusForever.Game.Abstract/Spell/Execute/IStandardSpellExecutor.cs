namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface IStandardSpellExecutor : ISpellExecutor
    {
        void Initialise(IStandardSpellExecutorContext executorContext);
    }
}
