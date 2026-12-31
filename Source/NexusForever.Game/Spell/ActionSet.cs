using Microsoft.Extensions.DependencyInjection;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Static.Abilities;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Item;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;
using NLog;

namespace NexusForever.Game.Spell
{
    public class ActionSet : IActionSet
    {
        [Flags]
        public enum ActionSetSaveMask
        {
            None             = 0x0000,
            ActionSetActions = 0x0001,
            ActionSetAmps    = 0x0002
        }

        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const byte MaxActionSets  = 4;
        public const byte MaxActionCount = 48;
        public const byte MaxTier        = 9;

        /// <summary>
        /// <see cref="GameFormulaEntry"/> id holding the AMP point budget constants.
        /// </summary>
        /// <remarks>
        /// Row 942 carries dataint0 = 10 (the level below which no AMP point is granted),
        /// dataint01 = 7 (the flat base) and datafloat0 = 1.0 (points per level above the floor).
        /// The client falls back to immediates compiled into its own code when the row is missing,
        /// and two of those disagree with the shipped row (flat base 4, tier weight 0.5), and the
        /// type-225 prerequisite handler falls back to a floor of 6 against the shipped 10; so the
        /// row is the authority and the fallbacks below only mirror the shipped values.
        /// </remarks>
        public const uint AmpPointGameFormulaId = 942u;

        private const uint  fallbackAmpPointLevelFloor = 10u;
        private const uint  fallbackAmpPointFlatBase   = 7u;
        private const float fallbackAmpPointPerLevel   = 1.0f;

        /// <summary>
        /// The level below which no AMP point is granted.
        /// </summary>
        /// <remarks>
        /// The point budget and the <c>LevelGrantAmpPoints</c> prerequisite check both read the
        /// floor here, so there is one fallback and not two.
        /// </remarks>
        public static uint AmpPointLevelFloor =>
            GameTableManager.Instance.GameFormula.GetEntry(AmpPointGameFormulaId)?.Dataint0
                ?? fallbackAmpPointLevelFloor;

        public ulong Owner { get; }
        public byte Index { get; }

        /// <summary>
        /// Total ability points the <see cref="IActionSet"/> owner may spend on ability tiers.
        /// </summary>
        /// <remarks>
        /// One pool for the whole character: the per level grant summed over every level reached,
        /// plus the item granted bonus and the Primal Matrix contribution. The client stores only
        /// what it is told and never works this out itself, so it has to be sent.
        /// </remarks>
        public int TotalAbilityPoints => CalculateAbilityPointTotal(
            player.Level, BonusAbilityPoints, MatrixAbilityPoints);

        /// <summary>
        /// Ability points the <see cref="IActionSet"/> owner has left to spend in this action set.
        /// </summary>
        /// <remarks>
        /// Derived from the tiers the action set's abilities stand at, never stored, so a tier that
        /// goes down, lowered, unslotted, or locked by a lost prerequisite, gives its points back
        /// without a refund step of its own.
        /// </remarks>
        public int AbilityPoints
        {
            get
            {
                int remaining = TotalAbilityPoints - SpentAbilityPoints;
                return remaining <= 0 ? 0 : remaining;
            }
        }

        /// <summary>
        /// Ability points the tiers of the <see cref="IActionSet"/>'s abilities account for.
        /// </summary>
        /// <remarks>
        /// The tier an ability reads as in this action set, which is 0 while its prerequisite gate
        /// is not met however high a tier it carries, so a locked ability costs nothing. Only an
        /// ability occupying one of the action set's slots can be counted: a tier bought in a spec
        /// and then unslotted has nowhere to be kept.
        /// </remarks>
        public int SpentAbilityPoints
        {
            get
            {
                int spent = 0;

                foreach (IActionSetShortcut shortcut in Actions)
                {
                    if (shortcut.ShortcutType != ShortcutType.SpellbookItem)
                        continue;

                    spent += CalculateTierCost(shortcut.ObjectId,
                        spellManager.GetEffectiveTier(shortcut.ObjectId, Index));
                }

                return spent;
            }
        }

