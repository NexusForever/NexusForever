using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Spell.Event;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Script;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Spell.Type
{
    public class SpellAura : Spell
    {
        public override CastMethod CastMethod => CastMethod.Aura;

        private readonly UpdateTimer auraExecute = new(TimeSpan.FromMilliseconds(100));
        private readonly Dictionary<Spell4EffectsEntry, UpdateTimer> effectRetriggerTimers = [];

        #region Dependency Injection

        private readonly ILogger<SpellAura> log;
        private readonly ISpellTargetInfoCollection spellTargetInfoCollection;
        private readonly ISpellExecutorFactory spellExecutorFactory;
        private readonly ICreatureInfoManager creatureInfoManager;

        public SpellAura(
            ILogger<SpellAura> log,
            ISpellEventCollection spellEventCollection,
            IInitialPositionCollection initialPositionCollection,
            ISpellTargetInfoCollection spellTargetInfoCollection,
            ISpellExecutorFactory spellExecutorFactory,
            ISpellTargetUpdateContext spellTargetUpdateContext,
            ICreatureInfoManager creatureInfoManager,
            IGlobalSpellManager globalSpellManager,
            ICastResultValidatorManager castResultValidatorManager,
            IDisableManager disableManager,
            IScriptManager scriptManager)
            : base(log, spellEventCollection, initialPositionCollection, spellTargetInfoCollection, spellExecutorFactory,
                spellTargetUpdateContext, globalSpellManager, castResultValidatorManager, disableManager, scriptManager)
        {
            this.log                       = log;
            this.spellTargetInfoCollection = spellTargetInfoCollection;
            this.spellExecutorFactory      = spellExecutorFactory;
            this.creatureInfoManager       = creatureInfoManager;
        }

        #endregion

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            if (status != SpellStatus.Executing)
                return;

            HandleOutOfRangeTargets(lastTick);
            HandleEffectTicks(lastTick);
        }

        private void HandleOutOfRangeTargets(double lastTick)
        {
            auraExecute.Update(lastTick);
            if (!auraExecute.HasElapsed)
                return;

            var selectorContext = LegacyServiceProvider.Provider.GetService<ISpellTargetSelectorContext>();
            selectorContext.Initialise(this, telegraphs);

            var targetSelector = LegacyServiceProvider.Provider.GetService<ISpellTargetSelector>();
            targetSelector.SelectTargets(selectorContext);

            foreach (ISpellTargetInfo targetInfo in spellTargetInfoCollection.GetSpellTargetInfo())
            {
                ISpellTarget target = selectorContext.SpellTargets.GetTarget(targetInfo.Guid, SpellEffectTargetFlags.ImplicitTarget);
                if (target == null)
                    targetInfo.Finish();
            }

            auraExecute.Reset();
        }

        private void HandleEffectTicks(double lastTick)
        {
            var executorContext = spellExecutorFactory.GetSpellExecutorContext<IStandardSpellExecutorContext>();
            executorContext.Initialise(this, events, spellTargets);
            executorContext.Initialise(initialPositions);

            foreach ((Spell4EffectsEntry effect, UpdateTimer updateTimer) in effectRetriggerTimers)
            {
                updateTimer.Update(lastTick);
                if (updateTimer.HasElapsed)
                {
                    updateTimer.Reset();
                    executorContext.AddSpellEffect(effect);
                }
            }

            Execute(executorContext);
        }

        public override bool Cast()
        {
            if (!base.Cast())
                return false;

            uint castTime = Parameters.CastTimeOverride > -1 ? (uint)Parameters.CastTimeOverride : Parameters.SpellInfo.Entry.CastTime;
            events.EnqueueEvent(new SpellEvent(castTime / 1000d, () =>
            {
                SpellStatus previousStatus = status;
                if ((Phase == 0 || Phase == 255) && previousStatus != SpellStatus.Executing)
                {
                    if (!ConsumeResources())
                    {
                        Finish();
                        return;
                    }
                }
                Execute(false);
            })); // enqueue spell to be executed after cast time

            foreach (Spell4EffectsEntry effect in Parameters.SpellInfo.Effects.Where(i => i.TickTime > 0))
                effectRetriggerTimers.Add(effect, new UpdateTimer(TimeSpan.FromMilliseconds(effect.TickTime)));

            if (Parameters.SpellInfo.Entry.SpellDuration > 0 && Parameters.SpellInfo.Entry.SpellDuration < uint.MaxValue)
                events.EnqueueEvent(new SpellEvent(Parameters.SpellInfo.Entry.SpellDuration / 1000d, Finish));

            if (Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe > 0)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe);
                if (creatureInfo == null)
                    return false;

                IWorldEntity entity = null;
                entity = Caster.SummonFactory.Summon<IWorldEntity>(creatureInfo, Caster.Position, Caster.Rotation, () =>
                {
                    Parameters.PositionalUnitId = entity.Guid;

                    status = SpellStatus.Casting;
                    log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
                });
            }
            else
            {
                status = SpellStatus.Casting;
                log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
            }
            return true;
        }

        protected override bool _IsCasting()
        {
            return base._IsCasting() && status == SpellStatus.Casting;
        }

        protected override bool CanExecuteEffect(Spell4EffectsEntry spell4EffectsEntry)
        {
            if (effectRetriggerTimers.TryGetValue(spell4EffectsEntry, out UpdateTimer updateTimer)
                && !updateTimer.HasElapsed)
                return false;

            return base.CanExecuteEffect(spell4EffectsEntry);
        }

        // TODO: research more, when should this be sent?
        private void SendBuffsApplied(List<uint> unitIds)
        {
            if (unitIds.Count == 0)
                return;

            var serverSpellBuffsApply = new ServerSpellBuffsUpdate();
            foreach (uint unitId in unitIds)
            {
                serverSpellBuffsApply.Buffs.Add(new ServerSpellBuffsUpdate.BuffInfo
                {
                    ServerUniqueId = CastingId,
                    TargetUnitId   = unitId,
                    BuffCount      = 1 // TODO: If something stacks, we may need to grab this from the target unit
                });
            }

            Caster.EnqueueToVisible(serverSpellBuffsApply, true);
        }

        // TODO: research more, when should this be sent?
        private void SendRemoveBuff(uint unitId)
        {
            if (!Parameters.SpellInfo.BaseInfo.HasIcon)
                throw new InvalidOperationException();

            Caster.EnqueueToVisible(new ServerSpellBuffRemoveSingle
            {
                ServerUniqueId = CastingId,
                TargetUnitId   = unitId
            }, true);
        }
    }
}
