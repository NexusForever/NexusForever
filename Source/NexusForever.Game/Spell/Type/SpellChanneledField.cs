using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Static.Spell;
using NexusForever.Script;

namespace NexusForever.Game.Spell.Type
{
    public class SpellChanneledField : Spell
    {
        public override CastMethod CastMethod => CastMethod.ChanneledField;

        public SpellChanneledField(
            ILogger<SpellChanneledField> log,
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
        }
    }
}
