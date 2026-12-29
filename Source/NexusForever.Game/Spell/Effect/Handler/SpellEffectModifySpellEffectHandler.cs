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
    [SpellEffectHandler(SpellEffectType.ModifySpellEffect)]
    public class SpellEffectModifySpellEffectHandler : ISpellEffectApplyHandler<ISpellEffectModifySpellEffectData>, ISpellEffectRemoveHandler<ISpellEffectModifySpellEffectData>
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectModifySpellEffectData data)
        {
            target.SpellModificationManager.AddSpellEffectModification(executorContext.SpellTargetEffectInfo.EffectId, data);
            return SpellEffectExecutionResult.Ok;
        }

        /// <summary>
        /// Handle <see cref="ISpell"/> effect remove on <see cref="IUnitEntity"/> target.
        /// </summary>
        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectModifySpellEffectData data)
        {
            target.SpellModificationManager.RemoveModification(info.EffectId);
        }
    }
}
