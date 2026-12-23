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
using NexusForever.Shared.Game;

namespace NexusForever.Game.Spell.Type
{
    public class SpellAura : Spell
    {
        public override CastMethod CastMethod => CastMethod.Aura;

        private readonly UpdateTimer auraExecute = new(TimeSpan.FromMilliseconds(100));

        private readonly HashSet<uint> auraTargets = [];

        #region Dependency Injection

        private readonly ILogger<SpellAura> log;
        private readonly ISpellExecutorFactory spellExecutorFactory;
        private readonly ICreatureInfoManager creatureInfoManager;
        private readonly ISpellTargetSelectorFactory spellTargetSelectorFactory;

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
            IScriptManager scriptManager,
            ISpellTargetSelectorFactory spellTargetSelectorFactory)
            : base(log, spellEventCollection, initialPositionCollection, spellTargetInfoCollection, spellExecutorFactory,
                spellTargetUpdateContext, globalSpellManager, castResultValidatorManager, disableManager, scriptManager)
        {
            this.log                        = log;
            this.spellExecutorFactory       = spellExecutorFactory;
            this.creatureInfoManager        = creatureInfoManager;
            this.spellTargetSelectorFactory = spellTargetSelectorFactory;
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

            UpdateTargets(lastTick);
        }

        private void UpdateTargets(double lastTick)
        {
            auraExecute.Update(lastTick);
            if (!auraExecute.HasElapsed)
                return;

            var selectorContext = spellTargetSelectorFactory.GetSpellTargetSelectorContext<ISpellTargetSelectorContext>();
            selectorContext.Initialise(this, telegraphs);

            var targetSelector = spellTargetSelectorFactory.GetSpellTargetSelector<ISpellTargetSelector>();
            targetSelector.SelectTargets(selectorContext);

            HandleInRangeTargets(selectorContext);
            HandleOutOfRangeTargets(selectorContext);

            auraExecute.Reset();
        }

        private void HandleInRangeTargets(ISpellTargetSelectorContext selectorContext)
        {
            var newTargets = new List<ISpellTarget>();
            foreach (ISpellTarget spellTarget in selectorContext.SpellTargets.GetTargets(SpellEffectTargetFlags.ImplicitTarget))
            {
                if (!auraTargets.Add(spellTarget.Entity.Guid))
                    continue;

                newTargets.Add(spellTarget);

                log.LogTrace($"Adding target {spellTarget.Entity.Guid} from aura for spell {Parameters.SpellInfo.Entry.Id}");
            }

            if (newTargets.Count == 0)
                return;

            var executorContext = spellExecutorFactory.GetSpellExecutorContext<IAuraSpellExecutorContext>();
            executorContext.Initialise(this, events, spellTargets);
            executorContext.Initialise(newTargets);

            foreach (Spell4EffectsEntry entry in Parameters.SpellInfo.Effects)
                if (CanExecuteEffect(entry))
                    executorContext.AddSpellEffect(Caster.SpellModificationManager.GetSpellEffectEntry(Parameters.SpellInfo, entry));

            var executor = spellExecutorFactory.GetSpellExecutor<IAuraSpellExecutor>();
            executor.Initialise(executorContext);
            executor.Execute();
        }

        private void HandleOutOfRangeTargets(ISpellTargetSelectorContext selectorContext)
        {
            var removalTargets = new List<uint>();
            foreach (uint guid in auraTargets)
            {
                ISpellTarget target = selectorContext.SpellTargets.GetTarget(guid, SpellEffectTargetFlags.ImplicitTarget);
                if (target != null)
                    continue;

                removalTargets.Add(guid);

                log.LogTrace($"Removing target {guid} from aura for spell {Parameters.SpellInfo.Entry.Id}");
            }

            foreach (uint guid in removalTargets)
            {
                auraTargets.Remove(guid);

                ISpellTargetInfo targetInfo = spellTargets.GetSpellTargetInfo(guid);
                if (targetInfo == null)
                    continue;

                // client only removes target cancel only effects
                foreach (ISpellTargetEffectInfo targetEffectInfo in targetInfo.GetSpellTargetEffectInfos())
                    if (targetEffectInfo.Entry.Flags.HasFlag(SpellEffectFlags.CancelOnly))
                        targetEffectInfo.Finish();

                Caster.EnqueueToVisible(new ServerSpellAuraCancel
                {
                    ServerUniqueId = CastingId,
                    TargetUnitId   = targetInfo.Guid
                }, true);
            }
        }

        public override bool Cast()
        {
            if (!base.Cast())
                return false;

            uint castTime = Parameters.CastTimeOverride > -1 ? (uint)Parameters.CastTimeOverride : Entry.CastTime;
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

            if (Parameters.SpellInfo.Entry.SpellDuration > 0 && Parameters.SpellInfo.Entry.SpellDuration < uint.MaxValue)
                events.EnqueueEvent(new SpellEvent(Parameters.SpellInfo.Entry.SpellDuration / 1000d, Finish));

            if (Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe > 0)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe);
                if (creatureInfo == null)
                    return false;

                IUnitEntity entity = null;
                entity = Caster.SummonFactory.Summon<INonPlayerEntity>(creatureInfo, Caster.Position, Caster.Rotation, () =>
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

        /// <summary>
        /// Update the guid of the caster after it was added to another map.
        /// </summary>
        /// <remarks>
        /// Targets other than the caster are removed, they are still on the previous map.
        /// </remarks>
        public override void UpdateCasterGuid(uint previousGuid)
        {
            base.UpdateCasterGuid(previousGuid);

            bool isTarget = auraTargets.Contains(previousGuid);
            auraTargets.Clear();

            if (isTarget)
                auraTargets.Add(Caster.Guid);
        }

        protected override bool _IsCasting()
        {
            return base._IsCasting() && status == SpellStatus.Casting;
        }

        protected override void Execute(bool handleCDAndCost = true)
        {
            base.Execute(handleCDAndCost);

            // capture any initial spell targets that are already inrange on execute
            foreach (ISpellTargetInfo spellTarget in spellTargets.GetSpellTargetInfo())
                if ((spellTarget.Flags & SpellEffectTargetFlags.ImplicitTarget) != 0)
                    auraTargets.Add(spellTarget.Guid);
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
