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
        public float BaseHeal { get; private set; }
        public TimeSpan? Delay => GetRemaining(delayTime);
        public TimeSpan? Duration => GetRemaining(endTime);

        // all times are in milliseconds since the effect was initialised
        private double elapsedTime;
        private double? delayTime;
        private double? nextTickTime;
        private double? endTime;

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

            delayTime = delay?.TotalMilliseconds;

            double startTime = delayTime ?? 0d;
            if (entry.TickTime != 0)
                nextTickTime = startTime + entry.TickTime;

            if (!entry.Flags.HasFlag(SpellEffectFlags.CancelOnly))
                endTime = startTime + entry.DurationTime;

            log.LogTrace($"Initalised effect {Entry.EffectType} for target {Target.Guid} for spell {Target.Collection.Spell.Spell4Id}");
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(ISpellTargetUpdateContext context)
        {
            if (IsFinalised)
                return;

            elapsedTime += context.LastTick * 1000d;

            if (elapsedTime >= delayTime)
            {
                context.AddExecution(this);
                delayTime = null;
            }

            // a long update can contain more than one tick, a tick at the end of the duration still executes
            while (elapsedTime >= nextTickTime && (endTime == null || nextTickTime <= endTime))
            {
                context.AddExecution(this);
                nextTickTime += Entry.TickTime;
            }

            if (elapsedTime >= endTime)
            {
                context.AddRemoval(this);
                endTime = null;
            }
        }

        private TimeSpan? GetRemaining(double? time)
        {
            return time != null ? TimeSpan.FromMilliseconds(time.Value - elapsedTime) : null;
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
            if (delayTime != null)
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
        /// Set the heal of a single application before crit and variance.
        /// </summary>
        public void SetBaseHeal(float heal)
        {
            BaseHeal = heal;
        }

        /// <summary>
        /// Set the effect duration.
        /// </summary>
        /// <remarks>
        /// This will overwrite the default duration.
        /// </remarks>
        public void SetDuration(TimeSpan? timeSpan)
        {
            endTime = elapsedTime + timeSpan?.TotalMilliseconds;
        }
    }
}
