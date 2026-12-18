using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Validator
{
    public class ItemSpecialPrerequisiteResultValidator : ICastResultValidator
    {
        #region Dependency Injection

        private readonly IPrerequisiteManager prerequisiteManager;

        public ItemSpecialPrerequisiteResultValidator(
            IPrerequisiteManager prerequisiteManager)
        {
            this.prerequisiteManager = prerequisiteManager;
        }

        #endregion

        public CastResult GetCastResult(ISpell spell)
        {
            if (spell.Parameters.ConsumeItemGuid == null)
                return CastResult.Ok;

            if (spell.Caster is not IPlayer player)
                return CastResult.Ok;

            IItem item = player.Inventory.GetItem(spell.Parameters.ConsumeItemGuid.Value);
            if (item == null)
                return CastResult.ItemUnknown;

            if (item.Info.SpecialEntry.PrerequisiteIdGeneric00 > 0
                && !prerequisiteManager.Meets(player, item.Info.SpecialEntry.PrerequisiteIdGeneric00))
                return CastResult.SpellPreRequisites;

            return CastResult.Ok;
        }
    }
}
