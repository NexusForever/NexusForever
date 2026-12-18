namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetSelectorContext
    {
        ISpell Spell { get; }
        IEnumerable<ITelegraph> Telegraphs { get; }
        ISpellTargetCollection SpellTargets { get; }

        void Initialise(ISpell spell, IEnumerable<ITelegraph> telegraphs);
    }
}
