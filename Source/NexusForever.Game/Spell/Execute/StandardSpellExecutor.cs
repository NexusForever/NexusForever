using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    /// <summary>
    /// Spell executor for initial spell execution for all spell types.
    /// </summary>
    public class StandardSpellExecutor : BaseSpellApplicationExecutor, IStandardSpellExecutor
    {
        private IStandardSpellExecutorContext executorContext;

        #region Dependency Injection

        private readonly ILogger<StandardSpellExecutor> log;
        private readonly ISpellTargetSelectorContext spellTargetSelectorContext;
        private readonly IEnumerable<ISpellTargetSelector> spellTargetSelectors;
        private readonly IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory;

        public StandardSpellExecutor(
            ILogger<StandardSpellExecutor> log,
            ISpellTargetSelectorContext spellTargetSelectorContext,
            IEnumerable<ISpellTargetSelector> spellTargetSelectors,
            IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory,
            IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory,
            IPrerequisiteManager prerequisiteManager,
            IDamageCalculator damageCalculator)
            : base(prerequisiteManager, spellTargetEffectInfoFactory, damageCalculator)
        {
            this.log                          = log;
            this.spellTargetSelectorContext   = spellTargetSelectorContext;
            this.spellTargetSelectors         = spellTargetSelectors;
            this.effectExecutorContextFactory = effectExecutorContextFactory;
        }

        #endregion

        public void Initialise(IStandardSpellExecutorContext executorContext)
        {
            this.executorContext = executorContext;
            base.Initialise(executorContext);
        }

        public override void Execute()
        {
            log.LogTrace($"Executing spell {executorContext.Spell.Spell4Id} for caster {executorContext.Spell.Caster.Guid}");

            SelectTargets();
            ExecuteEffects();
            SendSpellGo();

            base.Execute();

            log.LogTrace($"Finished executing spell for spell {executorContext.Spell.Spell4Id}");
        }

        private void SelectTargets()
        {
            log.LogTrace($"Selecting targets for spell {executorContext.Spell.Spell4Id}");

            spellTargetSelectorContext.Initialise(executorContext.Spell, executorContext.GetTelegraphs());
            foreach (ISpellTargetSelector spellTargetSelector in spellTargetSelectors)
                spellTargetSelector.SelectTargets(spellTargetSelectorContext);

            if ((executorContext.Spell.Parameters.SpellInfo.Entry.PropertyFlags & SpellPropertyFlags.InitialPosition) != 0)
                foreach (ISpellTarget spellTarget in spellTargetSelectorContext.SpellTargets.GetTargets())
                    executorContext.InitialPositions.AddInitialPosition(spellTarget);
        }

        private void ExecuteEffects()
        {
            log.LogTrace($"Executing effects for spell {executorContext.Spell.Spell4Id}");

            foreach (Spell4EffectsEntry spell4EffectsEntry in executorContext.GetSpellEffects())
                ExecuteEffect(spell4EffectsEntry);
        }

        private void ExecuteEffect(Spell4EffectsEntry spell4EffectsEntry)
        {
            log.LogTrace($"Executing effect {spell4EffectsEntry.Id} for spell {executorContext.Spell.Spell4Id}");

            foreach (ISpellTarget spellTarget in spellTargetSelectorContext.SpellTargets.GetTargets(spell4EffectsEntry.TargetFlags))
            {
                if (!CheckEffectApplyPrerequisites(spell4EffectsEntry, spellTarget.Entity, spellTarget.Flags))
                    continue;

                ISpellTargetInfo spellTargetInfo = executorContext.SpellTargets.GetSpellTargetInfo(spellTarget);
                if (spellTargetInfo == null)
                {
                    FinishPreviousCasts(spellTarget.Entity);
                    spellTargetInfo = executorContext.SpellTargets.CreateSpellTargetInfo(spellTarget);
                }

                Execute(spell4EffectsEntry, spellTargetInfo);
            }
        }

        /// <summary>
        /// Finish previous casts of the same base spell on the target if the stack group only allows a single one.
        /// </summary>
        /// <remarks>
        /// TODO: Other spells of the same stack group, stack caps above 1 and the other stack types are not handled.
        /// </remarks>
        private void FinishPreviousCasts(IUnitEntity target)
        {
            ISpell spell = executorContext.Spell;

            Spell4StackGroupEntry stackGroup = spell.Parameters.SpellInfo.StackGroup;
            if (stackGroup == null || stackGroup.StackCap != 1)
                return;

            List<IUnitEntity> casters = stackGroup.StackTypeEnum switch
            {
                SpellStackType.PerTarget => target.GetVisible().OfType<IUnitEntity>().ToList(),
                SpellStackType.PerCaster => [spell.Caster],
                _                        => []
            };

            foreach (IUnitEntity caster in casters)
            {
                foreach (ISpell previousSpell in caster.GetSpellsByBaseSpellId(spell.Parameters.SpellInfo.BaseInfo.Entry.Id))
                {
                    if (previousSpell.CastingId >= spell.CastingId)
                        continue;

                    // a proxy can be another tier of its parent, it must not finish the cast it belongs to
                    if (previousSpell.Parameters.SpellInfo == spell.Parameters.ParentSpellInfo)
                        continue;

                    previousSpell.FinishTarget(target);
                }
            }
        }

        private void Execute(Spell4EffectsEntry spell4EffectsEntry, ISpellTargetInfo targetInfo)
        {
            log.LogTrace($"Executing effect {spell4EffectsEntry.Id} for target {executorContext.Spell.Caster.Guid} for spell {executorContext.Spell.Spell4Id}");

            ISpellEffectExecutorContext effectExecutorContext = effectExecutorContextFactory.Resolve();

            ISpellTargetEffectInfo spellTargetEffectInfo = targetInfo.GetSpellTargetEffectInfo(spell4EffectsEntry);
            if (spellTargetEffectInfo == null)
            {
                spellTargetEffectInfo = CreateSpellEffectTargetInfo(spell4EffectsEntry, targetInfo);
                if (spellTargetEffectInfo.Delay != null)
                {
                    log.LogTrace($"Effect {spell4EffectsEntry.Id} has a delay of {spellTargetEffectInfo.Delay.ToString()}.");

                    targetInfo.AddSpellTargetEffectInfo(spellTargetEffectInfo);
                    return;
                }

                effectExecutorContext.Initialise(executorContext, spellTargetEffectInfo);

                SpellEffectExecutionResult result = spellTargetEffectInfo.Execute(effectExecutorContext);
                if (result is SpellEffectExecutionResult.Ok or SpellEffectExecutionResult.NoHandler)
                    targetInfo.AddSpellTargetEffectInfo(spellTargetEffectInfo);
            }
            else
            {
                effectExecutorContext.Initialise(executorContext, spellTargetEffectInfo);

                SpellEffectExecutionResult result = spellTargetEffectInfo.Execute(effectExecutorContext);
                if (result == SpellEffectExecutionResult.PreventEffect)
                {
                    spellTargetEffectInfo.Finish();
                    return;
                }
            }

            if (effectExecutorContext.DamageDescription != null)
                spellTargetEffectInfo.AddDamage(effectExecutorContext.DamageDescription);

            if (effectExecutorContext.Duration != null)
                spellTargetEffectInfo.SetDuration(effectExecutorContext.Duration);
        }

        protected void HandleProxies()
        {
            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Evaluate();

            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Cast(executorContext.Spell.Caster, executorContext.Events);
        }

        private void SendSpellGo()
        {
            var serverSpellGo = new ServerSpellGo
            {
                ServerUniqueId     = executorContext.Spell.CastingId,
                PrimaryDestination = new Position(GetPrimaryDestination()),
                Phase              = executorContext.Spell.Phase
            };

            foreach (ISpellTargetInfo targetInfo in executorContext.SpellTargets.GetSpellTargetInfo())
                serverSpellGo.TargetInfoData.Add(targetInfo.Build());

            foreach (IInitialPosition initialPosition in executorContext.InitialPositions.GetInitialPositions())
                serverSpellGo.InitialPositionData.Add(initialPosition.Build());

            var unitsCasting = new List<IUnitEntity>
            {
                executorContext.Spell.Caster
            };

            foreach (IUnitEntity unit in unitsCasting)
            {
                foreach (ITelegraph telegraph in executorContext.GetTelegraphs())
                {
                    serverSpellGo.TelegraphPositionData.Add(new TelegraphPosition
                    {
                        TelegraphId    = (ushort)telegraph.TelegraphDamage.Id,
                        AttachedUnitId = unit.Guid,
                        TargetFlags    = 3,
                        Position       = new Position(telegraph.Position),
                        Yaw            = telegraph.Rotation.X
                    });
                }
            }

            executorContext.Spell.Caster.EnqueueToVisible(serverSpellGo, true);
        }

        private Vector3 GetPrimaryDestination()
        {
            if (executorContext.Spell.Parameters.TargetPosition != null)
                return executorContext.Spell.Parameters.TargetPosition.Vector;

            ISpellTarget primaryTarget = spellTargetSelectorContext.SpellTargets
                .GetTargets(SpellEffectTargetFlags.ExplicitTarget)
                .SingleOrDefault();
            if (primaryTarget != null)
                return primaryTarget.Entity.Position;

            // executorContext.Spell.Parameters.PositionalUnitId??

            return executorContext.Spell.Caster.Position;
        }
    }
}
