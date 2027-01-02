using System.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Quest.Periodic;
using NexusForever.Game.Static.Achievement;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Collection;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Quest
{
    public class Quest : IQuest
    {
        [Flags]
        private enum QuestSaveMask
        {
            None   = 0x00,
            Create = 0x01,
            State  = 0x02,
            Flags  = 0x04,
            Reset  = 0x08,
            Delete = 0x10,
            Timer  = 0x20
        }

        public ushort Id => (ushort)Info.Entry.Id;
        public IQuestInfo Info { get; private set; }

        public QuestState State
        {
            get => state;
            set
            {
                QuestState oldState = state;

                state = value;
                saveMask |= QuestSaveMask.State;

                OnStateChange(oldState);
            }
        }

        private QuestState state;

        public QuestStateFlags Flags
        {
            get => flags;
            set
            {
                flags = value;
                saveMask |= QuestSaveMask.Flags;
            }
        }

        private QuestStateFlags flags;

        public uint? Timer
        {
            get => timer;
            set
            {
                timer = value;
                saveMask |= QuestSaveMask.Timer;
            }
        }

        private uint? timer;

        public DateTime? Reset
        {
            get => reset;
            set
            {
                reset = value;
                saveMask |= QuestSaveMask.Reset;
            }
        }

        private DateTime? reset;

        /// <summary>
        /// Returns if <see cref="IQuest"/> is enqueued to be saved to the database.
        /// </summary>
        public bool PendingCreate => (saveMask & QuestSaveMask.Create) != 0;

        /// <summary>
        /// Returns if <see cref="IQuest"/> is enqueued to be deleted from the database.
        /// </summary>
        public bool PendingDelete => (saveMask & QuestSaveMask.Delete) != 0;

        private QuestSaveMask saveMask;

        private IPlayer player;
        private readonly List<IQuestObjective> objectives = [];

        private UpdateTimer questTimer;

        private IScriptCollection scriptCollection;


        #region Dependency Injection

        private readonly ILogger<Quest> log;
        private readonly IScriptManager scriptManager;
        private readonly IPeriodicQuestManager periodicQuestManager;

        public Quest(
            ILogger<Quest> log,
            IScriptManager scriptManager,
            IPeriodicQuestManager periodicQuestManager)
        {
            this.log                  = log;
            this.scriptManager        = scriptManager;
            this.periodicQuestManager = periodicQuestManager;
        }

        #endregion

        /// <summary>
        /// Create a new <see cref="IQuest"/> from an existing database model.
        /// </summary>
        public void Initialise(IPlayer owner, IQuestInfo info, CharacterQuestModel model)
        {
            player = owner;
            Info   = info;
            state  = (QuestState)model.State;
            flags  = (QuestStateFlags)model.Flags;
            timer  = model.Timer;
            reset  = model.Reset;

            if (timer != null)
                questTimer = new UpdateTimer(timer.Value);

            // objectives are looked up by position, the database doesn't return them in a fixed order
            foreach (CharacterQuestObjectiveModel objectiveModel in model.QuestObjective.OrderBy(o => o.Index))
                objectives.Add(new QuestObjective(player, info, info.Objectives[objectiveModel.Index], objectiveModel));

            scriptCollection = scriptManager.InitialiseOwnedCollection<IQuest>(this);
            scriptManager.InitialiseOwnedScripts<IQuest>(scriptCollection, info.Entry.Id);
        }

        /// <summary>
        /// Create a new <see cref="IQuest"/> from supplied <see cref="IQuestInfo"/>.
        /// </summary>
        /// <remarks>
        /// The <see cref="IQuest"/> has no state until it is accepted, mentioned or ignored.
        /// </remarks>
        public void Initialise(IPlayer owner, IQuestInfo info)
        {
            player = owner;
            Info   = info;

            for (byte i = 0; i < info.Objectives.Count; i++)
                objectives.Add(new QuestObjective(player, info, info.Objectives[i], i));

            saveMask = QuestSaveMask.Create;

            scriptCollection = scriptManager.InitialiseOwnedCollection<IQuest>(this);
            scriptManager.InitialiseOwnedScripts<IQuest>(scriptCollection, info.Entry.Id);
        }

        /// <summary>
        /// Accept the <see cref="IQuest"/>, giving the <see cref="IPlayer"/> any pushed items and starting any timers.
        /// </summary>
        public void Accept()
        {
            Flags = QuestStateFlags.Tracked;
            Reset = null;
            State = QuestState.Accepted;

            if (objectives.Count == 0)
                State = QuestState.Achieved;

            InitialiseItems();
            InitialiseTimers();

            player.VisibilityUpdate();
        }

        private void InitialiseItems()
        {
            for (int i = 0; i < Info.Entry.PushedItemIds.Length; i++)
            {
                uint itemId = Info.Entry.PushedItemIds[i];
                if (itemId != 0u)
                    player.Inventory.ItemCreate(InventoryLocation.Inventory, itemId, Info.Entry.PushedItemCounts[i]);
            }

            // TODO: virtual items
        }

        private void InitialiseTimers()
        {
            if (Info.Entry.MaxTimeAllowedMS != 0u)
            {
                questTimer = new UpdateTimer(Info.Entry.MaxTimeAllowedMS / 1000d);
                Timer = (uint)(questTimer.Time * 1000d);
            }

            // TODO: objective timers
        }

        public void Dispose()
        {
            if (scriptCollection != null)
                scriptManager.Unload(scriptCollection);

            scriptCollection = null;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask != QuestSaveMask.None)
            {
                if ((saveMask & QuestSaveMask.Create) != 0)
                {
                    context.Add(new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id,
                        State   = (byte)State,
                        Flags   = (byte)Flags,
                        Timer   = Timer,
                        Reset   = Reset
                    });
                }
                else if ((saveMask & QuestSaveMask.Delete) != 0)
                {
                    var model = new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id
                    };

                    context.Entry(model).State = EntityState.Deleted;
                }
                else
                {
                    var model = new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id
                    };

                    EntityEntry<CharacterQuestModel> entity = context.Attach(model);
                    if ((saveMask & QuestSaveMask.State) != 0)
                    {
                        model.State = (byte)State;
                        entity.Property(p => p.State).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Flags) != 0)
                    {
                        model.Flags = (byte)Flags;
                        entity.Property(p => p.Flags).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Reset) != 0)
                    {
                        model.Reset = Reset;
                        entity.Property(p => p.Reset).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Timer) != 0)
                    {
                        model.Timer = Timer;
                        entity.Property(p => p.Timer).IsModified = true;
                    }
                }

                saveMask = QuestSaveMask.None;
            }

            foreach (IQuestObjective objective in objectives)
                objective.Save(context);
        }

        public void Update(double lastTick)
        {
            scriptCollection?.Invoke<IUpdate>(s => s.Update(lastTick));

            if (questTimer != null)
            {
                questTimer.Update(lastTick);
                Timer = (uint)(questTimer.Time * 1000d);

                if (questTimer.HasElapsed)
                {
                    // ran out of time to complete quest
                    State = QuestState.Botched;
                    questTimer = null;
                }
            }
        }

        /// <summary>
        /// Enqueue <see cref="IQuest"/> to be deleted from the database.
        /// </summary>
        public void EnqueueDelete(bool set)
        {
            if (set)
                saveMask |= QuestSaveMask.Delete;
            else
                saveMask &= ~QuestSaveMask.Delete;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be deleted.
        /// </summary>
        public bool CanDelete()
        {
            return Info.IsQuestMentioned != true;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be abandoned.
        /// </summary>
        public bool CanAbandon()
        {
            if (State != QuestState.Botched && Info.CannotAbandon())
                return false;

            if (State == QuestState.Achieved && Info.CannotAbandonWhenAchieved())
                return false;

            return true;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be shared with another <see cref="IPlayer"/>.
        /// </summary>
        public bool CanShare()
        {
            if (Info.Entry.QuestShareEnum == 0u)
                return false;

            return State is QuestState.Accepted or QuestState.Achieved or QuestState.Completed;
        }

        /// <summary>
        /// Returns the owner <see cref="IPlayer"/> of the <see cref="IQuest"/>.
        /// </summary>
        public IPlayer GetOwner()
        {
            return player;
        }

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied id.
        /// </summary>
        public IQuestObjective GetQuestObjective(uint id)
        {
            return objectives.SingleOrDefault(o => o.ObjectiveInfo.Id == id);
        }

        /// <summary>
        /// Return <see cref="QuestStateFlags"/> including the complete flag of each finished <see cref="IQuestObjective"/>.
        /// </summary>
        /// <remarks>
        /// The client only shows a sequential objective when the objectives before it have their complete flag.
        /// </remarks>
        public QuestStateFlags GetStateFlags()
        {
            QuestStateFlags stateFlags = flags;
            foreach (IQuestObjective objective in objectives)
                if (objective.IsComplete())
                    stateFlags |= (QuestStateFlags)((uint)QuestStateFlags.Objective0Complete << objective.Index);

            return stateFlags;
        }

        /// <summary>
        /// Returns if the <see cref="IQuestObjective"/> with the supplied id can currently be progressed.
        /// </summary>
        public bool IsObjectiveActive(uint id)
        {
            if (State != QuestState.Accepted)
                return false;

            IQuestObjective objective = GetQuestObjective(id);
            return objective != null && !objective.IsComplete() && CanUpdateObjective(objective);
        }

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied index.
        /// </summary>
        public IQuestObjective GetQuestObjectiveByIndex(byte index)
        {
            return objectives.SingleOrDefault(o => o.Index == index);
        }

        /// <summary>
        /// Complete the <see cref="IQuest"/> without rewards.
        /// </summary>
        public void CompleteQuest()
        {
            if (State != QuestState.Achieved)
                return;

            // reclaim any quest specific items
            for (int i = 0; i < Info.Entry.PushedItemIds.Length; i++)
            {
                uint itemId = Info.Entry.PushedItemIds[i];
                if (itemId != 0u)
                    player.Inventory.ItemDelete(itemId, Info.Entry.PushedItemCounts[i]);
            }

            State = QuestState.Completed;

            // mark repeatable quests for reset
            if (Info.Entry.QuestRepeatPeriodEnum != QuestRepeatPeriod.None)
                Reset = periodicQuestManager.CurrentRotation.GetNextReset(Info.Entry.QuestRepeatPeriodEnum);

            player.AchievementManager.CheckAchievements(player, AchievementType.QuestComplete, Info.Entry.Id);
        }

        /// <summary>
        /// Complete the <see cref="IQuest"/> with the specified reward.
        /// </summary>
        public void RewardQuest(ushort reward)
        {
            if (State != QuestState.Achieved)
                return;

            // Handle all Rewards that are not chosen
            foreach (Quest2RewardEntry rewardEntry in Info.Rewards.Values.Where(x => x.Flags == 0))
                RewardQuest(rewardEntry);

            // Handle any chosen rewards
            if (reward != 0)
            {
                if (!Info.Rewards.TryGetValue(reward, out Quest2RewardEntry entry))
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {Info.Entry.Id} with invalid reward!");

                // TODO: make sure reward is valid for player, some rewards are conditional

                RewardQuest(entry);
            }

            // TODO: fixed rewards

            uint experience = Info.GetRewardExperience();
            if (experience != 0u)
                player.XpManager.GrantXp(experience, ExpReason.Quest);

            uint money = Info.GetRewardMoney();
            if (money != 0u)
                player.CurrencyManager.CurrencyAddAmount(CurrencyType.Credits, money);

            CompleteQuest();
        }

        private void RewardQuest(Quest2RewardEntry entry)
        {
            switch ((QuestRewardType)entry.Quest2RewardTypeId)
            {
                case QuestRewardType.Item:
                    player.Inventory.ItemCreate(InventoryLocation.Inventory, entry.ObjectId, entry.ObjectAmount);
                    break;
                case QuestRewardType.Money:
                    player.CurrencyManager.CurrencyAddAmount((CurrencyType)entry.ObjectId, entry.ObjectAmount);
                    break;
                default:
                {
                    log.LogWarning($"Unhandled quest reward type {entry.Quest2RewardTypeId}!");
                    break;
                }
            }

            log.LogTrace($"Recieved quest reward, type: {(QuestRewardType)entry.Quest2RewardTypeId}, objectId: {entry.ObjectId}, amount: {entry.ObjectAmount}.");
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        public void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress, float weight = 1f)
        {
            UpdateObjectives(
                o => o.ObjectiveInfo.Entry.Type == (uint)type && o.ObjectiveInfo.Entry.Data == data,
                o => o.ObjectiveUpdate(progress, weight));
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        public void ObjectiveUpdate(uint id, uint progress)
        {
            UpdateObjectives(o => o.ObjectiveInfo.Id == id, o => o.ObjectiveUpdate(progress));
        }

        /// <summary>
        /// Complete the <see cref="IQuestObjective"/> with supplied ID if it can currently be progressed.
        /// </summary>
        public void ObjectiveComplete(uint id)
        {
            UpdateObjectives(o => o.ObjectiveInfo.Id == id, o => o.Complete());
        }

        /// <summary>
        /// Progress any open <see cref="IQuestObjective"/>'s to enter a zone or an area the player is in.
        /// </summary>
        public void UpdateEnteredObjectives()
        {
            if (objectives.Any(o => IsObjectiveEntered(o) && CanUpdateObjective(o)))
                UpdateObjectives(IsObjectiveEntered, o => o.ObjectiveUpdate(1u));
        }

        private bool IsObjectiveEntered(IQuestObjective objective)
        {
            // staying in the place only counts once, some objectives need it to be entered more often
            if (objective.Progress != 0u)
                return false;

            return objective.ObjectiveInfo.Type switch
            {
                QuestObjectiveType.EnterZone => player.IsInZone(objective.ObjectiveInfo.Entry.Data),
                QuestObjectiveType.EnterArea => player.TriggerVolumeBoundManager.InTriggerVolume(objective.ObjectiveInfo.Entry.Data),
                _                            => false
            };
        }

        private void UpdateObjectives(Func<IQuestObjective, bool> predicate, Action<IQuestObjective> update)
        {
            if (PendingDelete)
                return;

            if (State == QuestState.Achieved)
                return;

            bool objectiveCompleted = false;

            // Order in reverse Index so that sequential steps don't completed by the same action
            foreach (IQuestObjective objective in objectives
                .Where(predicate)
                .OrderByDescending(o => o.Index))
            {
                if (objective.IsComplete())
                    continue;

                if (!CanUpdateObjective(objective))
                    continue;

                uint oldProgress = objective.Progress;
                update(objective);

                if (objective.Progress != oldProgress)
                    SendQuestObjectiveUpdate(objective);
                if (objective.IsComplete())
                    objectiveCompleted = true;

                scriptCollection?.Invoke<IQuestScript>(s => s.OnObjectiveUpdate(objective));
            }

            player.VisibilityUpdate();

            // optional objectives can stay open, they can't be progressed any more once the quest is achieved
            if (RequiredObjectivesComplete())
                State = QuestState.Achieved;
            else if (objectiveCompleted)
            {
                // the next objective can be to enter a zone or an area the player is already in
                UpdateEnteredObjectives();
            }
        }

        private bool CanUpdateObjective(IQuestObjective objective)
        {
            if (objective.ObjectiveInfo.IsSequential())
                return objectives
                    .Take(objective.Index)
                    .All(o => o.ObjectiveInfo.IsOptional() || o.IsComplete());

            // only matters for objectives that aren't sequential as well
            if (objective.ObjectiveInfo.IsOpenWithPrevious())
                return objectives
                    .Take(objective.Index)
                    .All(o => o.IsComplete() || CanUpdateObjective(o));

            return true;
        }

        private bool RequiredObjectivesComplete()
        {
            return objectives
                .Where(o => !o.ObjectiveInfo.IsOptional())
                .All(o => o.IsComplete());
        }

        private void SendQuestObjectiveUpdate(IQuestObjective objective)
        {
            // Only update objectives if the state isn't complete. Some scripts will complete quest without objective update.
            if (State == QuestState.Completed)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerQuestObjectiveUpdate
            {
                QuestId   = Id,
                QuestObjectiveIndex     = objective.Index,
                Completed = objective.Progress
            });
        }

        /// <summary>
        /// Invoked when <see cref="QuestState"/> for <see cref="IQuest"/> is updated.
        /// </summary>
        private void OnStateChange(QuestState oldState)
        {
            player.Session.EnqueueMessageEncrypted(new ServerQuestStateChange
            {
                QuestId    = Id,
                QuestState = State
            });

            // check if this quest and state is a trigger for a new communicator message
            foreach (ICommunicatorMessage message in GlobalQuestManager.Instance.GetQuestCommunicatorQuestStateTriggers(Id, state))
                if (message.Meets(player))
                    player.QuestManager.QuestMention(message.QuestId);

            scriptCollection?.Invoke<IQuestScript>(s => s.OnQuestStateChange(State, oldState));
        }

        public IEnumerator<IQuestObjective> GetEnumerator()
        {
            return objectives.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
