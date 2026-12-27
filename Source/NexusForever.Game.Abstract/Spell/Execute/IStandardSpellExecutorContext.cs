using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface IStandardSpellExecutorContext : ISpellExecutorContext
    {
        IInitialPositionCollection InitialPositions { get; }

        void Initialise(IInitialPositionCollection initialPositions);

        /// <summary>
        /// Add <see cref="Spell4EffectsEntry"/> to the spell execution.
        /// </summary>
        void AddSpellEffect(Spell4EffectsEntry entry);

        /// <summary>
        /// Get all <see cref="Spell4EffectsEntry"/> for spell execution.
        /// </summary>
        IEnumerable<Spell4EffectsEntry> GetSpellEffects();

        void AddTelegraph(ITelegraph telegraph);

        IEnumerable<ITelegraph> GetTelegraphs();
    }
}
