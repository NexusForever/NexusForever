using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Spell.Modification
{
    public interface ISpellModificationManager : IUpdate
    {
        /// <summary>
        /// Initialise <see cref="ISpellModificationManager"/> with supplied <see cref="IUnitEntity"/> owner.
        /// </summary>
        void Initialise(IUnitEntity owner);

        /// <summary>
        /// Invoked when the owner is added to a map.
        /// </summary>
        void OnAddToMap();

        /// <summary>
        /// Add the modifications of a spell effect that changes other spells of the owner.
        /// </summary>
        void AddSpellModification(uint effectId, ISpellEffectModifySpellData data);

        /// <summary>
        /// Add the modifications of a spell effect that changes effects of other spells of the owner.
        /// </summary>
        void AddSpellEffectModification(uint effectId, ISpellEffectModifySpellEffectData data);

        /// <summary>
        /// Remove the modifications that were added by the supplied spell effect.
        /// </summary>
        void RemoveModification(uint effectId);

        /// <summary>
        /// Return <see cref="Spell4Entry"/> of the supplied <see cref="ISpellInfo"/> with all modifications of the owner.
        /// </summary>
        /// <remarks>
        /// This is a copy if there is a modification for the spell, otherwise the game table entry.
        /// </remarks>
        Spell4Entry GetSpellEntry(ISpellInfo spellInfo);

        /// <summary>
        /// Return <see cref="Spell4EffectsEntry"/> of the supplied <see cref="ISpellInfo"/> with all modifications of the owner.
        /// </summary>
        /// <remarks>
        /// This is a copy if there is a modification for the effect, otherwise the supplied entry.
        /// </remarks>
        Spell4EffectsEntry GetSpellEffectEntry(ISpellInfo spellInfo, Spell4EffectsEntry entry);
    }
}
