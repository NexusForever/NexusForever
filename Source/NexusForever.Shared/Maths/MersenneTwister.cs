namespace NexusForever.Shared.Maths
{
    public static class MersenneTwister
    {
        // The initialisation multiplier used to seed the state sequence when a single value is used as seed.
        private const uint InitialisationMultiplier = 1812433253u;
        // The shift size used on twists to transform the values.
        private const uint ShiftSize = 397u;
        // The XOR mask applied as the linear function on each twist.
        private const uint XORMask = 0x9908b0dfu;
        // The XOR mask used as parameter b in the tempering process of the generation algorithm.
        private const uint TemperingB = 0x9d2c5680u;
        // The XOR mask used as parameter c in the tempering process of the generation algorithm.
        private const uint TemperingC = 0xefc60000u;
        // The shift size of parameter l used in the tempering process of the generation algorithm.
        private const int TemperingL = 18;
        // The shift size of parameter s used in the tempering process of the generation algorithm.
        private const int TemperingS = 7;
        // The shift size of parameter t used in the tempering process of the generation algorithm.
        private const int TemperingT = 15;
        // The shift size of parameter u used in the tempering process of the generation algorithm.
        private const int TemperingU = 11;

        public static uint First(uint seed)
        {
            uint at1 = unchecked(InitialisationMultiplier * (seed ^ (seed >> 30)) + 1u);
            uint state = at1;
            for (uint i = 2; i <= ShiftSize; i++)
                state = unchecked(InitialisationMultiplier * (state ^ (state >> 30)) + i);

            uint pair = (seed & 0x80000000u) | (at1 & 0x7fffffffu);
            uint value = state ^ (pair >> 1) ^ ((pair & 1u) == 0u ? 0u : XORMask);
            value ^= value >> TemperingU;
            value ^= (value << TemperingS) & TemperingB;
            value ^= (value << TemperingT) & TemperingC;
            return value ^ (value >> TemperingL);
        }

        public static double FirstDouble(uint seed)
        {
            return First(seed) * (1d / 4294967296d);
        }
    }
}
