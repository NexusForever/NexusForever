using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetEffectInfo : ISpellTargetEffectInfo
    {
        /// <summary>
        /// Return whether the <see cref="ISpellTargetEffectInfo"/> has been finalised.
        /// </summary>
        /// <remarks>
        /// The effect will be finalised when the duration expires or the effect is prematurely finished.
        /// </remarks>
        public bool IsFinalised { get; private set; }

        public ISpellTargetInfo Target { get; private set; }
        public uint EffectId { get; private set; }
        public Spell4EffectsEntry Entry { get; private set; }
        public IDamageDescription Damage { get; private set; }
        public TimeSpan? Delay => delayTimer != null ? TimeSpan.FromSeconds(delayTimer.Time) : null;
        public TimeSpan? Duration => durationTimer != null ? TimeSpan.FromSeconds(durationTimer.Time) : null;

        private UpdateTimer delayTimer;
        private UpdateTimer durationTimer;
        private UpdateTimer periodicTimer;

        private CombatResult? delayedCombatResult;

        #region Dependency Injection

        private ILogger<SpellTargetEffectInfo> log;
        private ISpellEffectHandlerInvoker spellEffectHandlerInvoker;
        private IGlobalSpellEffectManager globalSpellEffectManager;

        public SpellTargetEffectInfo(
            ILogger<SpellTargetEffectInfo> log,
            ISpellEffectHandlerInvoker spellEffectHandlerInvoker,
            IGlobalSpellEffectManager globalSpellEffectManager)
        {
            this.log                       = log;
            this.spellEffectHandlerInvoker = spellEffectHandlerInvoker;
            this.globalSpellEffectManager  = globalSpellEffectManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ISpellTargetEffectInfo"/> with supplied <see cref="ISpellTargetInfo"/> and <see cref="Spell4EffectsEntry"/>.
        /// </summary>
        public void Initialise(ISpellTargetInfo target, Spell4EffectsEntry entry, TimeSpan? delay)
        {
            if (EffectId != 0)
                throw new InvalidOperationException("SpellTargetEffectInfo has already been initialised!");

            EffectId  = globalSpellEffectManager.NextEffectId;
            Target    = target;
            Entry     = entry;

            if (delay != null)
            {
                delayTimer          = new UpdateTimer(delay.Value);
                delayedCombatResult = target.CombatResult;
            }
            else
                ResetTick();

            if (!entry.Flags.HasFlag(SpellEffectFlags.CancelOnly))
            {
                TimeSpan duration = TimeSpan.FromMilliseconds(entry.DurationTime);
                if (delay != null)
                    duration += delay.Value;

                durationTimer = new UpdateTimer(duration);
            }

            log.LogTrace($"Initalised effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}");
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(ISpellTargetUpdateContext context)
        {
            if (IsFinalised)
                return;

            if (UpdateTimer(context, ref delayTimer))
                context.AddExecution(this);

            if (UpdateTimer(context, ref periodicTimer))
                context.AddExecution(this);

            if (UpdateTimer(context, ref durationTimer))
                context.AddRemoval(this);
        }

        private bool UpdateTimer(ISpellTargetUpdateContext context, ref UpdateTimer timer)
        {
            if (timer == null)
                return false;

            timer.Update(context.LastTick);
            if (!timer.HasElapsed)
                return false;

            timer = null;
            return true;
        }

        /// <summary>
        /// Return the <see cref="CombatResult"/> a delayed effect was cast with and clear it.
        /// </summary>
        /// <remarks>
        /// Only the first execution of a delayed effect uses it, this returns null for every later tick.
        /// </remarks>
        public CombatResult? TakeCombatResult()
        {
            CombatResult? combatResult = delayedCombatResult;
            delayedCombatResult = null;
            return combatResult;
        }

        public EffectInfo Build()
        {
            var effectInfo = new EffectInfo
            {
                Spell4EffectId = Entry.Id,
                EffectUniqueId = EffectId,
                DelayTime      = (uint)(Delay?.TotalMilliseconds ?? 0u),
                TimeRemaining  = Duration != null ? (int)Duration.Value.TotalMilliseconds : -1
            };

            if (Damage != null)
            {
                effectInfo.InfoType         = 1;
                effectInfo.EffectResultData = Damage.Build();
            }

            return effectInfo;
        }

        /// <summary>
        /// Execute the effect.
        /// </summary>
        /// <remarks>
        /// This will also invoke the <see cref="ISpellEffectApplyHandler"/> for the effect type if it exists.
        /// </remarks>
        public SpellEffectExecutionResult Execute(ISpellEffectExecutorContext executorContext)
        {
            try
            {
                IUnitEntity target = Target.GetTarget();
                if (target == null)
                    return SpellEffectExecutionResult.PreventEffect;
                
                SpellEffectExecutionResult result = spellEffectHandlerInvoker.InvokeApplyHandler(executorContext, target);
                if (result == SpellEffectExecutionResult.Ok)
                {
                    // Track the number of times this effect has fired.
                    // Some spell effects have a limited trigger count per spell cast.
                    executorContext.SpellExecutorContext.IncrementEffectTriggerCount(Entry.Id);
                }

                log.LogTrace($"Applied effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}");

                return result;
            }
            catch (Exception e)
            {
                log.LogError(e, $"An exception occurred applying effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}!");
                return SpellEffectExecutionResult.NoHandler;
            }
        }

        /// <summary>
        /// Finish the effect.
        /// </summary>
        /// <remarks>
        /// This will also invoke the <see cref="ISpellEffectRemoveHandler"/> for the effect type if it exists.
        /// </remarks>
        public void Finish()
        {
            if (IsFinalised)
                return;

            HandleSpellEffectRemove();
            IsFinalised = true;

            log.LogTrace($"Finished effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}");
        }

        private void HandleSpellEffectRemove()
        {
            // don't execute remove effect if apply effect was not executed
            if (delayTimer != null)
                return;

            try
            {
                spellEffectHandlerInvoker.InvokeRemoveHandler(Target.Collection.Spell, Target.GetTarget(), this);
            }
            catch (Exception e)
            {
                log.LogError(e, $"An exception occurred removing effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}!");
            }

            log.LogTrace($"Removed effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}");
        }

        /// <summary>
        /// Add damage to the effect.
        /// </summary>
        public void AddDamage(IDamageDescription damage)
        {
            Damage = damage;
        }

        /// <summary>
        /// Set the effect duration.
        /// </summary>
        /// <remarks>
        /// This will overwrite the default duration.
        /// </remarks>
        public void SetDuration(TimeSpan? timeSpan)
        {
            if (timeSpan != null)
                durationTimer = new UpdateTimer(timeSpan.Value);
            else
                durationTimer = null;
        }

        public void ResetTick()
        {
            if (Entry.TickTime != 0)
                periodicTimer = new UpdateTimer(TimeSpan.FromMilliseconds(Entry.TickTime));
        }
    }
}
