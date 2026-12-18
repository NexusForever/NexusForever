using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NetworkBuybackItem = NexusForever.Network.World.Message.Model.Item.BuybackItem;

namespace NexusForever.Game.Entity
{
    public class BuybackItem : IBuybackItem
    {
        public uint UniqueId { get; }
        public IItem Item { get; }
        public uint Quantity { get; }
        public List<(CurrencyType CurrencyTypeId, ulong CurrencyAmount)> CurrencyChange { get; }

        public bool HasExpired => timeToExpire <= 0d;
        private double timeToExpire = 1800d;

        public BuybackItem(uint uniqueId, IItem item, uint quantity, List<(CurrencyType CurrencyTypeId, ulong CurrencyAmount)> currencyChange)
        {
            UniqueId       = uniqueId;
            Item           = item;
            Quantity       = quantity;
            CurrencyChange = currencyChange;
        }

        public void Update(double lastTick)
        {
            timeToExpire -= lastTick;
        }

        public NetworkBuybackItem Build()
        {
            var networkBuybackItem = new NetworkBuybackItem
            {
                UniqueId = UniqueId,
                Item2Id  = Item.Info.Id,
                Quantity = Quantity,
            };

            for (int i = 0; i < CurrencyChange.Count && i < 2; i++)
            {
                networkBuybackItem.CurrencyTypeId[i] = CurrencyChange[i].CurrencyTypeId;
                networkBuybackItem.CurrencyAmount[i] = CurrencyChange[i].CurrencyAmount;
            }

            return networkBuybackItem;
        }
    }
}
