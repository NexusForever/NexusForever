using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    public class BaseSpellApplicationExecutor : BaseSpellExecutor
    {
        private readonly Dictionary<uint /*guid*/, CombatResult> combatResults = [];

        #region Dependency Injeciton

        private readonly IPrerequisiteManager prerequisiteManager;
        private readonly IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory;
        private readonly IFactory<IDamageCalculator> damageCalculatorFactory;

        public BaseSpellApplicationExecutor(
            IPrerequisiteManager prerequisiteManager,
            IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory,
            IFactory<IDamageCalculator> damageCalculatorFactory)
        {
            this.prerequisiteManager          = prerequisiteManager;
            this.spellTargetEffectInfoFactory = spellTargetEffectInfoFactory;
            this.damageCalculatorFactory      = damageCalculatorFactory;
        }

        #endregion

        /// <summary>
        /// Return the <see cref="CombatResult"/> of this execution for the supplied <see cref="ISpellTarget"/>.
        /// </summary>
        /// <remarks>
        /// The result is calculated once and shared by all effects on the target, a target that isn't attacked by a damage effect is always hit.
        /// </remarks>
        protected CombatResult GetCombatResult(ISpellExecutorContext executorContext, IEnumerable<Spell4EffectsEntry> spellEffects, ISpellTarget spellTarget)
        {
            if (combatResults.TryGetValue(spellTarget.Entity.Guid, out CombatResult combatResult))
                return combatResult;

            bool isAttacked = spellEffects.Any(e => e.EffectType == SpellEffectType.Damage && (e.TargetFlags & spellTarget.Flags) != 0)
                && spellTarget.Entity.CanAttack(executorContext.Spell.Caster);

            combatResult = isAttacked
                ? damageCalculatorFactory.Resolve().CalculateCombatResult(executorContext, spellTarget.Entity)
                : CombatResult.Hit;

            combatResults.Add(spellTarget.Entity.Guid, combatResult);
            return combatResult;
        }

        /// <summary>
        /// Return whether the target with the supplied guid deflected this execution.
        /// </summary>
        protected bool HasDeflected(uint guid)
        {
            return combatResults.TryGetValue(guid, out CombatResult combatResult) && combatResult == CombatResult.Avoid;
        }

        protected ISpellTargetEffectInfo CreateSpellEffectTargetInfo(Spell4EffectsEntry spell4EffectsEntry, ISpellTargetInfo targetInfo)
        {
            // TODO: replace with proper calculation including missiles
            TimeSpan effectDelay = TimeSpan.FromMilliseconds(spell4EffectsEntry.DelayTime);

            ISpellTargetEffectInfo spellTargetEffectInfo = spellTargetEffectInfoFactory.Resolve();
            spellTargetEffectInfo.Initialise(targetInfo, spell4EffectsEntry, effectDelay.TotalMilliseconds > 0 ? effectDelay : null);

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
