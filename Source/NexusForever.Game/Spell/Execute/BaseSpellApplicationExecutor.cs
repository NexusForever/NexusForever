using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    public class BaseSpellApplicationExecutor : BaseSpellExecutor
    {
        #region Dependency Injeciton

        private readonly IPrerequisiteManager prerequisiteManager;
        private readonly IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory;
        private readonly IDamageCalculator damageCalculator;

        public BaseSpellApplicationExecutor(
            IPrerequisiteManager prerequisiteManager,
            IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory,
            IDamageCalculator damageCalculator)
        {
            this.prerequisiteManager          = prerequisiteManager;
            this.spellTargetEffectInfoFactory = spellTargetEffectInfoFactory;
            this.damageCalculator             = damageCalculator;
        }

        #endregion

        protected ISpellTargetEffectInfo CreateSpellEffectTargetInfo(Spell4EffectsEntry spell4EffectsEntry, ISpellTargetInfo targetInfo)
        {
            // TODO: replace with proper calculation including missiles
            TimeSpan effectDelay = TimeSpan.FromMilliseconds(spell4EffectsEntry.DelayTime);

            ISpellTargetEffectInfo spellTargetEffectInfo = spellTargetEffectInfoFactory.Resolve();
            spellTargetEffectInfo.Initialise(targetInfo, spell4EffectsEntry, effectDelay.TotalMilliseconds > 0 ? effectDelay : null);

            // a heal is fixed at the cast, also when its first application is delayed
            if (spell4EffectsEntry.EffectType is SpellEffectType.Heal or SpellEffectType.HealShields)
            {
                IUnitEntity target = targetInfo.GetTarget();
                if (target != null)
                    spellTargetEffectInfo.SetBaseHeal(damageCalculator.CalculateBaseHeal(targetInfo.Collection.Spell, target, spell4EffectsEntry));
            }

            return spellTargetEffectInfo;
        }

        protected bool CheckEffectApplyPrerequisites(Spell4EffectsEntry spell4EffectsEntry, IUnitEntity unit, SpellEffectTargetFlags targetFlags)
        {
            // TODO: Possibly update PrerequisiteManager to handle other units
            if (unit is not IPlayer player)
                return true;

            uint prerequisiteId = (targetFlags & SpellEffectTargetFlags.Caster) != 0
                ? spell4EffectsEntry.PrerequisiteIdCasterApply
                : spell4EffectsEntry.PrerequisiteIdTargetApply;

            return prerequisiteId == 0 || prerequisiteManager.Meets(player, prerequisiteId);
        }
    }
}
