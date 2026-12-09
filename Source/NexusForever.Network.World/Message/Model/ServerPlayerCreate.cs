using NexusForever.Game.Static.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Item;
using FactionId = NexusForever.Game.Static.Reputation.Faction;

namespace NexusForever.Network.World.Message.Model
{
    [Message(GameMessageOpcode.ServerPlayerCreate)]
    public class ServerPlayerCreate : IWritable
    {
        public class Faction : IWritable
        {
            public class FactionReputation : IWritable
            {
                public FactionId FactionId { get; set; }
                public float Value { get; set; }

                public void Write(GamePacketWriter writer)
                {
                    writer.Write(FactionId, 14u);
                    writer.Write(Value);
                }
            }

            public FactionId FactionId { get; set; }
            public List<FactionReputation> FactionReputations { get; set; } = new();

            public void Write(GamePacketWriter writer)
            {
                writer.Write(FactionId, 14u);

                writer.Write((ushort)FactionReputations.Count);
                FactionReputations.ForEach(f => f.Write(writer));
            }
        }

        public class Pet : IWritable
        {
            public uint Guid { get; set; }
            public uint SummoningSpell { get; set; }
            public byte ValidStances { get; set; }
            public byte Stance { get; set; }

            public void Write(GamePacketWriter writer)
            {
                writer.Write(Guid);
                writer.Write(SummoningSpell, 18u);
                writer.Write(ValidStances, 5u);
                writer.Write(Stance, 5u);
            }
        }

        public class CharacterEntitlement : IWritable
        {
            public EntitlementType Entitlement { get; set; }
            public uint Count { get; set; }

            public void Write(GamePacketWriter writer)
            {
                writer.Write(Entitlement, 14u);
                writer.Write(Count);
            }
        }

        public List<InventoryItem> Inventory { get; } = new();
        public ulong[] Money { get; } = new ulong[16];
        public uint Xp { get; set; }
        public uint RestBonusXp { get; set; }
        public ItemProficiency ItemProficiencies { get; set; }
        public uint ElderPoints { get; set; }
        public uint DailyElderPoints { get; set; }
        public byte SpecIndex { get; set; }
        /// <summary>
        /// AMP points granted by <c>AMP Power Upgrade</c> items, 0..10. Signed, and never negative:
        /// see <see cref="Abilities.ServerAmpPowerUpdate.BonusPower"/>.
        /// </summary>
        public short BonusPower { get; set; }
        /// <summary>
        /// Ability tier points granted by <c>Ability Tier Point Unlock</c> items, 0..7: see
        /// <see cref="Abilities.ServerBonusAbilityPoints.BonusAbilityPoints"/>.
        /// </summary>
        public uint BonusAbilityPoints { get; set; }
        public Faction FactionData { get; set; }
        public List<Pet> Pets { get; } = new();
        public uint InputKeySet { get; set; }
        public ushort UnknownBC { get; set; }
        public int ActiveCostumeIndex { get; set; }
        public uint UnknownC4 { get; set; }
        public uint UnknownC8 { get; set; }
        public List<ushort> KnownDyes { get; } = [];
        public ushort[] TradeskillMaterials { get; set; } = new ushort[512];
        public float GearScore { get; set; }
        public bool IsPvpServer { get; set; }
        public uint MatchingEligibilityFlagMask { get; set; } // Mask checked against matchingMapPreqrequisite.matchingEligibilityFlagEnum field. Tbl has no entries though.
        public List<CharacterEntitlement> CharacterEntitlements { set; get; } = [];

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Inventory.Count);
            Inventory.ForEach(i => i.Write(writer));

            for (uint i = 0u; i < Money.Length; i++)
                writer.Write(Money[i]);

            writer.Write(Xp);
            writer.Write(RestBonusXp);
            writer.Write(ItemProficiencies, 32u);
            writer.Write(ElderPoints);
            writer.Write(DailyElderPoints);
            writer.Write(SpecIndex, 3u);
            writer.Write((ushort)BonusPower);
            writer.Write(BonusAbilityPoints);

            FactionData.Write(writer);

            writer.Write(Pets.Count);
            Pets.ForEach(p => p.Write(writer));

            writer.Write(InputKeySet);
            writer.Write(UnknownBC);
            writer.Write(ActiveCostumeIndex);
            writer.Write(UnknownC4);
            writer.Write(UnknownC8);

            writer.Write((byte)KnownDyes.Count, 6u);
            KnownDyes.ForEach(a => writer.Write(a));

            for (uint i = 0u; i < TradeskillMaterials.Length; i++)
                writer.Write(TradeskillMaterials[i]);

            writer.Write(GearScore);
            writer.Write(IsPvpServer);
            writer.Write(MatchingEligibilityFlagMask);

            writer.Write(CharacterEntitlements.Count);
            CharacterEntitlements.ForEach(u => u.Write(writer));
        }
    }
}
