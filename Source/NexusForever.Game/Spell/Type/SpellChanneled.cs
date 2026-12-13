using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Spell.Event;
using NexusForever.Game.Static.Spell;
using NexusForever.Script;

namespace NexusForever.Game.Spell.Type
{
    public class SpellChanneled : Spell
    {
        public override CastMethod CastMethod => CastMethod.Channeled;

        #region Dependency Injection

        private readonly ILogger<SpellChanneled> log;

        public SpellChanneled(
            ILogger<SpellChanneled> log,
            ISpellEventCollection spellEventCollection,
            IInitialPositionCollection initialPositionCollection,
            ISpellTargetInfoCollection spellTargetInfoCollection,
            ISpellExecutorFactory spellExecutorFactory,
            ISpellTargetUpdateContext spellTargetUpdateContext,
            IGlobalSpellManager globalSpellManager,
            ICastResultValidatorManager castResultValidatorManager,
            IDisableManager disableManager,
            IScriptManager scriptManager)
            : base(log, spellEventCollection, initialPositionCollection, spellTargetInfoCollection, spellExecutorFactory,
                spellTargetUpdateContext, globalSpellManager, castResultValidatorManager, disableManager, scriptManager)
        {
            this.log = log;
        }

        #endregion

        public override bool Cast()
        {
            if (!base.Cast())
                return false;

            events.EnqueueEvent(new SpellEvent(Parameters.SpellInfo.Entry.ChannelInitialDelay / 1000d, () =>
            {
                CastResult checkResources = CheckResourceConditions();
                if (checkResources != CastResult.Ok)
                {
                    CancelCast(checkResources);
                    return;
                }

                Execute();
            })); // Execute after initial delay
            events.EnqueueEvent(new SpellEvent(Parameters.SpellInfo.Entry.ChannelMaxTime / 1000d, Finish)); // End Spell Cast

            uint numberOfPulses = (uint)MathF.Floor(Parameters.SpellInfo.Entry.ChannelMaxTime / Parameters.SpellInfo.Entry.ChannelPulseTime); // Calculate number of "ticks" in this spell cast

            // Add ticks at each pulse
            for (int i = 1; i <= numberOfPulses; i++)
                events.EnqueueEvent(new SpellEvent((Parameters.SpellInfo.Entry.ChannelInitialDelay + Parameters.SpellInfo.Entry.ChannelPulseTime * i) / 1000d, () =>
                {
                    CastResult checkResources = CheckResourceConditions();
                    if (checkResources != CastResult.Ok)
                    {
                        CancelCast(checkResources);
                        return;
                    }

                    Execute();
                }));

            status = SpellStatus.Casting;
            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
            return true;
        }

        protected override bool _IsCasting()
        {
            return base._IsCasting() && (status == SpellStatus.Casting || status == SpellStatus.Executing);
        }
    }
}
