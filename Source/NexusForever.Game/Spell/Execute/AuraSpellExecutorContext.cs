using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Execute
{
    public class AuraSpellExecutorContext : SpellExecutorContext, IAuraSpellExecutorContext
    {
        private IEnumerable<ISpellTarget> spellTargets;
        private readonly List<Spell4EffectsEntry> spellEffects = [];

        public void Initialise(IEnumerable<ISpellTarget> spellTargets)
        {
            this.spellTargets = spellTargets;
        }

        public IEnumerable<ISpellTarget> GetNewTargets()
        {
            return spellTargets;
        }

        /// <summary>
        /// Add <see cref="Spell4EffectsEntry"/> to the spell execution.
        /// </summary>
        public void AddSpellEffect(Spell4EffectsEntry entry)
        {
            spellEffects.Add(entry);
        }

        /// <summary>
        /// Get all <see cref="Spell4EffectsEntry"/> for spell execution.
        /// </summary>
        public IEnumerable<Spell4EffectsEntry> GetSpellEffects()
        {
            return spellEffects;
        }
    }
}
