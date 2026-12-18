using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.Proxy)]
    public class SpellEffectProxyHandler : ISpellEffectApplyHandler<ISpellEffectProxyData>
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectProxyData data)
        {
            // Some Proxies can be triggered only a certain amount of times per cast, by any target, and we evaluate all targets at once to apply Proxy effects.
            // This checks that value to ensure we've not exceeded the unique number of times this can fire.
            // A good example of this is for the Esper Ability Telekinetic Strike, it has a Proxy that grants Psi point when it hits an enemy.
            // However, Esper's can only generate a maximum of 1 Psi Point per cast. This tracks that value that seems to indicate it's a 1-time effect per cast.
            if (executorContext.SpellExecutorContext.GetEffectTriggerCount(executorContext.SpellTargetEffectInfo.Entry.Id, out uint count))
                if (count >= data.MaxExecutions)
                    return SpellEffectExecutionResult.Ok;

            executorContext.SpellExecutorContext.AddProxy(new Proxy(target, data, executorContext.SpellExecutorContext.Spell));
            return SpellEffectExecutionResult.Ok;
        }
    }
}
