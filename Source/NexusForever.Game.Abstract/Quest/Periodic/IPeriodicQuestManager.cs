using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Quest.Periodic
{
    public interface IPeriodicQuestManager : IUpdate
    {
        IPeriodicQuestRotation CurrentRotation { get; }

        void Initialise();
    }
}
