using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Target.Implicit;
using NexusForever.Game.Abstract.Spell.Target.Implicit.Filter;
using NexusForever.Game.Static.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Target.Implicit
{
    internal class SpellTargetImplicitSelector : ISpellTargetSelector
    {
        #region Dependency Injection

        private readonly ISpellTargetImplicitSearcher spellTargetImplicitSearcher;
        private readonly ISpellTargetImplicitConstraintFilter spellTargetImplicitConstraintFilter;
        private readonly IFactory<ISpellTargetImplicitTelegraphFilter> spellTargetImplicitTelegraphFilterFactory;

        public SpellTargetImplicitSelector(
            ISpellTargetImplicitSearcher spellTargetImplicitSearcher,
            ISpellTargetImplicitConstraintFilter spellTargetImplicitConstraintFilter,
            IFactory<ISpellTargetImplicitTelegraphFilter> spellTargetImplicitTelegraphFilterFactory)
        {
            this.spellTargetImplicitSearcher = spellTargetImplicitSearcher;
            this.spellTargetImplicitConstraintFilter = spellTargetImplicitConstraintFilter;
            this.spellTargetImplicitTelegraphFilterFactory = spellTargetImplicitTelegraphFilterFactory;
        }

        #endregion

        public void SelectTargets(ISpellTargetSelectorContext context)
        {
            // TODO: this might not be entirely correct, research this more...
            if (context.Spell.Parameters.SpellInfo.BaseInfo.TargetMechanics.TargetType
                is SpellTargetMechanicType.Self
                or SpellTargetMechanicType.PrimaryTarget)
                return;

            var implicitTargets = new List<ISpellTargetImplicit>();

            // Targeting First Pass: Do Basic Checks to get targets for spell as needed, nearby.
            spellTargetImplicitSearcher.Initialise(context.Spell.Caster, context.Spell.Parameters);
            spellTargetImplicitSearcher.SelectTargets(implicitTargets);

            foreach (ITelegraph telegraph in context.Telegraphs)
            {
                ISpellTargetImplicitTelegraphFilter telegraphFilter = spellTargetImplicitTelegraphFilterFactory.Resolve();
                telegraphFilter.Initialise(telegraph, context.Spell.Caster);
                telegraphFilter.Filter(implicitTargets);
            }

            spellTargetImplicitConstraintFilter.Initialise(context.Spell.Parameters.SpellInfo.AoeTargetConstraints);
            spellTargetImplicitConstraintFilter.Filter(implicitTargets);

            // add targets...
            foreach (ISpellTargetImplicit implicitTarget in implicitTargets)
                if (implicitTarget.Result == null)
                    context.SpellTargets.AddTarget(SpellEffectTargetFlags.ImplicitTarget, implicitTarget.Entity);
        }
    }
}
