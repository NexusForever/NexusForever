using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Execute
{
    public class StandardSpellExecutorContext : SpellExecutorContext, IStandardSpellExecutorContext
    {
        public IInitialPositionCollection InitialPositions { get; private set; }

        private readonly List<Spell4EffectsEntry> spellEffects = [];

        public void Initialise(IInitialPositionCollection initialPositions)
        {
            InitialPositions = initialPositions;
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
