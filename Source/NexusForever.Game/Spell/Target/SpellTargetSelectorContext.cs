using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetSelectorContext : ISpellTargetSelectorContext
    {
        public ISpell Spell { get; private set; }
        public IEnumerable<ITelegraph> Telegraphs { get; private set; }
        public ISpellTargetCollection SpellTargets { get; }

        #region Dependency Injeciton

        public SpellTargetSelectorContext(
            ISpellTargetCollection spellTargets)
        {
            SpellTargets = spellTargets;
        }

        #endregion

        public void Initialise(ISpell spell, IEnumerable<ITelegraph> telegraphs)
        {
            Spell      = spell;
            Telegraphs = telegraphs;
        }
    }
}
