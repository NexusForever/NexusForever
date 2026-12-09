using NexusForever.Database.Character;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ISpellManager : IDatabaseCharacter, IUpdate
    {
        /// <summary>
        /// Index of the active <see cref="IActionSet"/>.
        /// </summary>
        byte ActiveActionSet { get; }
        /// <summary>
        /// Index of the active Innate ability.
        /// </summary>
        byte InnateIndex { get; set; }

        /// <summary>
        /// Grant every spell the character's class and level entitle it to.
        /// </summary>
        void GrantSpells(bool evaluatePrerequisites = true);

        /// <summary>
        /// Re-evaluate the prerequisite gated spells and send the client the lock state of any that changed.
        /// </summary>
        void RefreshGatedSpells();

        /// <summary>
        /// Whether supplied spell's prerequisite gate is met in supplied action set.
        /// </summary>
        /// <remarks>
        /// A spell no gate is tracked for is unlocked everywhere.
        /// </remarks>
        bool IsAbilityUnlocked(uint spell4BaseId, byte specIndex);

        /// <summary>
        /// The prerequisite gated spells, as base spell id against the prerequisite that gates it.
        /// </summary>
        /// <remarks>
        /// A gated row whose prerequisite this side cannot evaluate is absent.
        /// </remarks>
        IReadOnlyDictionary<uint, uint> GatedSpells { get; }

        /// <summary>
        /// Whether the last lock state sent to the client for supplied spell in supplied action set
        /// had it unlocked, or null if no lock state for that spell has been sent.
        /// </summary>
        bool? GetSentGateState(uint spell4BaseId, byte specIndex);

        /// <summary>
        /// Returns <see cref="ICharacterSpell"/> for an existing spell.
        /// </summary>
        ICharacterSpell GetSpell(uint spell4BaseId);

        /// <summary>
        /// Add a new <see cref="ICharacterSpell"/> created from supplied spell base id and tier.
        /// </summary>
        void AddSpell(uint spell4BaseId, byte tier = 1);

        /// <summary>
        /// Update existing <see cref="ICharacterSpell"/> with supplied tier. The base tier will be updated if no action set index is supplied.
        /// </summary>
        void UpdateSpell(uint spell4BaseId, byte tier, byte? actionSetIndex);

        /// <summary>
        /// Return the tier for supplied spell.
        /// This will either be the <see cref="IActionSetShortcut"/> tier if placed in the active <see cref="IActionSet"/> or base tier if not.
        /// </summary>
        byte GetSpellTier(uint spell4BaseId);

        List<ICharacterSpell> GetPets();

        /// <summary>
        /// Return spell cooldown for supplied spell id in seconds.
        /// </summary>
        double GetSpellCooldown(uint spellId);

        /// <summary>
        /// Return remaining cooldown for supplied cooldown ID.
        /// </summary>
        double GetSpellCooldownByCooldownId(uint spell4CooldownId);

        /// <summary>
        /// Set spell cooldown in seconds for supplied spell id.
        /// </summary>
        /// 
        void SetSpellCooldown(ISpellInfo spellInfo, double cooldown, bool emit = false);

        /// <summary>
        /// Set spell cooldown in seconds for supplied spell id.
        /// </summary>
        void SetSpellCooldown(uint spell4Id, double cooldown, bool emit = false);

        /// <summary>
        /// Update all spell cooldowns that share a given cooldown ID
        /// </summary>
        void SetSpellCooldownByCooldownId(uint spell4CooldownId, double newCooldown);

        /// <summary>
        /// Update all spell cooldowns that share a given group ID
        /// </summary>
        void SetSpellCooldownByGroupId(uint groupId, double cooldown);

        /// <summary>
        /// Update all spell cooldowns that share a base spell ID
        /// </summary>
        void SetSpellCooldownByBaseSpell(uint spell4BaseId, uint type, double cooldown);

        void ResetAllSpellCooldowns();
        double GetGlobalSpellCooldown(uint globalEnum);
        void SetGlobalSpellCooldown(uint globalEnum, double cooldown);

        /// <summary>
        /// Return <see cref="IActionSet"/> at supplied index.
        /// </summary>
        IActionSet GetActionSet(byte actionSetIndex);

        /// <summary>
        /// Update active <see cref="IActionSet"/> with supplied index, returned <see cref="SpecError"/> is sent to the client.
        /// </summary>
        SpecError SetActiveActionSet(byte value);

        /// <summary>
        /// Validate the supplied AMP ids against the <see cref="IActionSet"/> at supplied index.
        /// </summary>
        LimitedActionSetResult ValidateAmps(byte specIndex, IEnumerable<ushort> newAmps);

        /// <summary>
        /// Validate the series and tier rules over a whole AMP selection.
        /// </summary>
        /// <remarks>
        /// Selecting an AMP checks the set that would be held afterwards, giving one up checks the
        /// set that would remain.
        /// </remarks>
        LimitedActionSetResult ValidateAmpSelection(IEnumerable<EldanAugmentationEntry> amps);

        /// <summary>
        /// AMP points granted to this character by <c>AMP Power Upgrade</c> items, 0..10.
        /// </summary>
        short BonusAmpPower { get; }

        /// <summary>
        /// Grant supplied amount of bonus AMP power, clamped to the range the client accepts.
        /// </summary>
        void GrantBonusAmpPower(int amount);

        /// <summary>
        /// Send the item granted bonus AMP power to the client.
        /// </summary>
        void SendAmpPowerUpdate();

        /// <summary>
        /// Returns if the supplied Eldan augmentation id is an unlocked inlaid augmentation.
        /// </summary>
        bool HasUnlockedInlaidEldanAugmentation(ushort eldanAugmentationId);

        /// <summary>
        /// Unlock the inlaid Eldan augmentation with supplied id.
        /// </summary>
        void UnlockInlaidEldanAugmentation(ushort eldanAugmentationId);

        /// <summary>
        /// Set the supplied spell as the spell to Continuously Cast when GCD expires. Should only be called by a <see cref="ICharacterSpell"/>.
        /// </summary>
        void SetAsContinuousCast(ICharacterSpell spell);

        /// <summary>
        /// Update active Innate Ability with supplied index.
        /// </summary>
        void SetInnate(byte index);

        /// <summary>
        /// Return the tier the supplied spell stands at in supplied action set, as the client is told.
        /// </summary>
        /// <remarks>
        /// An ability whose per action set prerequisite gate is not met reads as tier 0 and is
        /// locked, whatever tier it carries.
        /// </remarks>
        byte GetEffectiveTier(uint spell4BaseId, byte specIndex);

        /// <summary>
        /// Give up the tier supplied spell stands at in supplied action set, returning whether
        /// anything changed.
        /// </summary>
        /// <param name="tier">
        /// Tier being given up, or null to take the tier the spell stands at now. It is supplied
        /// where that tier has already gone, as it has for an ability taken off the action bar.
        /// </param>
        /// <param name="notify">
        /// Whether the client is told of the tier on its own. Set false where the same reply
        /// already carries the ability's new state, as the lock state of a gated ability does.
        /// </param>
        /// <remarks>
        /// A tier that cost ability points is not kept once it is given up: the action set's tier
        /// goes back to 1, the points come back through the spend the tiers are derived from, and
        /// the client is told. An ability whose every tier is free keeps the tier it stands at
        /// instead, and nothing is sent for it.
        /// </remarks>
        bool ResetTier(uint spell4BaseId, byte specIndex, byte? tier = null, bool notify = true);

        /// <summary>
        /// Ability tier points granted to this character by <c>Ability Tier Point Unlock</c>
        /// items, 0..7.
        /// </summary>
        byte BonusAbilityPoints { get; }

        /// <summary>
        /// Grant supplied amount of bonus ability tier points, clamped to the range the client's
        /// cap gate accepts, then send the accumulator and the counts it moved.
        /// </summary>
        void GrantBonusAbilityPoints(int amount);

        /// <summary>
        /// Send the item granted bonus ability tier points to the client.
        /// </summary>
        void SendBonusAbilityPoints();

        /// <summary>
        /// Total ability points available to the character.
        /// </summary>
        int TotalAbilityPoints { get; }

        /// <summary>
        /// Ability points the character has left to spend in the active action set.
        /// </summary>
        int AbilityPoints { get; }

        /// <summary>
        /// Ability points the last count sent to the client had left, or -1 before the first is sent.
        /// </summary>
        int SentAbilityPoints { get; }

        /// <summary>
        /// Total ability points the last count sent to the client carried, or -1 before the first is sent.
        /// </summary>
        int SentTotalAbilityPoints { get; }

        void SendInitialPackets();
        void SendServerAbilityPoints();

        /// <summary>
        /// Send the ability point counts of the active action set if either has moved since they
        /// were last sent.
        /// </summary>
        void SendServerAbilityPointsIfChanged();
    }
}