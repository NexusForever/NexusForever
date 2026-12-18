using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface IAuraSpellExecutorContext : ISpellExecutorContext
    {
        void Initialise(IEnumerable<ISpellTarget> spellTargets);

        IEnumerable<ISpellTarget> GetNewTargets();

        /// <summary>
        /// Add <see cref="Spell4EffectsEntry"/> to the spell execution.
        /// </summary>
        void AddSpellEffect(Spell4EffectsEntry entry);

        /// <summary>
        /// Get all <see cref="Spell4EffectsEntry"/> for spell execution.
        /// </summary>
        IEnumerable<Spell4EffectsEntry> GetSpellEffects();
    }
}
