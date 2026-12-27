using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Execute
{
    public class SpellEffectExecutorContext : ISpellEffectExecutorContext
    {
        public ISpellExecutorContext SpellExecutorContext { get; private set; }
        public ISpellTargetEffectInfo SpellTargetEffectInfo { get; private set; }

        public IDamageDescription DamageDescription { get; private set; }
        public TimeSpan? Duration { get; private set; }

        public void Initialise(ISpellExecutorContext spellExecutorContext, ISpellTargetEffectInfo spellTargetEffectInfo)
        {
            SpellExecutorContext  = spellExecutorContext;
            SpellTargetEffectInfo = spellTargetEffectInfo;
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
