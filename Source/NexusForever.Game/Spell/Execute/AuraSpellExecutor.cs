using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    /// <summary>
    /// Spell executor for new targets entering an aura.
    /// </summary>
    public class AuraSpellExecutor : BaseSpellApplicationExecutor, IAuraSpellExecutor
    {
        private IAuraSpellExecutorContext executorContext;

        #region Dependency Injection

        private readonly ILogger<AuraSpellExecutor> log;
        private readonly IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory;

        public AuraSpellExecutor(
            ILogger<AuraSpellExecutor> log,
            IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory,
            IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory,
            IFactory<IDamageCalculator> damageCalculatorFactory,
            IPrerequisiteManager prerequisiteManager)
            : base(prerequisiteManager, spellTargetEffectInfoFactory, damageCalculatorFactory)
        {
            this.log                          = log;
            this.effectExecutorContextFactory = effectExecutorContextFactory;
        }

        #endregion

        public void Initialise(IAuraSpellExecutorContext executorContext)
        {
            this.executorContext = executorContext;
            base.Initialise(executorContext);
        }

        public override void Execute()
        {

            log.LogTrace($"Executing aura {executorContext.Spell.Spell4Id} for caster {executorContext.Spell.Caster.Guid}");

            ExecuteEffects();
            SendSpellExecute();

            base.Execute();

            log.LogTrace($"Finished executing aura for spell {executorContext.Spell.Spell4Id}");
        }

        private void ExecuteEffects()
        {
            log.LogTrace($"Executing effects for aura {executorContext.Spell.Spell4Id}");

            foreach (Spell4EffectsEntry spell4EffectsEntry in executorContext.GetSpellEffects())
                ExecuteEffect(spell4EffectsEntry);           
        }

        private void ExecuteEffect(Spell4EffectsEntry spell4EffectsEntry)
        {
            log.LogTrace($"Executing effect {spell4EffectsEntry.Id} for aura {executorContext.Spell.Spell4Id}");

            foreach (ISpellTarget spellTarget in executorContext.GetNewTargets()
                .Where(t => (t.Flags & spell4EffectsEntry.TargetFlags) != 0))
            {
                if (!CheckEffectApplyPrerequisites(spell4EffectsEntry, spellTarget.Entity, spellTarget.Flags))
                    continue;

                ISpellTargetInfo spellTargetInfo =
                    executorContext.SpellTargets.GetSpellTargetInfo(spellTarget) ??
                    executorContext.SpellTargets.CreateSpellTargetInfo(spellTarget);

                // no effect of the spell is applied to a target that deflects it
                CombatResult combatResult = GetCombatResult(executorContext, executorContext.GetSpellEffects(), spellTarget);
                if (combatResult == CombatResult.Avoid)
                    continue;

                spellTargetInfo.CombatResult = combatResult;
                Execute(spell4EffectsEntry, spellTargetInfo);
            }
        }

        private void Execute(Spell4EffectsEntry spell4EffectsEntry, ISpellTargetInfo targetInfo)
        {
            log.LogTrace($"Executing effect {spell4EffectsEntry.Id} for target {executorContext.Spell.Caster.Guid} for aura {executorContext.Spell.Spell4Id}");

            if (targetInfo.GetSpellTargetEffectInfo(spell4EffectsEntry) != null)
                return;

            ISpellTargetEffectInfo spellTargetEffectInfo = CreateSpellEffectTargetInfo(spell4EffectsEntry, targetInfo);
            if (spellTargetEffectInfo.Delay != null)
            {
                log.LogTrace($"Effect {spell4EffectsEntry.Id} has a delay of {spellTargetEffectInfo.Delay.ToString()}.");

                targetInfo.AddSpellTargetEffectInfo(spellTargetEffectInfo);
                return;
            }

            ISpellEffectExecutorContext effectExecutorContext = effectExecutorContextFactory.Resolve();
            effectExecutorContext.Initialise(executorContext, spellTargetEffectInfo, targetInfo.CombatResult);

            SpellEffectExecutionResult result = spellTargetEffectInfo.Execute(effectExecutorContext);
            if (result is SpellEffectExecutionResult.Ok or SpellEffectExecutionResult.NoHandler)
                targetInfo.AddSpellTargetEffectInfo(spellTargetEffectInfo);

            if (effectExecutorContext.DamageDescription != null)
                spellTargetEffectInfo.AddDamage(effectExecutorContext.DamageDescription);

            if (effectExecutorContext.Duration != null)
                spellTargetEffectInfo.SetDuration(effectExecutorContext.Duration);
        }

        private void SendSpellExecute()
        {
            foreach (ISpellTarget spellTarget in executorContext.GetNewTargets())
            {
                ISpellTargetInfo spellTargetInfo = executorContext.SpellTargets.GetSpellTargetInfo(spellTarget);
                if (spellTargetInfo == null || HasDeflected(spellTargetInfo.Guid))
                    continue;

                executorContext.Spell.Caster.EnqueueToVisible(new ServerSpellExecute
                {
                    CastingId  = executorContext.Spell.CastingId,
                    TargetInfo = spellTargetInfo.Build(),
                }, true);
            }
        }
    }
}
