using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model.Abilities
{
    /// <summary>
    /// Carries the character's accumulator of ability tier points granted by items.
    /// </summary>
    /// <remarks>
    /// The client stores this on its own and attaches no further meaning to it: it does not add the
    /// value into the ability point total it shows, so this message only makes sense together with
    /// a <see cref="ServerAbilityPoints"/> carrying a total that already includes it. Sent after
    /// every grant and once in the login burst beside the counts, where a value of 0 is a
    /// legitimate send.
    /// </remarks>
    [Message(GameMessageOpcode.ServerBonusAbilityPoints)]
    public class ServerBonusAbilityPoints : IWritable
    {
        /// <summary>
        /// Ability tier points granted by <c>Ability Tier Point Unlock</c> items, 0..7.
        /// </summary>
        public uint BonusAbilityPoints { get; set; }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(BonusAbilityPoints);
        }
    }
}
