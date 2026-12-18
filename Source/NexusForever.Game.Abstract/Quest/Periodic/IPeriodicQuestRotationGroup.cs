namespace NexusForever.Game.Abstract.Quest.Periodic
{
    public interface IPeriodicQuestRotationGroup
    {
        uint Id { get; }
        uint Count { get; }

        void Initialise(uint id, IEnumerable<uint> offers);

        IEnumerable<uint> GetOffers();

        bool IsValidQuest(IQuestInfo info);
    }
}
