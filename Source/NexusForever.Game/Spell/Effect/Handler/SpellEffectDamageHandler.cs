using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Proc;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Game.Static.Spell.Proc;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.Damage)]
    public class SpellEffectDamageHandler : ISpellEffectApplyHandler<ISpellEffectDamageData>
    {
        #region Dependency Injection

        private readonly IFactory<IDamageCalculator> damageCalculatorFactory;
        private readonly IFactory<IProcParameters> procParameterFactory;

        public SpellEffectDamageHandler(
            IFactory<IDamageCalculator> damageCalculatorFactory,
            IFactory<IProcParameters> procParameterFactory)
        {
            this.damageCalculatorFactory = damageCalculatorFactory;
            this.procParameterFactory    = procParameterFactory;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectDamageData data)
        {
            if (!target.CanAttack(executorContext.SpellExecutorContext.Spell.Caster))
                return SpellEffectExecutionResult.PreventEffect;

            IDamageCalculator damageCalculator = damageCalculatorFactory.Resolve();
            damageCalculator.CalculateDamage(executorContext, target);

            if (executorContext.DamageDescription == null)
                return SpellEffectExecutionResult.Ok;

            if (executorContext.DamageDescription.CombatResult == CombatResult.Critical)
            {
                IProcParameters parameters = procParameterFactory.Resolve();
                parameters.Target = target;
                executorContext.SpellExecutorContext.Spell.Caster.ProcManager.TriggerProc(ProcType.CriticalDamage, parameters);
            }

            target.TakeDamage(executorContext.SpellExecutorContext.Spell.Caster, executorContext.DamageDescription);

            if (executorContext.SpellExecutorContext.Spell.Caster is IPlayer player)
            {
                uint damage = executorContext.DamageDescription.AdjustedDamage;

                // the second hit is not applied if the first hit already killed the target
                bool killedByFirstHit = executorContext.DamageDescription.KilledTarget && executorContext.DamageDescription.OverkillAmount >= 0;
                if (executorContext.DamageDescription.MultiHit != null && !killedByFirstHit)
                    damage += executorContext.DamageDescription.MultiHit.AdjustedDamage;

                player.Map.PublicEventManager.UpdateStat(player, PublicEventStat.Damage, damage);
            }

            return SpellEffectExecutionResult.Ok;
        }
    }
}
