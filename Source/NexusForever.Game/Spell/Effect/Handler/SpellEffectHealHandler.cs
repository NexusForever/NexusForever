using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.Heal)]
    public class SpellEffectHealHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly IFactory<IDamageCalculator> damageCalculatorFactory;

        public SpellEffectHealHandler(
            IFactory<IDamageCalculator> damageCalculatorFactory)
        {
            this.damageCalculatorFactory = damageCalculatorFactory;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectDefaultData data)
        {
            IUnitEntity caster = executorContext.SpellExecutorContext.Spell.Caster;
            if (!target.IsAlive || (target != caster && caster.CanAttack(target)))
                return SpellEffectExecutionResult.PreventEffect;

            IDamageCalculator damageCalculator = damageCalculatorFactory.Resolve();
            damageCalculator.CalculateHeal(executorContext, target);

            IDamageDescription heal = executorContext.DamageDescription;
            target.TakeHeal(caster, heal);

            if (caster is IPlayer player)
            {
                player.Map.PublicEventManager.UpdateStat(player, PublicEventStat.Healed, heal.AdjustedDamage + (heal.MultiHit?.AdjustedDamage ?? 0u));
                player.Map.PublicEventManager.UpdateStat(player, PublicEventStat.Overhealed, heal.OverhealAmount + (heal.MultiHit?.OverhealAmount ?? 0u));
            }

            return SpellEffectExecutionResult.Ok;
        }
    }
}
