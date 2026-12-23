using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Search;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target.Implicit;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Target.Implicit
{
    public class SpellTargetImplicitSearcher : ISpellTargetImplicitSearcher
    {
        private IUnitEntity caster;
        private Vector3 initialPosition;
        private float maxRange;

        #region Dependency Injection

        private readonly ISearchCheckSpellTargetImplicit searchCheck;
        private readonly IFactory<ISpellTargetImplicit> spellTargetFactory;

        public SpellTargetImplicitSearcher(
            ISearchCheckSpellTargetImplicit searchCheck,
            IFactory<ISpellTargetImplicit> spellTargetFactory)
        {
            this.searchCheck        = searchCheck;
            this.spellTargetFactory = spellTargetFactory;
        }

        #endregion

        public void Initialise(ISpell spell)
        {
            if (caster != null)
                throw new InvalidOperationException();

            caster   = spell.Caster;
            maxRange = spell.Entry.TargetMaxRange;

            initialPosition = caster.Position;
            if (spell.Parameters.PositionalUnitId > 0)
            {
                IWorldEntity positionalUnit = caster.GetVisible<IWorldEntity>(spell.Parameters.PositionalUnitId);
                if (positionalUnit == null)
                    throw new InvalidOperationException();

                initialPosition = positionalUnit.Position;
            }

            searchCheck.Initialise(caster, initialPosition, maxRange, spell.Parameters.SpellInfo.BaseInfo.TargetMechanics.Flags);
        }

        public void SelectTargets(List<ISpellTargetImplicit> implicitTargets)
        {
            // TODO: Use Target Type to calculate positions
            foreach (IUnitEntity target in caster.Map.Search(initialPosition, maxRange, searchCheck))
            {
                ISpellTargetImplicit spellTarget = spellTargetFactory.Resolve();
                spellTarget.Initialise(target);
                spellTarget.Distance = Vector3.Distance(caster.Position, target.Position);
                implicitTargets.Add(spellTarget);
            }
        }
    }
}
