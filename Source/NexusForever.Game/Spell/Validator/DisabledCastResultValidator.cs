using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Validator
{
    public class DisabledCastResultValidator : ICastResultValidator
    {
        #region Dependency Injection

        private readonly IDisableManager disableManager;

        public DisabledCastResultValidator(
            IDisableManager disableManager)
        {
            this.disableManager = disableManager;
        }

        #endregion

        public CastResult GetCastResult(ISpell spell)
        {
            if (disableManager.IsDisabled(DisableType.BaseSpell, spell.Parameters.SpellInfo.BaseInfo.Entry.Id))
                return CastResult.SpellBad;

            if (disableManager.IsDisabled(DisableType.Spell, spell.Parameters.SpellInfo.Entry.Id))
                return CastResult.SpellBad;

            return CastResult.Ok;
        }
    }
}
