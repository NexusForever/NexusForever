using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetCollection : ISpellTargetCollection
    {
        private readonly Dictionary<uint, ISpellTarget> targets = [];

        #region Dependency Injection

        private readonly IFactory<ISpellTarget> spellTargetFactory;

        public SpellTargetCollection(
            IFactory<ISpellTarget> spellTargetFactory)
        {
            this.spellTargetFactory = spellTargetFactory;
        }

        #endregion

        /// <summary>
        /// Add <see cref="IUnitEntity"/> target to the collection with the specified <see cref="SpellEffectTargetFlags"/>.
        /// </summary>
        public void AddTarget(SpellEffectTargetFlags flags, IUnitEntity entity)
        {
            if (targets.TryGetValue(entity.Guid, out ISpellTarget target))
                target.Flags |= flags;
            else
            {
                ISpellTarget spellTarget = spellTargetFactory.Resolve();
                spellTarget.Initialise(entity);
                spellTarget.Flags = flags;
                targets.Add(entity.Guid, spellTarget);
            }
        }

        /// <summary>
        /// Return <see cref="IUnitEntity"/> target with the specified guid and <see cref="SpellEffectTargetFlags"/>.
        /// </summary>
        public ISpellTarget GetTarget(uint guid, SpellEffectTargetFlags flags)
        {
            if (targets.TryGetValue(guid, out ISpellTarget target) && target.Flags.HasFlag(flags))
                return target;

            return null;
        }

        /// <summary>
        /// Return all <see cref="IUnitEntity"/> targets with the specified <see cref="SpellEffectTargetFlags"/>.
        /// </summary>
        public IEnumerable<ISpellTarget> GetTargets(SpellEffectTargetFlags flags)
        {
            return targets.Values.Where(t => (t.Flags & flags) != 0);
        }

        public IEnumerable<ISpellTarget> GetTargets()
        {
            return targets.Values;
        }
    }
}
