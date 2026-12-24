using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetInfoCollection : ISpellTargetInfoCollection
    {
        /// <summary>
        /// Returns whether the <see cref="ISpellTargetInfoCollection"/> has been finalised.
        /// </summary>
        /// <remarks>
        /// The collection will be finalised when no target info remains. 
        /// </remarks>
        public bool IsFinalised => spellTargetInfo.Count == 0;

        public ISpell Spell { get; private set; }

        private readonly Dictionary<uint, ISpellTargetInfo> spellTargetInfo = [];
        private byte index;

        #region Dependency Injection

        private readonly ILogger<SpellTargetInfoCollection> log;
        private readonly IFactory<ISpellTargetInfo> spellTargetInfoFactory;

        public SpellTargetInfoCollection(
            ILogger<SpellTargetInfoCollection> log,
            IFactory<ISpellTargetInfo> spellTargetInfoFactory)
        {
            this.log                    = log;
            this.spellTargetInfoFactory = spellTargetInfoFactory;
        }

        #endregion

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        /// <remarks>
        /// Return information about the update in the supplied <see cref="ISpellTargetUpdateContext"/>.
        /// </remarks>
        public void Update(ISpellTargetUpdateContext context)
        {
            if (IsFinalised)
                return;

            foreach (ISpellTargetInfo targetInfo in spellTargetInfo.Values)
            {
                targetInfo.Update(context);
                if (targetInfo.IsFinalised)
                {
                    spellTargetInfo.Remove(targetInfo.Guid);
                    log.LogTrace($"Removed SpellTargetInfo for target {targetInfo.Guid} for spell {Spell.Spell4Id}.");
                }
            }
        }

        /// <summary>
        /// Initialises the <see cref="ISpellTargetInfoCollection"/> with the supplied <see cref="ISpell"/>.
        /// </summary>
        public void Initialise(ISpell spell)
        {
            if (Spell != null)
                throw new InvalidOperationException("SpellTargetInfoCollection has already been initialised!");

            Spell = spell;

            log.LogTrace($"Initialised SpellTargetInfoCollection for spell {Spell.Spell4Id}.");
        }

        /// <summary>
        /// Finish any pending <see cref="ISpellTargetInfo"/>'s in the collection and finalise.
        /// </summary>
        public void Finish()
        {
            if (IsFinalised)
                return;

            foreach (ISpellTargetInfo targetInfo in spellTargetInfo.Values)
                targetInfo.Finish();

            log.LogTrace($"Finished all SpellTargetInfo for spell {Spell.Spell4Id}.");
        }

        /// <summary>
        /// Create a new <see cref="ISpellTargetInfo"/> for the supplied <see cref="ISpellTarget"/>.
        /// </summary>
        public ISpellTargetInfo CreateSpellTargetInfo(ISpellTarget spellTarget)
        {
            ISpellTargetInfo targetInfo = spellTargetInfoFactory.Resolve();
            targetInfo.Initialise(this, index++, spellTarget);
            spellTargetInfo.Add(spellTarget.Entity.Guid, targetInfo);

            log.LogTrace($"Added new SpellTargetInfo for target {spellTarget.Entity.Guid} for spell {Spell.Spell4Id}.");

            return targetInfo;
        }

        /// <summary>
        /// Return an existing <see cref="ISpellTargetInfo"/> for the supplied <see cref="ISpellTarget"/>.
        /// </summary>
        public ISpellTargetInfo GetSpellTargetInfo(ISpellTarget spellTarget)
        {
            return GetSpellTargetInfo(spellTarget.Entity.Guid);
        }

        /// <summary>
        /// Return an existing <see cref="ISpellTargetInfo"/> for the supplied guid.
        /// </summary>
        public ISpellTargetInfo GetSpellTargetInfo(uint guid)
        {
            return spellTargetInfo.TryGetValue(guid, out ISpellTargetInfo targetInfo) ? targetInfo : null;
        }

        public IEnumerable<ISpellTargetInfo> GetSpellTargetInfo()
        {
            return spellTargetInfo.Values;
        }

        /// <summary>
        /// Update the guid of the caster after it was added to another map and remove every other target.
        /// </summary>
        public void UpdateCasterGuid(uint previousGuid, uint guid)
        {
            ISpellTargetInfo targetInfo = GetSpellTargetInfo(previousGuid);
            spellTargetInfo.Clear();

            if (targetInfo == null)
                return;

            targetInfo.UpdateGuid(guid);
            spellTargetInfo.Add(guid, targetInfo);
        }
    }
}
