using Microsoft.Extensions.Logging;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.Game.Quest;
using NexusForever.Game.Reputation;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Game.Entity
{
    public class QuestManager : IQuestManager
    {
        [Flags]
        private enum GetQuestFlags
        {
            Completed = 0x01,
            Inactive  = 0x02,
            Active    = 0x04,
            All       = Completed | Inactive | Active
        }

        private IPlayer player;

        private readonly Dictionary<ushort, IQuest> completedQuests = [];
        private readonly Dictionary<ushort, IQuest> inactiveQuests = [];
        private readonly Dictionary<ushort, IQuest> activeQuests = [];

        #region Dependency Injection

        private readonly ILogger<QuestManager> log;

        private readonly IGlobalQuestManager globalQuestManager;
        private readonly IPeriodicQuestManager periodicQuestManager;
        private readonly IDisableManager disableManager;
        private readonly IPrerequisiteManager prerequisiteManager;
        private readonly IFactory<IQuest> questFactory;

        public QuestManager(
            ILogger<QuestManager> log,
            IGlobalQuestManager globalQuestManager,
            IPeriodicQuestManager periodicQuestManager,
            IDisableManager disableManager,
            IPrerequisiteManager prerequisiteManager,
            IFactory<IQuest> questFactory)
        {
            this.log                  = log;
            this.globalQuestManager   = globalQuestManager;
            this.periodicQuestManager = periodicQuestManager;
            this.disableManager       = disableManager;
            this.prerequisiteManager  = prerequisiteManager;
            this.questFactory         = questFactory;
        }

        #endregion

        /// <summary>
        /// Initialise a new <see cref="IQuestManager"/> from existing <see cref="CharacterModel"/> database model.
        /// </summary>
        public void Initialise(IPlayer owner, CharacterModel model)
        {
            if (player != null)
                throw new InvalidOperationException("QuestManager has already been initialised!");

            player = owner;

            foreach (CharacterQuestModel questModel in model.Quest)
            {
                IQuestInfo info = globalQuestManager.GetQuestInfo(questModel.QuestId);
                if (info == null)
                {
                    log.LogError($"Player {player.CharacterId} has an invalid quest {questModel.QuestId}!");
                    continue;
                }

                IQuest quest = questFactory.Resolve();
                quest.Initialise(player, info, questModel);

                switch (quest.State)
                {
                    case QuestState.Completed:
                        completedQuests.Add(quest.Id, quest);
                        break;
                    case QuestState.Botched:
                    case QuestState.Ignored:
                    case QuestState.Mentioned:
                        inactiveQuests.Add(quest.Id, quest);
                        break;
                    case QuestState.Accepted:
                    case QuestState.Achieved:
                        activeQuests.Add(quest.Id, quest);
                        break;
                }
            }
        }

        public void Dispose()
        {
            foreach (IQuest quest in completedQuests.Values
                .Concat(inactiveQuests.Values)
                .Concat(activeQuests.Values))
                quest.Dispose();
        }

        public void Save(CharacterContext context)
        {
            foreach (IQuest quest in completedQuests.Values)
                quest.Save(context);

            foreach (IQuest quest in inactiveQuests.Values.ToList())
            {
                if (quest.PendingDelete)
                    inactiveQuests.Remove(quest.Id);

                quest.Save(context);
            }

            foreach (IQuest quest in activeQuests.Values.ToList())
            {
                if (quest.PendingDelete)
                    activeQuests.Remove(quest.Id);

                quest.Save(context);
            }
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            var botchedQuests = new List<IQuest>();
            foreach (IQuest quest in activeQuests.Values)
            {
                quest.Update(lastTick);
                if (quest.State == QuestState.Botched)
                    botchedQuests.Add(quest);
            }

            foreach (IQuest quest in botchedQuests)
            {
                activeQuests.Remove(quest.Id);
                inactiveQuests.Add(quest.Id, quest);

                log.LogTrace($"Failed to complete quest {quest.Id} before the timer expired!");
            }
        }

        public void SendInitialPackets()
        {
            DateTime now = DateTime.UtcNow;
            player.Session.EnqueueMessageEncrypted(new ServerQuestInit
            {
                DailyRandomSeed = periodicQuestManager.CurrentRotation.Seed,
                Completed = completedQuests.Values
                    .Select(q => new ServerQuestInit.QuestComplete
                    {
                        QuestId        = q.Id,
                        CompletedToday = now < q.Reset
                    }).ToList(),
                Inactive = inactiveQuests.Values
                    .Select(q => new ServerQuestInit.QuestInactive
                    {
                        QuestId = q.Id,
                        State   = q.State
                    }).ToList(),
                Active = activeQuests.Values
                    .Select(q => new ServerQuestInit.QuestActive
                    {
                        QuestId    = q.Id,
                        State      = q.State,
                        Flags      = q.GetStateFlags(),
                        QuestTimeElapsed      = q.Timer ?? 0u,
                        Objectives = q.Select(o => new ServerQuestInit.QuestActive.Objective
                        {
                            Progress = o.Progress,
                            TimeElapsed    = 0u
                        }).ToList()
                    }).ToList()
            });
        }

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public IQuest GetActiveQuest<T>(T questId) where T : Enum
        {
            return GetActiveQuest(questId.As<T, ushort>());
        }

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public IQuest GetActiveQuest(ushort questId)
        {
            return GetQuest(questId, GetQuestFlags.Active);
        }

        /// <summary>
        /// Returns a collection of all active quests.
        /// </summary>
        public IEnumerable<IQuest> GetActiveQuests()
        {
            return activeQuests.Values;
        }

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        public QuestState? GetQuestState<T>(T questId) where T : Enum
        {
            return GetQuestState(questId.As<T, ushort>());
        }

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        public QuestState? GetQuestState(ushort questId)
        {
            return GetQuest(questId)?.State;
        }

        /// <summary>
        /// Returns if the objective at the supplied index of an active quest is open but not complete.
        /// </summary>
        public bool IsObjectiveOpen(ushort questId, uint index)
        {
            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            IQuestObjective objective = GetObjective(quest, index);
            return objective != null && quest.IsObjectiveOpen(objective);
        }

        /// <summary>
        /// Returns if the objective at the supplied index is complete, this includes any objective of a completed quest.
        /// </summary>
        public bool IsObjectiveComplete(ushort questId, uint index)
        {
            IQuest quest = GetQuest(questId);
            IQuestObjective objective = GetObjective(quest, index);
            if (objective == null)
                return false;

            return quest.State == QuestState.Completed
                || quest.State is QuestState.Accepted or QuestState.Achieved && objective.IsComplete();
        }

        /// <summary>
        /// Return the progress of the objective at the supplied index as it is shown to the player.
        /// </summary>
        /// <remarks>
        /// This is the needed amount for any objective of a completed quest and 0 for a quest which isn't active.
        /// </remarks>
        public uint GetObjectiveProgress(ushort questId, uint index)
        {
            IQuest quest = GetQuest(questId);
            IQuestObjective objective = GetObjective(quest, index);
            if (objective == null)
                return 0u;

            return quest.State switch
            {
                QuestState.Completed                       => objective.GetDisplayMaxProgress(),
                QuestState.Accepted or QuestState.Achieved => objective.GetDisplayProgress(),
                _                                          => 0u
            };
        }

        /// <summary>
        /// Returns if the bit at the supplied checklist index is set for the checklist objective at the supplied index of an active quest.
        /// </summary>
        public bool IsObjectiveChecked(ushort questId, uint index, byte checklistIndex)
        {
            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            return GetObjective(quest, index)?.IsChecked(checklistIndex) ?? false;
        }

        private static IQuestObjective GetObjective(IQuest quest, uint index)
        {
            return quest?.SingleOrDefault(o => o.Index == index);
        }

        private IQuest GetQuest(ushort questId, GetQuestFlags flags = GetQuestFlags.All)
        {
            if ((flags & GetQuestFlags.Active) != 0
                && activeQuests.TryGetValue(questId, out IQuest quest))
                return quest;

            if ((flags & GetQuestFlags.Inactive) != 0
                && inactiveQuests.TryGetValue(questId, out quest))
                return quest;

            if ((flags & GetQuestFlags.Completed) != 0
                && completedQuests.TryGetValue(questId, out quest))
                return quest;

            return null;
        }

        /// <summary>
        /// Mention a quest from supplied quest id, skipping any prerequisites checks.
        /// </summary>
        public void QuestMention(ushort questId)
        {
            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (disableManager.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to add quest {questId} because it is disabled.");
                return;
            }

            if (GetQuest(questId) != null)
                return;

            QuestMention(info);
        }

        /// <summary>
        /// Mention a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        public void QuestMention(IQuestInfo info)
        {
            IQuest quest = GetQuest((ushort)info.Entry.Id);
            if (quest == null)
            {
                quest = questFactory.Resolve();
                quest.Initialise(player, info);
            }
            else
                QuestReset(quest);

            quest.State = QuestState.Mentioned;
            inactiveQuests.Add((ushort)info.Entry.Id, quest);

            log.LogTrace($"Mentioned new quest {info.Entry.Id}.");
        }

        /// <summary>
        /// Add a quest from supplied id, optionally supplying <see cref="IItem"/> which was used to start the quest.
        /// </summary>
        public void QuestAdd(ushort questId, IItem item)
        {
            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (disableManager.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to add quest {questId} because it is disabled.");
                return;
            }

            IQuest quest = GetQuest(questId);
            QuestAdd(info, quest, item);
        }

        private void QuestAdd(IQuestInfo info, IQuest quest, IItem item)
        {
            if (quest?.State is QuestState.Accepted or QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which is already in progress!");

            // if quest has already been completed make sure it's repeatable and the reset period has elapsed
            if (quest?.State == QuestState.Completed)
            {
                if (!info.IsRepeatable())
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which they have already completed!");

                DateTime? resetTime = GetQuest((ushort)info.Entry.Id, GetQuestFlags.Completed).Reset;
                if (DateTime.UtcNow < resetTime)
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which hasn't reset yet!");
            }

            ValidatePeriodicQuest(info);

            // the client can offer a quest from a communicator message without the server knowing about it
            // only a quest without any message is certain to be unknown to the player
            if (quest == null && info.IsCommunicatorOnly() && !info.IsQuestMentioned)
                throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which hasn't been offered to them!");

            if (item != null)
            {
                if (info.Entry.Id != item.Info.Entry.Quest2IdActivation)
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} from invalid item {item.Info.Entry.Id}!");

                // TODO: consume charge
            }
            else
            {
                // make sure the player is in range of a quest giver or they are eligible for a communicator message that starts the quest
                if (!globalQuestManager.GetQuestGivers((ushort)info.Entry.Id)
                        .Any(c => player.GetVisibleCreature<WorldEntity>(c).Any())
                    && !IsOfferedByCommunicator(info))
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} without quest giver!");
            }

            // server doesn't send an error message for prerequisites since the client does the exact same checks
            // it's assumed that a player could never get here without cheating in some way
            if (!MeetsPrerequisites(info))
                throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} without meeting the prerequisites!");

            QuestAdd(info);
        }

        private bool IsOfferedByCommunicator(IQuestInfo info)
        {
            return info.CanBeCalledBack()
                && globalQuestManager.GetQuestCommunicatorMessages((ushort)info.Entry.Id).Any(m => m.Meets(player));
        }

        private void ValidatePeriodicQuest(IQuestInfo info)
        {
            if (info.Entry.QuestRepeatPeriodEnum == QuestRepeatPeriod.None)
                return;

            PeriodicQuestGroupEntry entry = info.PeriodicQuestGroupEntry;
            if (entry == null || entry.ContractTypeEnum != 0)
                return;

            IPeriodicQuestRotationGroup group = periodicQuestManager.CurrentRotation.GetGroup(entry.Id);
            if (group == null || !group.IsValidQuest(info))
                throw new QuestException($"Quest {info.Entry.Id} is not in the current periodic offer.");

            if (entry.MaxPeriodicQuestsAllowed >= group.Count)
                return;

            DateTime now = DateTime.UtcNow;

            uint count = 0;
            foreach (uint questId in group.GetOffers())
            {
                IQuest quest = GetQuest((ushort)questId);
                if (quest?.State is QuestState.Accepted or QuestState.Achieved
                    || quest?.State == QuestState.Completed && now < quest.Reset)
                    count++;
            }

            if (count >= entry.MaxPeriodicQuestsAllowed)
                throw new QuestException($"Player {player.CharacterId} has reached the limit for periodic quest group {group.Id}.");
        }

        private bool MeetsPrerequisites(IQuestInfo info)
        {
            if (info.Entry.QuestPlayerFactionEnum == 0u && player.Faction1 != Faction.Exile)
                return false;
            if (info.Entry.QuestPlayerFactionEnum == 1u && player.Faction1 != Faction.Dominion)
                return false;
            if (info.Entry.PrerequisiteRace != 0u && player.Race != (Race)info.Entry.PrerequisiteRace)
                return false;
            if (info.Entry.PrerequisiteClass != 0u && player.Class != (Class)info.Entry.PrerequisiteClass)
                return false;
            if (info.Entry.SubMissionPathType < (uint)Path.None && player.Path != (Path)info.Entry.SubMissionPathType)
                return false;

            var flags = (QuestPrerequisiteFlags)info.Entry.PrerequisiteFlags;

            bool meetsLevel  = player.Level >= info.Entry.PrerequisiteLevel;
            bool meetsQuests = MeetsPrerequisiteQuests(info, flags);
            if (!((flags & QuestPrerequisiteFlags.LevelOrQuests) != 0 ? meetsLevel || meetsQuests : meetsLevel && meetsQuests))
                return false;

            if (IsClosedByExclusionQuests(info, flags))
                return false;
            if (!MeetsPrerequisiteReputation(info))
                return false;
            if (info.Entry.PrerequisiteItem != 0u && !HasPrerequisiteItem(info.Entry.PrerequisiteItem))
                return false;

            if (info.Entry.PrerequisiteId != 0u && !prerequisiteManager.Meets(player, info.Entry.PrerequisiteId))
                return false;

            if (!info.IsContract())
            {
                GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(655);
                // client also hard codes 40 if entry doesn't exist
                if (activeQuests.Values.Count(q => !q.Info.IsContract()) >= (entry?.Dataint0 ?? 40u))
                    return false;
            }
            else
            {
                // TODO: contracts use reward property for max slots, RewardProperty.ActiveContractSlots
            }

            return true;
        }

        private bool MeetsPrerequisiteQuests(IQuestInfo info, QuestPrerequisiteFlags flags)
        {
            if (info.PrerequisiteQuests.IsEmpty)
                return true;

            return (flags & QuestPrerequisiteFlags.AnyQuest) != 0
                ? info.PrerequisiteQuests.Any(IsPrerequisiteQuestCompleted)
                : info.PrerequisiteQuests.All(IsPrerequisiteQuestCompleted);
        }

        private bool IsClosedByExclusionQuests(IQuestInfo info, QuestPrerequisiteFlags flags)
        {
            List<uint> questIds = info.Entry.ExclusionQuests.Where(q => q != 0u).ToList();
            if (questIds.Count == 0)
                return false;

            return (flags & QuestPrerequisiteFlags.AllExclusionQuests) != 0
                ? questIds.All(IsQuestTaken)
                : questIds.Any(IsQuestTaken);
        }

        private bool IsQuestTaken(uint questId)
        {
            return GetQuestState((ushort)questId) is QuestState.Accepted or QuestState.Achieved or QuestState.Completed;
        }

        private bool MeetsPrerequisiteReputation(IQuestInfo info)
        {
            for (int i = 0; i < info.Entry.PrerequisiteFactionIds.Length; i++)
            {
                uint factionId = info.Entry.PrerequisiteFactionIds[i];
                if (factionId == 0u)
                    continue;

                // a faction the player has no reputation with is neutral
                float amount = player.ReputationManager.GetReputation((Faction)factionId)?.Amount ?? 0f;
                uint level   = (uint)FactionNode.GetFactionLevel(amount);

                uint prerequisiteLevel = info.Entry.PrerequisiteFactionLevels[i];
                if (info.Entry.PrerequisiteFactionLevelIsMaximum[i] ? level > prerequisiteLevel : level < prerequisiteLevel)
                    return false;
            }

            return true;
        }

        private bool HasPrerequisiteItem(uint itemId)
        {
            return player.Inventory
                .Where(b => b.Location is InventoryLocation.Inventory or InventoryLocation.Equipped)
                .Any(b => b.Any(i => i.Id == itemId));
        }

        private bool IsPrerequisiteQuestCompleted(Quest2Entry entry)
        {
            // prerequisite quest doesn't exist
            if (entry == null)
                return false;

            return GetQuestState((ushort)entry.Id) == QuestState.Completed;
        }

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        public void QuestAdd<T>(T questId) where T : Enum
        {
            QuestAdd(questId.As<T, ushort>());
        }

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        public void QuestAdd(ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            QuestAdd(info);
        }

        /// <summary>
        /// Add a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        public void QuestAdd(IQuestInfo info)
        {
            // make sure player has room for all pushed items
            if (player.Inventory.GetInventorySlotsRemaining(InventoryLocation.Inventory)
                < info.Entry.PushedItemIds.Count(i => i != 0u))
            {
                player.SendGenericError(GenericError.ItemInventoryFull);
                return;
            }

            IQuest quest = GetQuest((ushort)info.Entry.Id);
            if (quest == null)
            {
                quest = questFactory.Resolve();
                quest.Initialise(player, info);
            }
            else
                QuestReset(quest);

            quest.Accept();
            activeQuests.Add((ushort)info.Entry.Id, quest);

            log.LogTrace($"Accepted new quest {info.Entry.Id}.");
        }

        private void QuestReset(IQuest quest)
        {
            // remove existing quest from its current home before
            switch (quest.State)
            {
                case QuestState.Abandoned:
                    // a failed quest is inactive when it is abandoned
                    activeQuests.Remove(quest.Id);
                    inactiveQuests.Remove(quest.Id);
                    break;
                case QuestState.Completed:
                    completedQuests.Remove(quest.Id);
                    break;
                case QuestState.Botched:
                case QuestState.Ignored:
                case QuestState.Mentioned:
                    inactiveQuests.Remove(quest.Id);
                    break;
            }

            if (quest.PendingDelete)
                quest.EnqueueDelete(false);

            // reset previous objective progress
            foreach (IQuestObjective objective in quest)
                objective.Progress = 0u;
        }

        /// <summary>
        /// Retry an inactive quest id that was previously failed.
        /// </summary>
        public void QuestRetry(ushort questId)
        {
            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Inactive);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to restart quest {questId} which they don't have!");

            if (quest.State != QuestState.Botched)
                throw new QuestException($"Player {player.CharacterId} tried to restart quest {questId} which hasn't been failed!");

            QuestAdd(info, quest, null);
        }

        /// <summary>
        /// Abandon an active quest.
        /// </summary>
        public void QuestAbandon(ushort questId)
        {
            if (globalQuestManager.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Active | GetQuestFlags.Inactive);
            if (quest == null || quest.PendingDelete)
                throw new QuestException($"Player {player.CharacterId} tried to abandon quest {questId} which they don't have!");

            if (!quest.CanAbandon())
                throw new QuestException($"Player {player.CharacterId} tried to abandon quest {questId} which can't be abandoned!");

            // don't delete quests that have been mentioned, they may not be able to be re-collected.
            if (!quest.PendingCreate && quest.CanDelete())
                quest.EnqueueDelete(true);
            else
            {
                switch (quest.State)
                {
                    case QuestState.Accepted:
                    case QuestState.Achieved:
                        activeQuests.Remove(questId);
                        break;
                    case QuestState.Botched:
                        inactiveQuests.Remove(quest.Id);
                        break;
                }
            }

            foreach (IQuestObjective objective in quest)
                objective.Progress = 0u;

            if (quest.Info.IsQuestMentioned)
            {
                quest.State = QuestState.Mentioned;
                inactiveQuests.Add(quest.Id, quest);
            }
            else
                quest.State = QuestState.Abandoned;

            log.LogTrace($"Abandoned quest {questId}.");
        }

        /// <summary>
        /// Complete all <see cref="IQuestObjective"/>'s for supplied active quest id.
        /// </summary>
        public void QuestAchieve(ushort questId)
        {
            if (globalQuestManager.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null || quest.PendingDelete)
                throw new QuestException($"Player {player.CharacterId} tried to achieve quest {questId} which they don't have!");

            if (quest.State != QuestState.Accepted)
                throw new QuestException($"Player {player.CharacterId} tried to achieve quest {questId} with invalid state!");

            foreach (IQuestObjectiveInfo info in quest.Info.Objectives)
                quest.ObjectiveComplete(info.Id);
        }

        /// <summary>
        /// Complete single <see cref="IQuestObjective"/> for supplied active quest id.
        /// </summary>
        public void QuestAchieveObjective(ushort questId, byte index)
        {
            if (globalQuestManager.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null || quest.PendingDelete)
                throw new QuestException();

            if (quest.State != QuestState.Accepted)
                throw new QuestException();

            IQuestObjective objective = quest.SingleOrDefault(o => o.Index == index);
            if (objective == null)
                throw new QuestException();

            quest.ObjectiveComplete(objective.ObjectiveInfo.Id);
        }

        /// <summary>
        /// Complete an achieved quest supplying an optional reward and whether the quest was completed from the communicator.
        /// </summary>
        public void QuestComplete(ushort questId, ushort reward, bool communicator)
        {
            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (disableManager.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to complete quest {questId} because it is disabled.");
                return;
            }

            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
            {
                if (!info.IsAutoComplete())
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} which they don't have!");

                QuestAdd(questId, null);
                quest = GetQuest(questId, GetQuestFlags.Active);

                // the player has already been informed why the quest couldn't be added
                if (quest == null)
                    return;

                quest.State = QuestState.Achieved;
            }

            if (quest.State != QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} which wasn't complete!");

            if (communicator)
            {
                // TODO: check if this is complete, client seems to also refer to contact info
                // for more see QuestTracker:HelperShowQuestCallbackBtn in LUA which contains the logic to show the complete button in the quest tracker
                if (!quest.Info.IsCommunicatorReceived())
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} without communicator message!");
            }
            else
            {
                if (!globalQuestManager.GetQuestReceivers(questId).Any(c => player.GetVisibleCreature<WorldEntity>(c).Any()))
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} without any quest receiver!");
            }

            quest.RewardQuest(reward);

            activeQuests.Remove(questId);
            completedQuests.Add(questId, quest);
        }

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public void QuestComplete<T>(T questId) where T : Enum
        {
            QuestComplete(questId.As<T, ushort>());
        }

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public void QuestComplete(ushort questId)
        {
            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
                return;

            quest.CompleteQuest();

            activeQuests.Remove(questId);
            completedQuests.Add(questId, quest);
        }

        /// <summary>
        /// Ignore or acknowledge a quest which is offered to the player.
        /// </summary>
        public void QuestIgnore(ushort questId, bool ignored)
        {
            IQuestInfo questInfo = globalQuestManager.GetQuestInfo(questId);
            if (questInfo == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null)
            {
                // the client can offer a quest from a communicator message before the server has mentioned it
                if (!IsOfferedByCommunicator(questInfo))
                    throw new QuestException($"Player {player.CharacterId} tried to ignore quest {questId} which isn't offered to them!");

                quest = questFactory.Resolve();
                quest.Initialise(player, questInfo);
                inactiveQuests.Add(questId, quest);
            }
            else if (quest.State is not (QuestState.Mentioned or QuestState.Ignored))
                throw new QuestException($"Player {player.CharacterId} tried to ignore quest {questId} with invalid state!");

            quest.State = ignored ? QuestState.Ignored : QuestState.Mentioned;
        }

        /// <summary>
        /// Track or hide an active quest.
        /// </summary>
        public void QuestTrack(ushort questId, bool tracked)
        {
            if (globalQuestManager.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to track quest {questId} which they don't have!");

            if (quest.State != QuestState.Accepted && quest.State != QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to track quest {questId} with invalid state!");

            if (tracked)
                quest.Flags |= QuestStateFlags.Tracked;
            else
                quest.Flags &= ~QuestStateFlags.Tracked;

            log.LogTrace($"Updated tracked state of quest {questId} to {tracked}.");
        }

        /// <summary>
        /// Share supplied quest with another <see cref="IPlayer"/>.
        /// </summary>
        public void QuestShare(ushort questId)
        {
            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} which they don't have!");

            if (!quest.CanShare())
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} which can't be shared!");

            if (player.TargetGuid == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} without a target!");

            IPlayer recipient = player.GetVisible<IPlayer>(player.TargetGuid.Value);
            if (recipient == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} to an invalid player!");

            // TODO

            log.LogTrace($"Shared quest {questId} with player {recipient.Name}.");
        }

        /// <summary>
        /// Accept or deny a shared quest from another <see cref="IPlayer"/>.
        /// </summary>
        public void QuestShareResult(ushort questId, bool result)
        {
            // TODO
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        public void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress, float weight = 1f)
        {
            // it is possible for an objective update to achieve a quest which has auto complete
            // this may start a new quest right away
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdate(type, data, progress, weight);
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        public void ObjectiveUpdate(uint id, uint progress)
        {
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdate(id, progress);
        }
    }
}
