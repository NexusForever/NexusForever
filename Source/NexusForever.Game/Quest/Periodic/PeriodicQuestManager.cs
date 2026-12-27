using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.Game.Static.Quest;
using NexusForever.Network.World.Message.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Quest.Periodic
{
    public sealed class PeriodicQuestManager : IPeriodicQuestManager
    {
        public IPeriodicQuestRotation CurrentRotation { get; private set; }

        #region Dependency Injection

        private readonly IPeriodicQuestPoolManager periodicQuestPoolManager;
        private readonly IFactory<IPeriodicQuestRotation> periodicQuestRotationFactory;
        private readonly IPlayerManager playerManager;

        public PeriodicQuestManager(
            IPeriodicQuestPoolManager periodicQuestPoolManager,
            IFactory<IPeriodicQuestRotation> periodicQuestRotationFactory,
            IPlayerManager playerManager)
        {
            this.periodicQuestPoolManager     = periodicQuestPoolManager;
            this.periodicQuestRotationFactory = periodicQuestRotationFactory;
            this.playerManager                = playerManager;
        }

        #endregion

        public void Initialise()
        {
            periodicQuestPoolManager.Initialise();

            CurrentRotation = CreateRotation();
        }

        private IPeriodicQuestRotation CreateRotation()
        {
            DateOnly date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-10));

            IPeriodicQuestRotation rotation = periodicQuestRotationFactory.Resolve();
            rotation.Initialise(date);
            periodicQuestPoolManager.Draw(rotation);

            return rotation;
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            if (DateTime.UtcNow < CurrentRotation.GetNextReset(QuestRepeatPeriod.Daily))
                return;

            IPeriodicQuestRotation nextRotation = CreateRotation();

            var questPeriodicReset = new ServerQuestPeriodicReset
            {
                DailyRandomSeed = nextRotation.Seed,
                ResetFlags      = GetResetFlags(CurrentRotation, nextRotation)
            };

            CurrentRotation = nextRotation;

            foreach (IPlayer player in playerManager)
                if (player.InWorld)
                    player.Session.EnqueueMessageEncrypted(questPeriodicReset);
        }

        private QuestRepeatPeriodFlags GetResetFlags(IPeriodicQuestRotation previous, IPeriodicQuestRotation next)
        {
            QuestRepeatPeriodFlags flags = 0;
            if (next.GetNextReset(QuestRepeatPeriod.Daily) > previous.GetNextReset(QuestRepeatPeriod.Daily))
                flags |= QuestRepeatPeriodFlags.Daily;
            if (next.GetNextReset(QuestRepeatPeriod.Weekly) > previous.GetNextReset(QuestRepeatPeriod.Weekly))
                flags |= QuestRepeatPeriodFlags.Weekly;
            if (next.GetNextReset(QuestRepeatPeriod.Monthly) > previous.GetNextReset(QuestRepeatPeriod.Monthly))
                flags |= QuestRepeatPeriodFlags.Monthly;
            if (next.GetNextReset(QuestRepeatPeriod.Yearly) > previous.GetNextReset(QuestRepeatPeriod.Yearly))
                flags |= QuestRepeatPeriodFlags.Yearly;

            return flags;
        }
    }
}