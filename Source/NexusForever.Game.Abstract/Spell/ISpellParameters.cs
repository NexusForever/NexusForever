using NexusForever.Game.Abstract.CSI;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Network.World.Entity;

namespace NexusForever.Game.Abstract.Spell
{
    public interface ISpellParameters
    {
        ICharacterSpell CharacterSpell { get; set; }
        ISpellInfo SpellInfo { get; set; }
        ISpellInfo ParentSpellInfo { get; set; }
        ISpellInfo RootSpellInfo { get; set; }
        bool UserInitiatedSpellCast { get; set; }
        uint PrimaryTargetId { get; set; }

        /// <summary>
        /// Unique id the client assigned to this cast request, or 0 when the cast did not come from a client message.
        /// </summary>
        uint ClientSpellCastUniqueId { get; set; }
        Position TargetPosition { get; set; }
        uint PositionalUnitId { get; set; }
        ushort? TaxiNode { get; set; }
        ulong SpellCost { get; set; }
        uint ThresholdValue { get; set; }
        bool IsProxy { get; set; }
        bool ForceCancelOnly { get; set; }
        IClientSideInteraction ClientSideInteraction { get; set; }
        int CastTimeOverride { get; set; }
        double CooldownOverride { get; set; }
        ulong? ConsumeItemGuid { get; set; }

        /// <summary>
        /// Item the spell or its parent was cast from, null if it was not cast from an item.
        /// </summary>
        IItemInfo ItemInfo { get; set; }
    }
}