        /// <summary>
        /// Ability points granted by <c>Ability Tier Point Unlock</c> items.
        /// </summary>
        /// <remarks>
        /// One accumulator for the whole character, so every action set reads the same value; the
        /// client keeps one of its own, written only by the update the server sends for it and by
        /// the character create message. On shipped data its maximum is 7.
        /// </remarks>
        public uint BonusAbilityPoints => spellManager.BonusAbilityPoints;

        /// <summary>
        /// Ability points granted by the Primal Matrix.
        /// </summary>
        /// <remarks>
        /// That feature does not exist yet, so the contribution is 0. On shipped data its maximum
        /// is 9. The client expects it folded into the total rather than kept beside it.
        /// </remarks>
        // the Primal Matrix grants no ability point here, and nothing changes this: the feature
        // does not exist, so the term stays a constant 0 rather than a stored value.
        public static uint MatrixAbilityPoints => 0u;

        /// <summary>
        /// Total AMP points the <see cref="IActionSet"/> owner may spend.
        /// </summary>
        /// <remarks>
        /// The client recomputes this from the player's level, the item granted bonus and the
        /// Primal Matrix contribution every time any of the three changes, and stores no maximum of
        /// its own; so neither do we. 0 below level 10, 7 at level 10, 47 at level 50.
        /// </remarks>
        public byte AmpPointLimit => CalculateAmpPointLimit(
            player.Level, spellManager.BonusAmpPower, MatrixAmpPower);

        /// <summary>
        /// AMP points the <see cref="IActionSet"/> owner has left to spend.
        /// </summary>
        public byte AmpPoints
        {
            get
            {
                int remaining = AmpPointLimit - spentAmpPoints;
                return remaining <= 0 ? (byte)0 : (byte)remaining;
            }
        }

        /// <summary>
        /// AMP points granted by the Primal Matrix.
        /// </summary>
        /// <remarks>
        /// The client keeps this in a slot of its own, written only by the Primal Matrix update the
        /// server sends. That feature does not exist here, so the contribution is 0; on shipped data
        /// its maximum is 9.
        /// </remarks>
        public static uint MatrixAmpPower => 0u;

        /// <summary>
        /// Collection of <see cref="IActionSetShortcut"/> contained in the <see cref="IActionSet"/>.
        /// </summary>
        public IEnumerable<IActionSetShortcut> Actions => actions.Values.Where(a => !a.PendingDelete);

        /// <summary>
        /// Collection of <see cref="IActionSetAmp"/> contained in the <see cref="IActionSet"/>.
        /// </summary>
        public IEnumerable<IActionSetAmp> Amps => amps.Values.Where(a => !a.PendingDelete);

        private readonly Dictionary<UILocation, IActionSetShortcut> actions = new();
        private readonly Dictionary<ushort, IActionSetAmp> amps = new();

        private readonly IPlayer player;

        // not player.SpellManager: the action sets are built from inside the ISpellManager
        // constructor, before the player's own reference to it has been assigned.
        private readonly ISpellManager spellManager;

        private ushort spentAmpPoints;

        // one line per base spell, not per request, so a gap in the tier rows is reported without
        // repeating on every point count
        private static readonly HashSet<uint> missingTierCostsLogged = new();

        private ActionSetSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IActionSet"/> with supplied index.
        /// </summary>
        public ActionSet(byte index, IPlayer player, ISpellManager spellManager)
        {
            Owner             = player.CharacterId;
            Index             = index;
            this.player       = player;
            this.spellManager = spellManager;
        }

        /// <summary>
        /// Calculate the total spendable AMP points for the supplied level and bonuses.
        /// </summary>
        /// <remarks>
        /// The client's own formula, with the <see cref="AmpPointGameFormulaId"/> constants:
        /// level below the floor gives 0, otherwise (int)((level - floor) * perLevel) + matrix +
        /// bonus + flat base. The truncation is toward zero, as the client's cvttss2si is.
        /// </remarks>
        public static byte CalculateAmpPointLimit(uint level, short bonusPower, uint matrixPower)
        {
            GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(AmpPointGameFormulaId);

            uint  levelFloor = AmpPointLevelFloor;
            uint  flatBase   = entry?.Dataint01 ?? fallbackAmpPointFlatBase;
            float perLevel   = entry?.Datafloat0 ?? fallbackAmpPointPerLevel;

            if (level < levelFloor)
                return 0;

            long total = (long)((level - levelFloor) * perLevel) + matrixPower + bonusPower + flatBase;

            if (total <= 0L)
                return 0;

            return total > byte.MaxValue ? byte.MaxValue : (byte)total;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == ActionSetSaveMask.None)
                return;

