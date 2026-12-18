using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Validator
{
    public class AliveCastResultValidator : ICastResultValidator
    {
        public CastResult GetCastResult(ISpell spell)
        {
            if (!spell.Caster.IsAlive)
                return CastResult.CasterCannotBeDead;

            // TODO: CasterMustBeDead

            return CastResult.Ok;
        }
    }
}
