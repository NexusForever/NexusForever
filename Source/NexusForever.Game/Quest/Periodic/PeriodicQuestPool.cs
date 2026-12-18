using NexusForever.Shared.Maths;

namespace NexusForever.Game.Quest.Periodic
{
    public class PeriodicQuestPool(uint id, uint offered)
    {
        private readonly List<(uint Id, uint Weight)> children = [];
        private ulong totalWeight;

        public void AddChild(uint childId, uint weight)
        {
            children.Add((childId, weight));
            totalWeight += weight;
        }

        public IEnumerable<uint> Draw(ulong seed)
        {
            if (offered == 0)
                return [];

            if (offered >= children.Count)
                return children.Select(child => child.Id);

            var available = new List<(uint Id, uint Weight)>(children);
            var selected  = new List<uint>((int)offered);

            ulong total = totalWeight;
            for (uint remaining = offered; remaining > 0; remaining--)
            {
                // the client reseeds MT19937 for each pick using the low 32 bits.
                uint drawSeed = unchecked((uint)seed + id + remaining);
                ulong roll = total <= 1 ? 0 : (ulong)(MersenneTwister.FirstDouble(drawSeed) * total);

                int index = 0;
                while (index < available.Count && roll >= available[index].Weight)
                {
                    roll -= available[index].Weight;
                    index++;
                }

                if (index == available.Count)
                    return [];

                (uint childId, uint weight) = available[index];
                selected.Add(childId);
                total -= weight;

                available.RemoveAt(index);
            }

            return selected;
        }
    }
}
