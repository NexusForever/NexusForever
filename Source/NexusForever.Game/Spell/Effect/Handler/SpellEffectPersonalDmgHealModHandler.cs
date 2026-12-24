using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.PersonalDmgHealMod)]
    public class SpellEffectPersonalDmgHealModHandler : ISpellEffectApplyHandler<ISpellEffectPersonalDmgHealModData>, ISpellEffectRemoveHandler<ISpellEffectPersonalDmgHealModData>
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectPersonalDmgHealModData data)
        {
            // TODO: only healing is implemented, the other types change damage
            if (data.Type == PersonalDmgHealModType.HealingFromCaster)
                target.AddPersonalHealingModifier(executorContext.SpellTargetEffectInfo.EffectId, executorContext.SpellExecutorContext.Spell.Caster.Guid, data.Multiplier);

            return SpellEffectExecutionResult.Ok;
        }

        /// <summary>
        /// Handle <see cref="ISpell"/> effect remove on <see cref="IUnitEntity"/> target.
        /// </summary>
        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectPersonalDmgHealModData data)
        {
            target.RemovePersonalHealingModifier(info.EffectId);
        }
    }
}
