using NexusForever.Game.Abstract.Combat.CrowdControl;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Combat.CrowdControl;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Combat;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Combat.CrowdControl;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.CCStateSet)]
    public class SpellEffectCCStateSetHandler : ISpellEffectApplyHandler<ISpellEffectCCStateSetData>, ISpellEffectRemoveHandler<ISpellEffectCCStateSetData>
    {
        #region Dependency Injection

        private readonly ICrowdControlFactory crowdControlFactory;

        public SpellEffectCCStateSetHandler(
            ICrowdControlFactory crowdControlFactory)
        {
            this.crowdControlFactory = crowdControlFactory;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectCCStateSetData data)
        {
            CombatLogCCState combatLog = ApplyInternal(executorContext, target, data);
            executorContext.SpellExecutorContext.AddCombatLog(combatLog);
            return combatLog.Result == CCStateApplyRulesResult.Ok ? SpellEffectExecutionResult.Ok : SpellEffectExecutionResult.PreventEffect;
        }

        private CombatLogCCState ApplyInternal(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectCCStateSetData data)
        {
            if (target.CreatureInfo != null)
            {
                int flag = 1 << (int)data.CCState.Id;
                if ((target.CreatureInfo.Entry.CcStateImmunitiesFlags & flag) != 0)
                    return BuildCombatLog(data.CCState, CCStateApplyRulesResult.TargetImmune, executorContext.SpellExecutorContext.Spell, target);
            }

            if (target.MaxInterruptArmour == -1)
                return BuildCombatLog(data.CCState, CCStateApplyRulesResult.TargetInfiniteInterruptArmor, executorContext.SpellExecutorContext.Spell, target);

            ICrowdControlApplyResult result = target.CrowdControlManager.CanApplyCCEffect(data.CCState.Id);
            if (result.Result != CCStateApplyRulesResult.Ok)
                return BuildCombatLog(data.CCState, result.Result, executorContext.SpellExecutorContext.Spell, target);

            if (result.NewDuration != null)
                executorContext.SetDuration(result.NewDuration.Value);

            uint reduction = data.InterruptArmourReduction != 0u ? data.InterruptArmourReduction : 1u;
            uint remainder = reduction;
            target.CrowdControlManager.RemoveInterruptArmour(ref remainder);

            if (remainder == 0)
                return BuildCombatLog(data.CCState, CCStateApplyRulesResult.TargetInterruptArmorReduced, executorContext.SpellExecutorContext.Spell, target, reduction - remainder);

            if (target.HasSpell(s => s.IsCasting, out ISpell castedSpell))
                castedSpell.CancelCast(CastResult.CCInterrupt);

            ICrowdControlApplyHandler handler = crowdControlFactory.GetApplyHandler(data.CCState.Id);
            handler?.Apply(target, executorContext.SpellTargetEffectInfo, data);

            target.CrowdControlManager.AddCCEffect(data.CCState.Id, executorContext.SpellTargetEffectInfo);

            target.EnqueueToVisible(new ServerEntityCCStateSet
            {
                UnitId              = target.Guid,
                CCType              = data.CCState.Id,
                SpellEffectUniqueId = executorContext.SpellTargetEffectInfo.EffectId
            }, true);

            return BuildCombatLog(data.CCState, CCStateApplyRulesResult.Ok, executorContext.SpellExecutorContext.Spell, target, reduction - remainder);
        }

        /// <summary>
        /// Handle <see cref="ISpell"/> effect remove on <see cref="IUnitEntity"/> target.
        /// </summary>
        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectCCStateSetData data)
        {
            ICrowdControlRemoveHandler handler = crowdControlFactory.GetRemoveHandler(data.CCState.Id);
            handler?.Remove(target, info, data);

            target.CrowdControlManager.RemoveCCEffect(data.CCState.Id);

            target.EnqueueToVisible(new ServerCombatLog
            {
                CombatLog = BuildCombatLog(data.CCState, CCStateApplyRulesResult.Ok, spell, target, 0u, true)
            }, true);

            target.EnqueueToVisible(new ServerEntityCCStateRemove
            {
                UnitId              = target.Guid,
                CCType              = data.CCState.Id,
                SpellCastUniqueId   = spell.CastingId,
                SpellEffectUniqueId = info.EffectId,
                Removed             = true
            }, true);
        }

        private static CombatLogCCState BuildCombatLog(CCStatesEntry ccStateEntry, CCStateApplyRulesResult result, ISpell spell, IUnitEntity target, uint interruptArmorTaken = 0u, bool removed = false)
        {
            return new CombatLogCCState
            {
                State                       = ccStateEntry.Id,
                Result                      = result,
                CcStateDiminishingReturnsId = (ushort)ccStateEntry.CcStateDiminishingReturnsId,
                InterruptArmorTaken         = interruptArmorTaken,
                BRemoved                    = removed,
                CastData                    = new CombatLogCastData
                {
                    CasterId     = spell.Caster.Guid,
                    TargetId     = target.Guid,
                    SpellId      = spell.Spell4Id,
                    CombatResult = CombatResult.Hit
                }
            };
        }
    }
}
