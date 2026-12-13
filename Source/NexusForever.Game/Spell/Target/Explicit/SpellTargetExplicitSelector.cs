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
                IUnitEntity explicitTargetEntity = context.Spell.Caster.GetVisible<IUnitEntity>(context.Spell.Parameters.PrimaryTargetId);
                if (explicitTargetEntity != null)
                    context.SpellTargets.AddTarget(SpellEffectTargetFlags.ExplicitTarget, explicitTargetEntity);
            }
            else
                context.SpellTargets.AddTarget(SpellEffectTargetFlags.ExplicitTarget, context.Spell.Caster);
        }
    }
}
