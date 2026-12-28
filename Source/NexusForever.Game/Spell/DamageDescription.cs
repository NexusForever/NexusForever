using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.Game.Spell
{
    public class DamageDescription : IDamageDescription
    {
        public uint RawDamage { get; set; }
        public uint RawScaledDamage { get; set; }
        public uint AbsorbedAmount { get; set; }
        public uint ShieldAbsorbAmount { get; set; }
        public uint AdjustedDamage { get; set; }
        public uint OverkillAmount { get; set; }
        public bool KilledTarget { get; set; }
        public CombatResult CombatResult { get; set; }
        public DamageType DamageType { get; set; }
        public IDamageDescription MultiHit { get; set; }

        public SpellEffectResult Build()
        {
            var result = new SpellEffectResult
            {
                RawDamage          = RawDamage,
                RawScaledDamage    = RawScaledDamage,
                AbsorbedAmount     = AbsorbedAmount,
                ShieldAbsorbAmount = ShieldAbsorbAmount,
                AdjustedDamage     = AdjustedDamage,
                OverkillAmount     = OverkillAmount,
                KilledTarget       = KilledTarget,
                CombatResult       = CombatResult,
                DamageType         = DamageType
            };

            if (MultiHit != null)
            {
                result.AdditionaEffectResults.Add(new SpellEffectResult.AdditionalEffectResult
                {
                    RawDamage    = MultiHit.RawDamage,
                    Amount       = MultiHit.AdjustedDamage,
                    Absorption   = MultiHit.AbsorbedAmount,
                    Shield       = MultiHit.ShieldAbsorbAmount,
                    Overkill     = MultiHit.OverkillAmount,
                    CombatResult = MultiHit.CombatResult switch
                    {
                        CombatResult.Avoid    => AdditionalCombatResult.Avoid,
                        CombatResult.Critical => AdditionalCombatResult.Critical,
                        _                     => AdditionalCombatResult.Hit
                    }
                });
            }

            return result;
        }
    }
}