            if ((saveMask & ActionSetSaveMask.ActionSetAmps) != 0)
            {
                foreach ((ushort id, IActionSetAmp amp) in amps.OrderBy(i => i.Value.PendingDelete == true).ToList())
                {
                    if (amp.PendingDelete)
                        amps.Remove(id);

                    amp.Save(context);
                }
            }

            if ((saveMask & ActionSetSaveMask.ActionSetActions) != 0)
            {
                foreach ((UILocation location, IActionSetShortcut shortcut) in actions.OrderBy(i => i.Value.PendingDelete == true).ToList())
                {
                    if (shortcut.PendingDelete)
                        actions.Remove(location);

                    shortcut.Save(context);
                }
            }

            saveMask = ActionSetSaveMask.None;
        }

        /// <summary>
        /// Return <see cref="IActionSetShortcut"/> at supplied <see cref="UILocation"/>.
        /// </summary>
        public IActionSetShortcut GetShortcut(UILocation location)
        {
            if (!actions.TryGetValue(location, out IActionSetShortcut shortcut))
                return null;

            return shortcut.PendingDelete ? null : shortcut;
        }

        /// <summary>
        /// Return <see cref="IActionSetShortcut"/> with supplied <see cref="ShortcutType"/> and object id.
        /// </summary>
        public IActionSetShortcut GetShortcut(ShortcutType type, uint objectId)
        {
            IActionSetShortcut shortcut = actions.Values
                .Where(a => !a.PendingDelete)
                .SingleOrDefault(a => a.ShortcutType == type && a.ObjectId == objectId);

            return shortcut;
        }

        /// <summary>
        /// Return <see cref="IActionSetAmp"/> with supplied id.
        /// </summary>
        public IActionSetAmp GetAmp(ushort id)
        {
            if (!amps.TryGetValue(id, out IActionSetAmp amp))
                return null;

            return amp.PendingDelete ? null : amp;
        }

        /// <summary>
        /// Add shortcut to <see cref="IActionSet"/> to supplied <see cref="UILocation"/>.
        /// </summary>
        public void AddShortcut(UILocation location, ShortcutType type, uint objectId, byte tier)
        {
            if (actions.TryGetValue(location, out IActionSetShortcut shortcut) && !shortcut.PendingDelete)
                throw new InvalidOperationException($"Failed to add shortcut {type} {objectId} to {location}, location is occupied!");

            if (shortcut != null)
            {
                shortcut.EnqueueDelete(false);
                shortcut.ShortcutType = type;
                shortcut.ObjectId     = objectId;
                shortcut.Tier         = tier;
            }
            else
                actions.Add(location, new ActionSetShortcut(this, location, type, objectId, tier));

            saveMask |= ActionSetSaveMask.ActionSetActions;

            log.Trace($"Added shortcut {type} {objectId} at {location} to action set {Index}.");
        }

        /// <summary>
        /// Add shortcut to <see cref="IActionSet"/> from an existing database model.
        /// </summary>
        public void AddShortcut(CharacterActionSetShortcutModel model)
        {
            var shortcut = new ActionSetShortcut(this, model);

            actions.Add(shortcut.Location, shortcut);
        }

        /// <summary>
        /// Update a <see cref="ShortcutType.SpellbookItem"/> shortcut with supplied tier, returning
        /// whether the action set holds a shortcut the tier could be written to.
        /// </summary>
        /// <remarks>
        /// A tier change may legitimately name an ability that occupies none of the action set's
        /// slots, because the request that carries it is not restricted to the slotted ones. Such a
        /// tier has nowhere to be kept here, so it is ignored rather than refused and the ability
        /// stays at the tier it had.
        /// </remarks>
        public bool UpdateSpellShortcut(uint spell4BaseId, byte tier)
        {
            IActionSetShortcut shortcut = GetShortcut(ShortcutType.SpellbookItem, spell4BaseId);
            if (shortcut == null)
                return false;

            shortcut.Tier = tier;
            saveMask |= ActionSetSaveMask.ActionSetActions;
            return true;
        }

