using NexusForever.Game.Static.Abilities;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell
{
    /// <summary>
    /// Credit cost of giving up one or more of an <see cref="Abstract.Spell.IActionSet"/>'s AMPs.
    /// </summary>
    /// <remarks>
    /// The client's own formula, so that the figure it shows before the confirmation dialog and the
    /// figure charged here are the same to the last digit. A multiplier is scaled from the owner's
    /// level and the cost is that multiplier times the AMP power the respec frees.
    /// <see cref="AmpRespecType.Single"/> pays a tenth more per power point than
    /// <see cref="AmpRespecType.Section"/> or <see cref="AmpRespecType.Full"/>, which is the only
    /// way the three differ. The arithmetic is single precision throughout and truncates toward
    /// zero once, at the end; the multiplier is a whole number already, so the bulk types need no
    /// rounding at all.
    /// </remarks>
    public static class AmpRespecCost
    {
        /// <summary>
        /// <see cref="GameFormulaEntry"/> id holding the level multiplier's constants.
        /// </summary>
        /// <remarks>
        /// Datafloat0 = 0.117692 is the scale, Datafloat01 = -4.6 the level offset and
        /// Datafloat02 = 4.0 the exponent. The client carries byte identical immediates for all
        /// three, so the fallbacks below only mirror the shipped row.
        /// </remarks>
        public const uint CurveGameFormulaId = 1118u;

        /// <summary>
        /// <see cref="GameFormulaEntry"/> id holding the <see cref="AmpRespecType.Single"/> surcharge.
        /// </summary>
        /// <remarks>
        /// Datafloat0 = 1.1, again with a byte identical immediate in the client.
        /// </remarks>
        public const uint SurchargeGameFormulaId = 1190u;

        /// <summary>
        /// Level the multiplier's divisor is measured from.
        /// </summary>
        private const uint levelPole = 5u;

        /// <summary>
        /// Lowest level a cost is defined at.
        /// </summary>
        /// <remarks>
        /// The divisor is the level above <see cref="levelPole"/>, so no level at or below it has a
        /// value; no AMP can be selected that early either, so a respec below this level is refused
        /// rather than priced.
        /// </remarks>
        public const uint MinimumLevel = levelPole + 1u;

        private const float fallbackScale     = 0.117692f;
        private const float fallbackOffset    = -4.6f;
        private const float fallbackExponent  = 4.0f;
        private const float fallbackSurcharge = 1.1f;

        /// <summary>
        /// Credits a respec of supplied <see cref="AmpRespecType"/> costs at supplied level for
        /// supplied freed AMP power.
        /// </summary>
        /// <remarks>
        /// <paramref name="power"/> is the summed power cost of every AMP the respec removes, which
        /// for <see cref="AmpRespecType.Single"/> includes the AMPs that depend on the named one.
        /// Freeing no power costs nothing.
        /// </remarks>
        public static ulong Calculate(AmpRespecType type, uint level, uint power)
        {
            uint multiplier = CalculateMultiplier(level);

            if (type != AmpRespecType.Single)
                return (ulong)multiplier * power;

            GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(SurchargeGameFormulaId);

            float surcharge = entry?.Datafloat0 ?? fallbackSurcharge;

            // the surcharged multiplier is rounded to single precision before it meets the power,
            // and the one truncation is on the product
            float scaled = multiplier * surcharge;

            return (ulong)(scaled * power);
        }

        /// <summary>
        /// Credits one point of freed AMP power costs at supplied level, before any surcharge.
        /// </summary>
        /// <remarks>
        /// 1 at levels 6 and 7, 5 at level 8 and 11111 at level 50. 0 below
        /// <see cref="MinimumLevel"/>, where the formula has no value.
        /// </remarks>
        public static uint CalculateMultiplier(uint level)
        {
            if (level < MinimumLevel)
                return 0u;

            GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(CurveGameFormulaId);

            float scale    = entry?.Datafloat0  ?? fallbackScale;
            float offset   = entry?.Datafloat01 ?? fallbackOffset;
            float exponent = entry?.Datafloat02 ?? fallbackExponent;

            float multiplier = MathF.Pow(level + offset, exponent) * scale / (level - levelPole);

            // the curve is below one for the first two levels AMPs exist at, and a power point
            // never costs nothing
            return Math.Max(1u, (uint)multiplier);
        }
    }
}
