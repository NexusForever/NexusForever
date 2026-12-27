using NexusForever.Game.Static.Entity;
using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model.Item
{
    public class BuybackItem : IWritable
    {
        public uint UniqueId { get; set; }
        public uint Item2Id { get; set; }
        public uint Quantity { get; set; }
        public CraftStats CircuitData { get; set; } = new();
        public RuneSlots GlyphData { get; set; } = new();
        public ItemThresholds ThresholdData { get; set; } = new();
        public ulong MakerCharacterId { get; set; }
        public uint WorldReq_Item2Id { get; set; }
        public uint[] ChargeAmounts { get; set; } = new uint[5];
        public uint[] GlyphItem2Ids { get; set; } = new uint[8];
        public ulong[] CurrencyAmount { get; set; } = new ulong[2];
        public CurrencyType[] CurrencyTypeId { get; set; } = new CurrencyType[2];
        public WorldRequirements WorldRequirements { get; set; } = new();

        public void Write(GamePacketWriter writer)
        {
            writer.Write(UniqueId);
            writer.Write(Item2Id, 18u);
            writer.Write(Quantity);
            CircuitData.Write(writer);
            GlyphData.Write(writer);
            ThresholdData.Write(writer);
            writer.Write(MakerCharacterId);
            writer.Write(WorldReq_Item2Id, 18u);

            for (int i = 0; i < ChargeAmounts.Length; i++)
                writer.Write(ChargeAmounts[i]);

            for (int i = 0; i < GlyphItem2Ids.Length; i++)
                writer.Write(GlyphItem2Ids[i]);

            writer.Write(CurrencyAmount[0]);
            writer.Write(CurrencyAmount[1]);
            writer.Write(CurrencyTypeId[0], 4u);
            writer.Write(CurrencyTypeId[1], 4u);

            WorldRequirements.Write(writer);
        }
    }
}
