using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Network.World.Combat;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    public class DelayedSpellExecutor : IDelayedSpellExecutor
    {
        private IDelayedSpellExecutorContext executorContext;

        #region Dependency Injection

        private readonly ILogger<DelayedSpellExecutor> log;
        private readonly IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory;

        public DelayedSpellExecutor(
            ILogger<DelayedSpellExecutor> log,
            IFactory<ISpellEffectExecutorContext> effectExecutorContextFactory)
        {
            this.log                          = log;
            this.effectExecutorContextFactory = effectExecutorContextFactory;
        }

        #endregion

        public void Initialise(IDelayedSpellExecutorContext executorContext)
        {
            this.executorContext = executorContext;
        }

        public void Execute()
        {
            log.LogTrace($"Executing delayed spell {executorContext.Spell.Spell4Id} for caster {executorContext.Spell.Caster.Guid}");

            foreach (ISpellTargetEffectInfo spellTargetEffectInfo in executorContext.GetPendingExecutions())
                Execute(spellTargetEffectInfo);

            HandleProxies();
            SendCombatLogs();

            log.LogTrace($"Finished executing delayed spell for spell {executorContext.Spell.Spell4Id}");
        }

        private void Execute(ISpellTargetEffectInfo spellTargetEffectInfo)
        {
            ISpellEffectExecutorContext effectExecutorContext = effectExecutorContextFactory.Resolve();
            effectExecutorContext.Initialise(executorContext, spellTargetEffectInfo);

            SpellEffectExecutionResult result = spellTargetEffectInfo.Execute(effectExecutorContext);
            if (result == SpellEffectExecutionResult.PreventEffect)
            {
                spellTargetEffectInfo.Finish();
                return;
            }

            effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellEffectExecute()
            {
                CastingId           = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                CasterUnitId        = spellTargetEffectInfo.Target.Guid,
                SpellEffectUniqueId = spellTargetEffectInfo.EffectId
            }, true);
            
            if (effectExecutorContext.DamageDescription != null)
            {
                effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellEffectResultAnnounce
                {
                    CastingId          = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                    Spell4EffectId     = spellTargetEffectInfo.Entry.Id,
                    TargetUnitId       = spellTargetEffectInfo.Target.Guid,
                    SpellEffectResults = [ effectExecutorContext.DamageDescription.Build() ]
                }, true);

                spellTargetEffectInfo.AddDamage(effectExecutorContext.DamageDescription);
            }

            if (effectExecutorContext.Duration != null)
            {
                effectExecutorContext.SpellExecutorContext.Spell.Caster.EnqueueToVisible(new ServerSpellUpdateEffectDuration
                {
                    ServerUniqueId      = effectExecutorContext.SpellExecutorContext.Spell.CastingId,
                    TargetUnitId        = spellTargetEffectInfo.Target.Guid,
                    SpellEffectUniqueId = spellTargetEffectInfo.EffectId,
                    TimeRemaining       = spellTargetEffectInfo.Duration != null ? (int)spellTargetEffectInfo.Duration.Value.TotalMilliseconds : -1
                }, true);

                spellTargetEffectInfo.SetDuration(effectExecutorContext.Duration);
            }
        }

        private void HandleProxies()
        {
            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Evaluate();

            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Cast(executorContext.Spell.Caster, executorContext.Events);
        }

        private void SendCombatLogs()
        {
            foreach (ICombatLog combatLog in executorContext.GetCombatLogs())
            {
                executorContext.Spell.Caster.EnqueueToVisible(new ServerCombatLog
                {
                    CombatLog = combatLog
                }, true);
            }
        }
    }
}
