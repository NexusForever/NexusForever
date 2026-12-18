namespace NexusForever.Game.Abstract.Quest.Periodic
{
    public interface IPeriodicQuestPoolManager
    {
        void Initialise();

        void Draw(IPeriodicQuestRotation rotation);
    }
}