        /// <summary>
        /// Remove shortcut from <see cref="IActionSet"/> at supplied <see cref="UILocation"/>.
        /// </summary>
        public void RemoveShortcut(UILocation location)
        {
            IActionSetShortcut shortcut = GetShortcut(location);
            if (shortcut == null)
                throw new ArgumentException($"Failed to remove shortcut from {location}, location isn't occupied!");

            if (shortcut.PendingCreate)
                actions.Remove(location);
            else
            {
                shortcut.EnqueueDelete(true);
                saveMask |= ActionSetSaveMask.ActionSetActions;
            }

            log.Trace($"Removed shortcut {shortcut.ShortcutType} {shortcut.ObjectId} at {location} from action set {Index}.");
        }

        /// <summary>
        /// Calculate the total spendable ability points for the supplied level and bonuses.
        /// </summary>
        /// <remarks>
        /// The per level grant is a <see cref="XpPerLevelEntry"/> column rather than a formula, so
        /// the total is that column summed over levels 1 to the supplied level, plus the two
        /// additive sources. Levels below the first that grants any contribute nothing, and on
        /// shipped data the sum reaches 41 at level 50.
        /// </remarks>
        public static int CalculateAbilityPointTotal(uint level, uint bonusPoints, uint matrixPoints)
        {
            long total = (long)bonusPoints + matrixPoints;

            for (uint i = 1; i <= level; i++)
                total += GameTableManager.Instance.XpPerLevel.GetEntry(i)?.AbilityPointsPerLevel ?? 0u;

            if (total <= 0L)
                return 0;

            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        /// <summary>
        /// Calculate the ability points needed to reach supplied tier of supplied base spell.
        /// </summary>
        /// <remarks>
        /// The sum of the per tier cost of tiers 2 to the supplied tier: tier 0 is the ability
        /// locked and tier 1 is the ability as it is unlocked, and neither costs anything. The cost
        /// of a tier is the <see cref="Spell4Entry"/> column of that tier's own row, which is not a
        /// flat amount per tier and is 0 for every tier of some abilities. A tier the table carries
        /// no row for costs nothing.
        /// </remarks>
        public static int CalculateTierCost(uint spell4BaseId, byte tier)
        {
            if (tier < 2)
                return 0;

            ISpellBaseInfo baseInfo = LegacyServiceProvider.Provider
                .GetService<ISpellInfoManager>()
                .GetSpellBaseInfo(spell4BaseId);

            if (baseInfo == null)
                return 0;

            int cost = 0;
            bool missing = false;

            for (byte i = 2; i <= tier; i++)
            {
                ISpellInfo tierInfo = i <= baseInfo.TierCount ? baseInfo.GetSpellInfo(i) : null;
                if (tierInfo == null)
                {
                    missing = true;
                    continue;
                }

                cost += (int)tierInfo.Entry.AbilityPointCost;
            }

            if (missing && missingTierCostsLogged.Add(spell4BaseId))
                log.Debug($"Base spell {spell4BaseId} has no row for one or more tiers up to {tier}; those tiers cost nothing.");

            return cost;
        }

        /// <summary>
        /// Add AMP to <see cref="IActionSet"/> with supplied id.
        /// </summary>
        public void AddAmp(ushort id)
        {
            EldanAugmentationEntry entry = GameTableManager.Instance.EldanAugmentation.GetEntry(id);
            if (entry == null)
                throw new ArgumentException($"Invalid eldan augmentation id {id}!");

            if (amps.TryGetValue(id, out IActionSetAmp amp) && !amp.PendingDelete)
                throw new InvalidOperationException($"Failed to add AMP {id}, location is already occupied!");

            if (entry.PowerCost > AmpPoints)
                throw new InvalidOperationException($"Failed to add AMP {id}, {entry.PowerCost} power exceeds the {AmpPoints} remaining of a {AmpPointLimit} point budget!");

            checked
            {
                spentAmpPoints += (ushort)entry.PowerCost;
            }

            if (amp != null)
                amp.EnqueueDelete(false);
            else
                amps.Add(id, new ActionSetAmp(this, entry, true));

            saveMask |= ActionSetSaveMask.ActionSetAmps;

            CastAmpSpell(entry);

            log.Trace($"Added AMP {id} to action set {Index}.");
        }

        /// <summary>
        /// Add AMP to <see cref="IActionSet"/> from an existing database model.
        /// </summary>
        public void AddAmp(CharacterActionSetAmpModel model)
        {
            EldanAugmentationEntry entry = GameTableManager.Instance.EldanAugmentation.GetEntry(model.AmpId);
            if (entry == null)
                throw new ArgumentException();

            // the login path does not refuse a stored selection that no longer fits the budget - a
            // character whose bonus power was reduced would otherwise fail to load. AmpPoints floors
            // at 0 until the owner respecs.
            checked
            {
                spentAmpPoints += (ushort)entry.PowerCost;
            }

            if (spentAmpPoints > AmpPointLimit)
            {
                log.Warn($"Action set {Index} of character {Owner} has {spentAmpPoints} AMP power " +
                    $"spent against a {AmpPointLimit} point budget.");
            }

            amps.Add(model.AmpId, new ActionSetAmp(this, entry, false));
        }

        /// <summary>
        /// Return every <see cref="IActionSetAmp"/> a respec of supplied <see cref="AmpRespecType"/>
        /// and value would remove.
        /// </summary>
        /// <remarks>
        /// The message that asks for a respec names one AMP, one category or nothing at all, so the
        /// set it frees is worked out here rather than taken from the client.
        /// <see cref="AmpRespecType.Single"/> frees the named AMP together with every selected AMP
        /// that requires it, directly or through a chain of requirements, because an AMP whose
        /// requirement has gone could not stay selected. A request that frees nothing: an AMP that
        /// is not selected, a category that holds none, an empty action set, a type that does not
        /// exist, gives an empty set rather than an error, so client input alone cannot fail here.
        /// </remarks>
        public List<IActionSetAmp> GetAmpRemovalSet(AmpRespecType type, uint value)
        {
            switch (type)
            {
                case AmpRespecType.Full:
                    return Amps.ToList();
                case AmpRespecType.Section:
                    return Amps
                        .Where(a => a.Entry.EldanAugmentationCategoryId == value)
                        .ToList();
                case AmpRespecType.Single:
                {
                    if (value > ushort.MaxValue)
                        return [];

                    IActionSetAmp amp = GetAmp((ushort)value);
                    if (amp == null)
                        return [];

                    var removal = new List<IActionSetAmp> { amp };

                    // every selected AMP requiring one already in the set joins it, and is then
                    // itself examined, so a chain of any length is followed to its end
                    for (int i = 0; i < removal.Count; i++)
                    {
                        uint required = removal[i].Entry.Id;

                        foreach (IActionSetAmp dependent in Amps)
                        {
                            if (dependent.Entry.EldanAugmentationIdRequired != required)
                                continue;

                            if (removal.Any(a => a.Entry.Id == dependent.Entry.Id))
                                continue;

                            removal.Add(dependent);
                        }
                    }

                    return removal;
                }
                default:
                    return [];
            }
        }

        /// <summary>
        /// Remove one or more AMP's from <see cref="IActionSet"/> depending on supplied <see cref="AmpRespecType"/>.
        /// </summary>
        /// <remarks>
        /// Removes exactly what <see cref="GetAmpRemovalSet"/> names, so the AMPs a respec was
        /// priced against are the AMPs it takes.
        /// </remarks>
        public void RemoveAmp(AmpRespecType type, uint value)
        {
            foreach (IActionSetAmp amp in GetAmpRemovalSet(type, value))
                RemoveAmp(amp);
        }

        private void RemoveAmp(IActionSetAmp amp)
        {
            if (amp == null)
                throw new ArgumentNullException();

            checked
            {
                spentAmpPoints -= (ushort)Math.Min(spentAmpPoints, amp.Entry.PowerCost);
            }

            if (amp.PendingCreate)
                amps.Remove((ushort)amp.Entry.Id);
            else
            {
                amp.EnqueueDelete(true);
                saveMask |= ActionSetSaveMask.ActionSetAmps;
            }

            FinishAmpSpell(amp.Entry);

            log.Trace($"Removed AMP {amp.Entry.Id} from action set {Index}.");
        }

        /// <summary>
        /// Cast the spell of every <see cref="IActionSetAmp"/> in the <see cref="IActionSet"/>.
        /// </summary>
        public void CastAmps()
        {
            foreach (IActionSetAmp amp in Amps)
                CastAmpSpell(amp.Entry);
        }

        /// <summary>
        /// Finish the spell of every <see cref="IActionSetAmp"/> in the <see cref="IActionSet"/>.
        /// </summary>
        public void FinishAmps()
        {
            foreach (IActionSetAmp amp in Amps)
                FinishAmpSpell(amp.Entry);
        }

        /// <summary>
        /// Cast the <see cref="EldanAugmentationEntry"/> spell, in the shape of a class passive.
        /// </summary>
        private void CastAmpSpell(EldanAugmentationEntry entry)
        {
            if (entry.Spell4IdAugment == 0u)
                return;

            if (player.HasSpell(entry.Spell4IdAugment, out ISpell _))
                return;

            player.CastSpell(entry.Spell4IdAugment, new SpellParameters
            {
                UserInitiatedSpellCast = false
            });
        }

        /// <summary>
        /// Finish the <see cref="EldanAugmentationEntry"/> spell, if it is running.
        /// </summary>
        private void FinishAmpSpell(EldanAugmentationEntry entry)
        {
            if (entry.Spell4IdAugment == 0u)
                return;

            if (player.HasSpell(entry.Spell4IdAugment, out ISpell spell))
                spell.Finish();
        }

        /// <summary>
        /// Build a network representation of the <see cref="IActionSetShortcut"/>'s in the <see cref="IActionSet"/>.
        /// </summary>
        public ServerActionSet BuildServerActionSet(LimitedActionSetResult result = LimitedActionSetResult.Ok)
        {
            var serverActionSet = new ServerActionSet
            {
                SpecIndex   = Index,
                Unlocked    = 1,
                Result      = result
            };

            for (UILocation i = 0; i < (UILocation)MaxActionCount; i++)
            {
                IActionSetShortcut action = GetShortcut(i);
                serverActionSet.Actions.Add(new ServerActionSet.Action
                {
                    ShortcutType = action?.ShortcutType ?? ShortcutType.None,
                    ObjectId     = action?.ObjectId ?? 0,
                    Location     = new ItemLocation
                    {
                        // a SpellbookItem shortcut is backed by an InventoryLocation.Ability item.
                        // A Spell shortcut has no inventory backing at all - the Spell4BaseId in
                        // ObjectId is all of it - so it carries the sentinel an empty slot carries.
                        // TODO: a BagItem, Macro or GameCommand shortcut has no ability item behind
                        // it either, and all three still get Ability here.
                        Location = action?.ShortcutType switch
                        {
                            null               => (InventoryLocation)300, // empty slot, no idea why 300, this is what retail did
                            ShortcutType.Spell => (InventoryLocation)300,
                            _                  => InventoryLocation.Ability
                        },
                        BagIndex = (uint)(action?.Location ?? i)
                    }
                });
            }

            return serverActionSet;
        }

        /// <summary>
        /// Build a network representation of the <see cref="IActionSetAmp"/>'s in the <see cref="IActionSet"/>.
        /// </summary>
        public ServerAmpList BuildServerAmpList()
        {
            var serverAmpList = new ServerAmpList
            {
                SpecIndex = Index
            };

            foreach (IActionSetAmp amp in Amps)
                serverAmpList.Amps.Add((ushort)amp.Entry.Id);

            return serverAmpList;
        }
    }
}
