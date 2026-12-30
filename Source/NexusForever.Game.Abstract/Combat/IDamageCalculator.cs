using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;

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
        /// Returns the <see cref="CombatResult"/> of a first hit on the supplied <see cref="IUnitEntity"/>.
        /// </summary>
        /// <remarks>
        /// A deflect is added to the combat logs of the supplied <see cref="ISpellExecutorContext"/>.
        /// </remarks>
        CombatResult CalculateCombatResult(ISpellExecutorContext executorContext, IUnitEntity victim);
    }
}
