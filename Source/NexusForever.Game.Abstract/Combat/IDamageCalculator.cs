using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Combat
{
    public interface IDamageCalculator
    {
        /// <summary>
        /// Returns the calculated damage and updates the referenced <see cref="ISpellTargetEffectInfo"/> appropriately.
        /// </summary>
        /// <remarks>
        /// TODO: This should probably return an instance of a Class which describes all the damage done to both entities. Attackers can have reflected damage from this, etc.
        /// </remarks>
        void CalculateDamage(ISpellEffectExecutorContext executorContext, IUnitEntity victim);

        /// <summary>
        /// Returns the heal of a <see cref="Spell4EffectsEntry"/> on the supplied target, before crit and variance.
        /// </summary>
        /// <remarks>
        /// This is calculated once per cast, every tick of a heal over time uses the same amount.
        /// </remarks>
        float CalculateBaseHeal(ISpell spell, IUnitEntity target, Spell4EffectsEntry entry);

        /// <summary>
        /// Calculate a single application of a heal or shield heal on the supplied target and add the result to the <see cref="ISpellEffectExecutorContext"/>.
        /// </summary>
        void CalculateHeal(ISpellEffectExecutorContext executorContext, IUnitEntity target);

        /// <summary>
        /// Returns the total of a rating <see cref="Property"/> and its base property for <see cref="IUnitEntity"/>, as a fraction.
        /// </summary>
        float GetRatingPercentMod(Property property, IUnitEntity entity);
    }
}
