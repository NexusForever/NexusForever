using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Execute
{
    public class SpellEffectExecutorContext : ISpellEffectExecutorContext
    {
        public ISpellExecutorContext SpellExecutorContext { get; private set; }
        public ISpellTargetEffectInfo SpellTargetEffectInfo { get; private set; }

        /// <summary>
        /// <see cref="CombatResult"/> of the cast on the target, null if the effect has to calculate its own.
        /// </summary>
        public CombatResult? CombatResult { get; private set; }

        public IDamageDescription DamageDescription { get; private set; }
        public TimeSpan? Duration { get; private set; }

        public void Initialise(ISpellExecutorContext spellExecutorContext, ISpellTargetEffectInfo spellTargetEffectInfo, CombatResult? combatResult)
        {
            SpellExecutorContext  = spellExecutorContext;
            SpellTargetEffectInfo = spellTargetEffectInfo;
            CombatResult          = combatResult;
        }

        /// <summary>
        /// Add damage to the effect.
        /// </summary>
        public void SetDamage(IDamageDescription damage)
        {
            DamageDescription = damage;
        }

        /// <summary>
        /// Set the effect duration.
        /// </summary>
        /// <remarks>
        /// This will overwrite the default duration.
        /// </remarks>
        public void SetDuration(TimeSpan? timeSpan)
        {
            Duration = timeSpan;
        }
    }
}
