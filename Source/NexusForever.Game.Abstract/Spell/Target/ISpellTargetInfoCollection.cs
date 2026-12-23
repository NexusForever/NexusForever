namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetInfoCollection
    {
        /// <summary>
        /// Returns whether the <see cref="ISpellTargetInfoCollection"/> has been finalised.
        /// </summary>
        /// <remarks>
        /// The collection will be finalised when no target info remains. 
        /// </remarks>
        bool IsFinalised { get; }

        ISpell Spell { get; }

        /// <summary>
        /// Initialises the <see cref="ISpellTargetInfoCollection"/> with the supplied <see cref="ISpell"/>.
        /// </summary>
        void Initialise(ISpell spell);

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        /// <remarks>
        /// Return information about the update in the supplied <see cref="ISpellTargetUpdateContext"/>.
        /// </remarks>
        void Update(ISpellTargetUpdateContext context);

        /// <summary>
        /// Cancel any pending <see cref="ISpellTargetInfo"/>'s in the collection and finalise.
        /// </summary>
        void Finish();

        /// <summary>
        /// Create a new <see cref="ISpellTargetInfo"/> for the supplied <see cref="ISpellTarget"/>.
        /// </summary>
        ISpellTargetInfo CreateSpellTargetInfo(ISpellTarget spellTarget);

        /// <summary>
        /// Return an existing <see cref="ISpellTargetInfo"/> for the supplied <see cref="ISpellTarget"/>.
        /// </summary>
        ISpellTargetInfo GetSpellTargetInfo(ISpellTarget spellTarget);

        /// <summary>
        /// Return an existing <see cref="ISpellTargetInfo"/> for the supplied guid.
        /// </summary>
        ISpellTargetInfo GetSpellTargetInfo(uint guid);

        IEnumerable<ISpellTargetInfo> GetSpellTargetInfo();

        /// <summary>
        /// Update the guid of the caster after it was added to another map and remove every other target.
        /// </summary>
        void UpdateCasterGuid(uint previousGuid, uint guid);
    }
}
