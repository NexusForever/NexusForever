using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface ISpellEffectExecutorContext
    {
        ISpellExecutorContext SpellExecutorContext { get; }
        ISpellTargetEffectInfo SpellTargetEffectInfo { get; }

        IDamageDescription DamageDescription { get; }
        TimeSpan? Duration { get; }

        void Initialise(ISpellExecutorContext spellExecutorContext, ISpellTargetEffectInfo spellTargetEffectInfo);

        void SetDamage(IDamageDescription damage);

        void SetDuration(TimeSpan? timeSpan);
    }
}
