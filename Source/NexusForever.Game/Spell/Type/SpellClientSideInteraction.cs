using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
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
    public class SpellClientSideInteraction : Spell
    {
        public override CastMethod CastMethod => CastMethod.ClientSideInteraction;

        #region Dependency Injection

        private readonly ILogger<SpellClientSideInteraction> log;

        public SpellClientSideInteraction(
            ILogger<SpellClientSideInteraction> log,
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

            double castTime = Parameters.CastTimeOverride > 0 ? Parameters.CastTimeOverride / 1000d : Parameters.SpellInfo.Entry.CastTime / 1000d;
            if (Parameters.SpellInfo.BaseInfo.Entry.CastMethod != CastMethod.ClientSideInteraction)
                events.EnqueueEvent(new SpellEvent(castTime, SucceedClientInteraction));

            status = SpellStatus.Casting;
            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
            return true;
        }

        protected override bool _IsCasting()
        {
            return base._IsCasting() && status == SpellStatus.Casting;
        }

        /// <summary>
        /// Used when a <see cref="CSI.ClientSideInteraction"/> succeeds
        /// </summary>
        public void SucceedClientInteraction()
        {
            Execute();

            // the Activate effect reports success, but it can't apply to a target that isn't a unit
            bool activateEffect = Parameters.SpellInfo.Effects.FirstOrDefault(x => x.EffectType == SpellEffectType.Activate) != null;
            bool unitTarget     = Parameters.PrimaryTargetId == 0 || Caster.GetVisible<IGridEntity>(Parameters.PrimaryTargetId) is IUnitEntity;
            if (!activateEffect || !unitTarget)
                Parameters.ClientSideInteraction?.HandleSuccess(this);
        }

        /// <summary>
        /// Used when a <see cref="CSI.ClientSideInteraction"/> fails
        /// </summary>
        public void FailClientInteraction()
        {
            Parameters.ClientSideInteraction?.TriggerFail();

            CancelCast(CastResult.ClientSideInteractionFail);
        }

        protected override uint GetPrimaryTargetId()
        {
            return Parameters.ClientSideInteraction.Entry != null ? Caster.Guid : Parameters.PrimaryTargetId;
        }
    }
}
