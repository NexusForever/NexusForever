using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.Game.Abstract.Spell
{
    public interface IDamageDescription : INetworkBuildable<SpellEffectResult>
    {
        uint RawDamage { get; set; }
        uint RawScaledDamage { get; set; }
        uint AbsorbedAmount { get; set; }
        uint ShieldAbsorbAmount { get; set; }
        uint AdjustedDamage { get; set; }
        uint GlanceAmount { get; set; }

        /// <summary>
        /// Damage beyond the health of the target, 0 unless the target is killed.
        /// </summary>
        /// <remarks>
        /// This is negative for the first hit of a multi-hit if only the second hit kills the target.
        /// </remarks>
        int OverkillAmount { get; set; }

        bool KilledTarget { get; set; }
        CombatResult CombatResult { get; set; }
        DamageType DamageType { get; set; }

        /// <summary>
        /// Second hit of a multi-hit, null if the hit did not multi-hit.
        /// </summary>
        IDamageDescription MultiHit { get; set; }
    }
}
