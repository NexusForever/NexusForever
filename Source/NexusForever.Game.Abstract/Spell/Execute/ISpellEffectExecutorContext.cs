using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface ISpellEffectExecutorContext
    {
        ISpellExecutorContext SpellExecutorContext { get; }
        ISpellTargetEffectInfo SpellTargetEffectInfo { get; }

        /// <summary>
        /// <see cref="CombatResult"/> of the cast on the target, null if the effect has to calculate its own.
        /// </summary>
        CombatResult? CombatResult { get; }

        IDamageDescription DamageDescription { get; }
        TimeSpan? Duration { get; }

        void Initialise(ISpellExecutorContext spellExecutorContext, ISpellTargetEffectInfo spellTargetEffectInfo, CombatResult? combatResult);

        void SetDamage(IDamageDescription damage);

        void SetDuration(TimeSpan? timeSpan);
    }
}
