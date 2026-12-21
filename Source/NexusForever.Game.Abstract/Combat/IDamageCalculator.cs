using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Entity;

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
        /// Returns the total of a rating <see cref="Property"/> and its base property for <see cref="IUnitEntity"/>, as a fraction.
        /// </summary>
        float GetRatingPercentMod(Property property, IUnitEntity entity);
    }
}
