using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface IDelayedSpellExecutorContext : ISpellExecutorContext
    {
        void Initialise(IEnumerable<ISpellTargetEffectInfo> spellEffects);

        IEnumerable<ISpellTargetEffectInfo> GetPendingExecutions();
    }
}
