namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface ISpellExecutorFactory
    {
        T GetSpellExecutor<T>() where T : ISpellExecutor;

        T GetSpellExecutorContext<T>() where T : ISpellExecutorContext;
    }
}
