using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Static.Abilities;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Abstract.Spell
{
    public interface IActionSet : IDatabaseCharacter
    {
        ulong Owner { get; }
        byte Index { get; }

        /// <summary>
        /// Total ability points the <see cref="IActionSet"/> owner may spend on ability tiers.
        /// </summary>
        int TotalAbilityPoints { get; }

        /// <summary>
        /// Ability points the <see cref="IActionSet"/> owner has left to spend in this action set.
        /// </summary>
        int AbilityPoints { get; }

        /// <summary>
        /// Ability points the tiers of the <see cref="IActionSet"/>'s abilities account for.
        /// </summary>
        int SpentAbilityPoints { get; }

        /// <summary>
        /// Total AMP points the <see cref="IActionSet"/> owner may spend.
        /// </summary>
        byte AmpPointLimit { get; }

        /// <summary>
        /// AMP points the <see cref="IActionSet"/> owner has left to spend.
        /// </summary>
        byte AmpPoints { get; }

        /// <summary>
        /// Collection of <see cref="IActionSetShortcut"/> contained in the <see cref="IActionSet"/>.
        /// </summary>
        IEnumerable<IActionSetShortcut> Actions { get; }

        /// <summary>
        /// Collection of <see cref="IActionSetAmp"/> contained in the <see cref="IActionSet"/>.
        /// </summary>
        IEnumerable<IActionSetAmp> Amps { get; }

        /// <summary>
        /// Return <see cref="IActionSetShortcut"/> at supplied <see cref="UILocation"/>.
        /// </summary>
        IActionSetShortcut GetShortcut(UILocation location);

        /// <summary>
        /// Return <see cref="IActionSetShortcut"/> with supplied <see cref="ShortcutType"/> and object id.
        /// </summary>
        IActionSetShortcut GetShortcut(ShortcutType type, uint objectId);

        /// <summary>
        /// Return <see cref="IActionSetAmp"/> with supplied id.
        /// </summary>
        IActionSetAmp GetAmp(ushort id);

        /// <summary>
        /// Add shortcut to <see cref="IActionSet"/> to supplied <see cref="UILocation"/>.
        /// </summary>
        void AddShortcut(UILocation location, ShortcutType type, uint objectId, byte tier);

        /// <summary>
        /// Add shortcut to <see cref="IActionSet"/> from an existing database model.
        /// </summary>
        void AddShortcut(CharacterActionSetShortcutModel model);

        /// <summary>
        /// Update a <see cref="ShortcutType.SpellbookItem"/> shortcut with supplied tier, returning
        /// whether the action set holds a shortcut the tier could be written to.
        /// </summary>
        /// <remarks>
        /// An ability occupying none of the action set's slots has nowhere to keep a tier, and the
        /// change is ignored rather than refused.
        /// </remarks>
        bool UpdateSpellShortcut(uint spell4BaseId, byte tier);

        /// <summary>
        /// Remove shortcut from <see cref="IActionSet"/> at supplied <see cref="UILocation"/>.
        /// </summary>
        void RemoveShortcut(UILocation location);

        /// <summary>
        /// Add AMP to <see cref="IActionSet"/> with supplied id.
        /// </summary>
        void AddAmp(ushort id);

        /// <summary>
        /// Add AMP to <see cref="IActionSet"/> from an existing database model.
        /// </summary>
        void AddAmp(CharacterActionSetAmpModel model);

        /// <summary>
        /// Return every <see cref="IActionSetAmp"/> a respec of supplied <see cref="AmpRespecType"/>
        /// and value would remove.
        /// </summary>
        /// <remarks>
        /// <see cref="AmpRespecType.Single"/> frees the named AMP together with every selected AMP
        /// that requires it, directly or through a chain of requirements. A request that frees
        /// nothing gives an empty set.
        /// </remarks>
        List<IActionSetAmp> GetAmpRemovalSet(AmpRespecType type, uint value);

        /// <summary>
        /// Remove one or more AMP's from <see cref="IActionSet"/> depending on supplied <see cref="AmpRespecType"/>.
        /// </summary>
        void RemoveAmp(AmpRespecType type, uint value);

        /// <summary>
        /// Cast the spell of every <see cref="IActionSetAmp"/> in the <see cref="IActionSet"/>.
        /// </summary>
        void CastAmps();

        /// <summary>
        /// Finish the spell of every <see cref="IActionSetAmp"/> in the <see cref="IActionSet"/>.
        /// </summary>
        void FinishAmps();

        /// <summary>
        /// Build a network representation of the <see cref="IActionSetShortcut"/>'s in the <see cref="IActionSet"/>.
        /// </summary>
        /// <param name="result">
        /// Result the client is told about. A refusal still carries the full slot list, so the
        /// client's view of the action set stays correct either way.
        /// </param>
        ServerActionSet BuildServerActionSet(LimitedActionSetResult result = LimitedActionSetResult.Ok);

        /// <summary>
        /// Build a network representation of the <see cref="IActionSetAmp"/>'s in the <see cref="IActionSet"/>.
        /// </summary>
        ServerAmpList BuildServerAmpList();
    }
}