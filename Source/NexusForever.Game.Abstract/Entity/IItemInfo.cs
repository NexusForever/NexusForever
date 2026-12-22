using System.Collections.Immutable;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Item;
using NexusForever.GameTable.Model;
using NexusForever.GameTable.Static;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IItemInfo
    {
        uint Id { get; }
        Item2Entry Entry { get; }
        Item2FamilyEntry FamilyEntry { get; }
        Item2CategoryEntry CategoryEntry { get; }
        Item2TypeEntry TypeEntry { get; }
        ItemSlotEntry SlotEntry { get; }
        ItemBudgetEntry BudgetEntry { get; }
        ItemStatEntry StatEntry { get; }
        ItemQualityEntry QualityEntry { get; }
        ItemSpecialEntry SpecialEntry { get; }
        SecondaryItemFlags SecondaryItemFlags { get; }

        Quality Quality { get; }

        float ItemPower { get; }

        /// <summary>
        /// Budget for the effects of a spell cast from this <see cref="IItemInfo"/>.
        /// </summary>
        float SpellBudget { get; }

        ImmutableDictionary<Property, float> Properties { get; }

        /// <summary>
        /// Return the display id for <see cref="IItemInfo"/>.
        /// </summary>
        ushort GetDisplayId();

        /// <summary>
        /// Returns the <see cref="CurrencyType"/> this <see cref="IItemInfo"/> can be purchased for at a vendor.
        /// </summary>
        CurrencyType GetVendorBuyCurrency(byte index);

        /// <summary>
        /// Returns the amount of <see cref="CurrencyType"/> this <see cref="IItemInfo"/> can be purchased for at a vendor.
        /// </summary>
        uint GetVendorBuyAmount(byte index);

        /// <summary>
        /// Returns the <see cref="CurrencyType"/> this <see cref="IItemInfo"/> sells for at a vendor.
        /// </summary>
        CurrencyType GetVendorSellCurrency(byte index);

        /// <summary>
        /// Returns the amount of <see cref="CurrencyType"/> this <see cref="IItemInfo"/> sells for at a vendor.
        /// </summary>
        uint GetVendorSellAmount(byte index);

        /// <summary>
        /// Returns if item can be equipped into an item slot.
        /// </summary>
        bool IsEquippable();

        /// <summary>
        /// Returns if item can be equipped into item slot <see cref="EquippedItem"/>.
        /// </summary>
        bool IsEquippableIntoSlot(EquippedItem bagIndex);

        /// <summary>
        /// Returns if item can be stacked with other items of the same type.
        /// </summary>
        bool IsStackable();

        /// <summary>
        /// Returns if item can be used as a bag for expanding inventory slots.
        /// </summary>
        bool IsEquippableBag();
    }
}