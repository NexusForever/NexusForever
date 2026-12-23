using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Proc;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Game.Static.Spell.Proc;
using NexusForever.Network.World.Combat;
using NexusForever.Network.World.Message.Model;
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

            uint health = target.Health;
            target.TakeDamage(executorContext.SpellExecutorContext.Spell.Caster, executorContext.DamageDescription);

            if (target.Health < health)
                HandleLifesteal(damageCalculator, executorContext.SpellExecutorContext.Spell.Caster, health - target.Health);

            if (executorContext.SpellExecutorContext.Spell.Caster is IPlayer player)
                player.Map.PublicEventManager.UpdateStat(player, PublicEventStat.Damage, executorContext.DamageDescription.AdjustedDamage + (executorContext.DamageDescription.MultiHit?.AdjustedDamage ?? 0u));

            return SpellEffectExecutionResult.Ok;
        }

        /// <summary>
        /// Heal the caster for a share of the health the target has lost.
        /// </summary>
        private static void HandleLifesteal(IDamageCalculator damageCalculator, IUnitEntity caster, uint healthLost)
        {
            float lifesteal = damageCalculator.GetRatingPercentMod(Property.RatingLifesteal, caster);
            if (lifesteal <= 0f)
                return;

            uint amount = (uint)MathF.Round(healthLost * lifesteal);
            caster.ModifyHealth(amount, DamageType.Heal, caster);

            // The client expects this before the result of the damage, combat logs of the executor are sent after it.
            // The amount is not reduced if the caster is missing less health.
            caster.EnqueueToVisible(new ServerCombatLog
            {
                CombatLog = new CombatLogLifesteal
                {
                    UnitId       = caster.Guid,
                    HealthStolen = amount
                }
            }, true);
        }
    }
}
