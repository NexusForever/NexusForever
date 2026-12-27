using System.Collections.Frozen;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Abstract.Quest.Periodic;

namespace NexusForever.Game.Quest.Periodic
{
    public class PeriodicQuestRotationGroup : IPeriodicQuestRotationGroup
    {
        public uint Id { get; private set; }
        public uint Count => (uint)offers.Count;

        private FrozenSet<uint> offers;

        public void Initialise(uint id, IEnumerable<uint> offers)
        {
            Id          = id;
            this.offers = offers.ToFrozenSet();
        }

        public IEnumerable<uint> GetOffers()
        {
            return offers;
        }

        public bool IsValidQuest(IQuestInfo info)
        {
            return offers.Contains(info.Entry.Id);
        }
    }
}
