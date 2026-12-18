using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Abstract.Spell.Effect
{
    public interface ISpellEffectApplyHandler<T> where T : ISpellEffectData
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, T data);
    }
}
