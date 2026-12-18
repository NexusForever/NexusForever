namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetSelectorFactory
    {
        T GetSpellTargetSelectorContext<T>() where T : ISpellTargetSelectorContext;

        T GetSpellTargetSelector<T>() where T : ISpellTargetSelector;
    }
}
