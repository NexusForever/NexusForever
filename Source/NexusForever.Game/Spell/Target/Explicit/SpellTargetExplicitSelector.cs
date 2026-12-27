using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Target.Explicit
{
    public class SpellTargetExplicitSelector : ISpellTargetSelector
    {
        public void SelectTargets(ISpellTargetSelectorContext context)
        {
            // Add Caster Entity with the appropriate SpellEffectTargetFlags.
            context.SpellTargets.AddTarget(SpellEffectTargetFlags.Caster, context.Spell.Caster);

            // Add Targeted Entity with the appropriate SpellEffectTargetFlags.
            if (context.Spell.Parameters.PrimaryTargetId > 0)
            {
                // TODO: this needs a larger investigation, should spells be able to target entities that aren't a unit?
                IUnitEntity explicitTargetEntity = context.Spell.Caster.GetVisible<IWorldEntity>(context.Spell.Parameters.PrimaryTargetId) as IUnitEntity;
                if (explicitTargetEntity != null)
                    context.SpellTargets.AddTarget(SpellEffectTargetFlags.ExplicitTarget, explicitTargetEntity);
            }
            else
                context.SpellTargets.AddTarget(SpellEffectTargetFlags.ExplicitTarget, context.Spell.Caster);
        }
    }
}
