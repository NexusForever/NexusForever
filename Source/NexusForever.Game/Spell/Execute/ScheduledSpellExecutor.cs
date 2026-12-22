using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    /// <summary>
    /// Spell executor for previously scheduled effects such as delayed or periodic.
    /// </summary>
    public class ScheduledSpellExecutor : BaseSpellExecutor, IScheduledSpellExecutor
    {
        private IScheduledSpellExecutorContext executorContext;

        #region Dependency Injection

        private readonly ILogger<ScheduledSpellExecutor> log;
        private readonly IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory;

        public ScheduledSpellExecutor(
            ILogger<ScheduledSpellExecutor> log,
            IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory)
        {
            this.log                          = log;
            this.effectExecutorContextFactory = effectExecutorContextFactory;
        }

        #endregion

        public void Initialise(IScheduledSpellExecutorContext executorContext)
        {
            this.executorContext = executorContext;
            base.Initialise(executorContext);
        }

        public override void Execute()
        {
            log.LogTrace($"Executing scheduled spell {executorContext.Spell.Spell4Id} for caster {executorContext.Spell.Caster.Guid}");

            foreach (ISpellTargetEffectInfo spellTargetEffectInfo in executorContext.GetPendingExecutions())
                Execute(spellTargetEffectInfo);

            base.Execute();

            log.LogTrace($"Finished executing scheduled spell for spell {executorContext.Spell.Spell4Id}");
        }

        private void Execute(ISpellTargetEffectInfo spellTargetEffectInfo)
        {
            // an earlier execution of this update can finish the effect
            if (spellTargetEffectInfo.IsFinalised)
                return;

            ISpellEffectExecutorContext effectExecutorContext = effectExecutorContextFactory.Resolve();
            effectExecutorContext.Initialise(executorContext, spellTargetEffectInfo);

            SpellEffectExecutionResult result = spellTargetEffectInfo.Execute(effectExecutorContext);
            if (result == SpellEffectExecutionResult.PreventEffect)
            {
                spellTargetEffectInfo.Finish();
                return;
            }
            
            if (effectExecutorContext.DamageDescription != null)
            {
                spellTargetEffectInfo.AddDamage(effectExecutorContext.DamageDescription);

                effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellEffectResultAnnounce
                {
                    CastingId          = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                    Spell4EffectId     = spellTargetEffectInfo.Entry.Id,
                    TargetUnitId       = spellTargetEffectInfo.Target.Guid,
                    SpellEffectResults = [ effectExecutorContext.DamageDescription.Build() ]
                }, true);
            }

            if (effectExecutorContext.Duration != null)
            {
                spellTargetEffectInfo.SetDuration(effectExecutorContext.Duration);

                effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellUpdateEffectDuration
                {
                    ServerUniqueId      = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                    TargetUnitId        = spellTargetEffectInfo.Target.Guid,
                    SpellEffectUniqueId = spellTargetEffectInfo.EffectId,
                    TimeRemaining       = spellTargetEffectInfo.Duration != null ? (int)spellTargetEffectInfo.Duration.Value.TotalMilliseconds : -1
                }, true);
            }

            if (spellTargetEffectInfo.Entry.TickTime == 0)
            {
                effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellEffectExecute()
                {
                    CastingId           = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                    CasterUnitId        = spellTargetEffectInfo.Target.Guid,
                    SpellEffectUniqueId = spellTargetEffectInfo.EffectId
                }, true);
            }
        }
    }
}
