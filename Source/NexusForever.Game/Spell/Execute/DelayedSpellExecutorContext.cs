using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Execute
{
    public class DelayedSpellExecutorContext : SpellExecutorContext, IDelayedSpellExecutorContext
    {
        private IEnumerable<ISpellTargetEffectInfo> spellEffects;

        public void Initialise(IEnumerable<ISpellTargetEffectInfo> spellEffects)
        {
            this.spellEffects = spellEffects;
        }

        public IEnumerable<ISpellTargetEffectInfo> GetPendingExecutions()
        {
            return spellEffects;
        }
    }
}
