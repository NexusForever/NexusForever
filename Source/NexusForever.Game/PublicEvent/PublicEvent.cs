using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Static.Matching;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.Session;
using NexusForever.Network.World.Message.Model.PublicEvent;
using NexusForever.Script;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Collection;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.PublicEvent
{
    public class PublicEvent : IPublicEvent
    {
        public Guid Guid { get; } = Guid.NewGuid();
        public uint Id => template.Entry.Id;
        public PublicEventType Type => template.Entry.PublicEventTypeEnum;
        public bool IsFinalised { get; private set; }
        public bool HasFinished { get; private set; }
        public uint Phase { get; private set; }
        public bool IsBusy { get; set; }

        /// <summary>
        /// Map the <see cref="IPublicEvent"/> is on.
        /// </summary>
        public IBaseMap Map { get; private set; }
        
        private IPublicEventManager publicEventManager;
        private IPublicEventTemplate template;

        private IScriptCollection scriptCollection;

        private readonly Dictionary<Static.PublicEvent.PublicEventTeam, IPublicEventTeam> teams = [];
        private readonly Dictionary<Identity, IPublicEventTeam> memberTeams = [];

        private double elapsedTimer;
        private UpdateTimer liveStatsTimer;
        private UpdateTimer finishTimer;

        #region Dependency Injection

        private readonly ILogger<PublicEvent> log;

        private readonly IScriptManager scriptManager;
        private readonly IFactory<IPublicEventTeam> teamFactory;
        private readonly IPublicEventEntityFactory entityFactory;

        public PublicEvent(
            ILogger<PublicEvent> log,
            IScriptManager scriptManager,
            IFactory<IPublicEventTeam> teamFactory,
            IPublicEventEntityFactory entityFactory)
        {
            this.log           = log;
            this.scriptManager = scriptManager;
            this.teamFactory   = teamFactory;
            this.entityFactory = entityFactory;
        }

        #endregion

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            if (HasFinished)
                return;

            if (liveStatsTimer != null)
            {
                liveStatsTimer.Update(lastTick);
                if (liveStatsTimer.HasElapsed)
                {
                    SendServerPublicEventStatsUpdate();
                    liveStatsTimer.Reset();
                }
            }

            if (IsBusy)
                return;

            elapsedTimer += lastTick;

            foreach (IPublicEventTeam publicEventTeam in teams.Values)
                publicEventTeam.Update(lastTick);

            InvokeScriptCollection<IUpdate>(s => s.Update(lastTick));

            if (finishTimer != null)
            {
                finishTimer.Update(lastTick);
                if (finishTimer.HasElapsed)
                {
                    Finish(null);
                    finishTimer = null;
                }
            }
        }

        private void SendServerPublicEventStatsUpdate()
        {
            var publicEventStatsUpdate = new ServerPublicEventStatsUpdate
            {
                PublicEventId = Id,
                TeamStats     = teams.Values
                    .Select(t => t.BuildTeamStats())
                    .ToList(),
                ParticipantStats = teams.Values
                    .SelectMany(t => t.BuildParticipantStats())
                    .ToList()
            };

            Broadcast(publicEventStatsUpdate);
        }

        /// <summary>
        /// Initialise the <see cref="PublicEvent"/> with the supplied <see cref="IPublicEventManager"/>, <see cref="IPublicEventTemplate"/> and <see cref="IBaseMap"/>.
        /// </summary>
        public void Initialise(IPublicEventManager publicEventManager, IPublicEventTemplate template, IBaseMap map)
        {
            if (this.publicEventManager != null)
                throw new InvalidOperationException();

            this.publicEventManager = publicEventManager;
            this.template           = template;

            Map = map;

            foreach (PublicEventTeamEntry entry in template.Teams)
            {
                IPublicEventTeam team = teamFactory.Resolve();
                team.Initialise(this, template, entry);
                teams.Add(entry.Id, team);
            }

            entityFactory.Initialise(this);

            scriptCollection = scriptManager.InitialiseOwnedCollection<IPublicEvent>(this);
            scriptManager.InitialiseOwnedScripts<IPublicEvent>(scriptCollection, Id);

            if (template.HasLiveStats())
                liveStatsTimer = new(TimeSpan.FromSeconds(5));

            log.LogTrace($"Public event {Guid} has been initialised.");
        }

        /// <summary>
        /// Set the length of the <see cref="IPublicEvent"/>.
        /// </summary>
        /// <remarks>
        /// The event will be automatically finished once the length has been exceeded.
        /// </remarks>
        /// <param name="length">Event length.</param>
        public void SetLength(TimeSpan length)
        {
            if (finishTimer != null)
                throw new InvalidOperationException("Public event length has already been set.");

            finishTimer = new UpdateTimer(length);
        }

        /// <summary>
        /// Return a collection of all <see cref="IPublicEventTeam"/>'s participating in the <see cref="IPublicEvent"/>.
        /// </summary>
        public IEnumerable<IPublicEventTeam> GetTeams()
        {
            return teams.Values;
        }

        /*public void SetBusy(bool busy)
        {
            IsBusy = busy;
        }*/

        /// <summary>
        /// Set the current phase of the <see cref="IPublicEvent"/>.
        /// </summary>
        /// <remarks>
        /// This will spawn any entities that are part of the phase.
        /// </remarks>
        public void SetPhase<T>(T phase) where T : Enum
        {
            SetPhase(phase.As<T, uint>());
        }

        /// <summary>
        /// Set the current phase of the <see cref="IPublicEvent"/>.
        /// </summary>
        /// <remarks>
        /// This will spawn any entities that are part of the phase.
        /// </remarks>
        public void SetPhase(uint phase)
        {
            Phase = phase;

            if (Map != null)
                entityFactory.SpawnEntities(phase);

            InvokeScriptCollection<IPublicEventScript>(e => e.OnPublicEventPhase(Phase));

            log.LogTrace($"Public event {Guid} has entered phase {Phase}.");
        }

        /// <summary>
        /// Add <see cref="IPlayer"/> to the <see cref="IPublicEvent"/> on <see cref="Static.PublicEvent.PublicEventTeam"/>.
        /// </summary>
        public void JoinEvent(IPlayer player, Static.PublicEvent.PublicEventTeam team)
        {
            /*if (player.Level < template.Entry.MinPlayerLevel)
                return;*/

            if (!teams.TryGetValue(team, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.JoinTeam(player);
            memberTeams.Add(player.Identity, publicEventTeam);

            publicEventManager.AddEvent(player.Identity, this);

            SendServerPublicEventStart(player, publicEventTeam);

            if (template.HasLiveStats())
                SendServerPublicEventStatsUpdate();

            if (Type == PublicEventType.LiveEvent)
                SendServerPublicEventTriggerUiUpdates(player, true);

            InvokeScriptCollection<IPublicEventScript>(s => s.OnMemberJoin(player));

            log.LogTrace($"Character {player.CharacterId} has joined public event {Guid} on team {team}.");
        }

        private void SendServerPublicEventStart(IPlayer player, IPublicEventTeam publicEventTeam)
        {
            IEnumerable<IPublicEventObjective> objectives = publicEventTeam.GetObjectives();

            // some objectives are shown to all teams, a good example is the Walatiki mask objectives for blue and red teams
            foreach (IPublicEventTeam otherPublicEventTeam in teams.Values.Where(t => t.Team != publicEventTeam.Team))
                objectives = objectives.Concat(otherPublicEventTeam.GetOtherObjectives());

            player.Session.EnqueueMessageEncrypted(new ServerPublicEventStart
            {
                PublicEventId     = Id,
                PublicEventTeamId = publicEventTeam.Team,
                Objectives        = objectives
                    .Select(o => o.Build())
                    .ToList(),
                Busy = IsBusy
            });
        }

        private void SendServerPublicEventTriggerUiUpdates(IPlayer player, bool start)
        {
            player.Session.EnqueueMessageEncrypted(new ServerPublicEventTriggerUiUpdates
            {
                EventId = Id,
                Start   = start
            });
        }

        /// <summary>
        /// Remove <see cref="IPlayer"/> from the <see cref="IPublicEvent"/> with the supplied reason.
        /// </summary>
        public void LeaveEvent(IPlayer player, PublicEventRemoveReason reason)
        {
            if (!memberTeams.TryGetValue(player.Identity, out IPublicEventTeam publicEventTeam))
                return;

            InvokeScriptCollection<IPublicEventScript>(s => s.OnMemberLeave(player));

            publicEventTeam.LeaveTeam(player.Identity);
            memberTeams.Remove(player.Identity);

            publicEventManager.RemoveEvent(player.Identity, this);

            SendServerPublicEventLeave(player.Session, reason);

            if (Type == PublicEventType.LiveEvent)
                SendServerPublicEventTriggerUiUpdates(player, false);

            log.LogTrace($"Character {player.CharacterId} left public event {Guid} with reason {reason}.");

            if (template.FinishOnLeave() && IsLastPlayer())
            {
                log.LogTrace("Early finish of pubic event {Guid} due to no players.", Guid);
                Finish(null);
            }
        }

        private bool IsLastPlayer()
        {
            return teams.Values.All(t => !t.GetMembers().Any());
        }

        private void SendServerPublicEventLeave(IGameSession session, PublicEventRemoveReason reason)
        {
            session.EnqueueMessageEncrypted(new ServerPublicEventLeave
            {
                PublicEventId = Id,
                Reason        = reason
            });
        }

        /// <summary>
        /// Invoked when the <see cref="IPvpMatch"/> changes <see cref="PvpGameState"/> for the map the public event is part of.
        /// </summary>
        public void OnPvpMatchState(PvpGameState state)
        {
            InvokeScriptCollection<IPublicEventScript>(e => e.OnMatchState(state));
        }

        /// <summary>
        /// Update any objective for the team the <see cref="IPlayer"/> is on that meets the supplied type, objectId and count.
        /// </summary>
        public void UpdateObjective(IPlayer player, PublicEventObjectiveType type, uint objectId, int count)
        {
            if (!memberTeams.TryGetValue(player.Identity, out IPublicEventTeam publicEventTeam))
                return;

            UpdateObjective(publicEventTeam, type, objectId, count);
        }

        /// <summary>
        /// Update any objective for any team that meets the supplied <see cref="PublicEventObjectiveType"/>, objectId and count.
        /// </summary>
        public void UpdateObjective(PublicEventObjectiveType type, uint objectId, int count)
        {
            foreach (IPublicEventTeam publicEventTeam in teams.Values)
                UpdateObjective(publicEventTeam, type, objectId, count);
        }

        private void UpdateObjective(IPublicEventTeam publicEventTeam, PublicEventObjectiveType type, uint objectId, int count)
        {
            publicEventTeam.UpdateObjective(type, objectId, count);
            if (publicEventTeam.IsFinialised)
                Finish(publicEventTeam.Team);
        }

        /// <summary>
        /// Update a specific objective with the supplied objectiveId and count.
        /// </summary>
        public void UpdateObjective<T>(T objectiveId, int count) where T : Enum
        {
            UpdateObjective(objectiveId.As<T, uint>(), count);
        }

        /// <summary>
        /// Update a specific objective with the supplied objectiveId and count.
        /// </summary>
        public void UpdateObjective(uint objectiveId, int count)
        {
            if (!template.Objectives.TryGetValue(objectiveId, out PublicEventObjectiveEntry entry))
                return;

            if (!teams.TryGetValue(entry.PublicEventTeamId, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.UpdateObjective(entry.Id, count);
        }

        /// <summary>
        /// Set the dynamic max of a specific active objective, for example when participants join or leave.
        /// </summary>
        public void SetObjectiveDynamicMax<T>(T objectiveId, uint max) where T : Enum
        {
            SetObjectiveDynamicMax(objectiveId.As<T, uint>(), max);
        }

        /// <summary>
        /// Set the dynamic max of a specific active objective, for example when participants join or leave.
        /// </summary>
        public void SetObjectiveDynamicMax(uint objectiveId, uint max)
        {
            if (!template.Objectives.TryGetValue(objectiveId, out PublicEventObjectiveEntry entry))
                return;

            if (!teams.TryGetValue(entry.PublicEventTeamId, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.SetObjectiveDynamicMax(entry.Id, max);
        }

        /// <summary>
        /// Activate objective with the supplied objectiveId and max count.
        /// </summary>
        /// <remarks>
        /// Max value is used for dynamic objectives where the max count can change during the event.
        /// </remarks>
        public void ActivateObjective<T>(T objectiveId, uint max = 0u) where T : Enum
        {
            ActivateObjective(objectiveId.As<T, uint>(), max);
        }

        /// <summary>
        /// Activate objective with the supplied objectiveId and max count.
        /// </summary>
        /// <remarks>
        /// Max value is used for dynamic objectives where the max count can change during the event.
        /// </remarks>
        public void ActivateObjective(uint objectiveId, uint max = 0u)
        {
            if (!template.Objectives.TryGetValue(objectiveId, out PublicEventObjectiveEntry entry))
                return;

            if (!teams.TryGetValue(entry.PublicEventTeamId, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.ActivateObjective(entry.Id, max);
        }

        /// <summary>
        /// Reset objective with supplied objectiveId.
        /// </summary>
        public void ResetObjective<T>(T objectiveId) where T : Enum
        {
            ResetObjective(objectiveId.As<T, uint>());
        }

        /// <summary>
        /// Reset objective with supplied objectiveId.
        /// </summary>
        public void ResetObjective(uint objectiveId)
        {
            if (!template.Objectives.TryGetValue(objectiveId, out PublicEventObjectiveEntry entry))
                return;

            if (!teams.TryGetValue(entry.PublicEventTeamId, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.ResetObjective(objectiveId);
        }

        /// <summary>
        /// Update stat for the <see cref="IPlayer"/> with the supplied <see cref="PublicEventStat"/> and value.
        /// </summary>
        public void UpdateStat(IPlayer player, PublicEventStat stat, uint value)
        {
            if (!memberTeams.TryGetValue(player.Identity, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.UpdateStat(player.Identity, stat, value);
        }

        /// <summary>
        /// Update custom stat for the <see cref="IPlayer"/> with the supplied index and value.
        /// </summary>
        public void UpdateCustomStat(IPlayer player, uint index, uint value)
        {
            if (!memberTeams.TryGetValue(player.Identity, out IPublicEventTeam publicEventTeam))
                return;

            if (template.CustomStats.ElementAtOrDefault((int)index) == null)
                return;

            publicEventTeam.UpdateCustomStat(player.Identity, index, value);
        }

        /// <summary>
        /// Start a vote for <see cref="Static.PublicEvent.PublicEventTeam"/> with the supplied voteId and default choice.
        /// </summary>
        /// <remarks>
        /// Default choice will be selected if no response is received within the vote duration.
        /// </remarks>
        public void StartVote(Static.PublicEvent.PublicEventTeam team, uint voteId, uint defaultChoice)
        {
            IPublicEventTeam publicEventTeam = GetTeam(team);
            if (publicEventTeam == null)
                return;

            publicEventTeam.StartVote(voteId, defaultChoice);
        }

        /// <summary>
        /// Respond to vote for the <see cref="IPlayer"/> with the supplied choice.
        /// </summary>
        public void RespondVote(IPlayer player, uint choice)
        {
            if (!memberTeams.TryGetValue(player.Identity, out IPublicEventTeam publicEventTeam))
                return;

            publicEventTeam.RespondVote(player, choice);
        }

        /// <summary>
        /// Finish <see cref="IPublicEvent"/> with the supplied <see cref="Static.PublicEvent.PublicEventTeam"/> as the winner.
        /// </summary>
        public void Finish(Static.PublicEvent.PublicEventTeam? winnerTeam)
        {
            if (HasFinished)
                return;

            HasFinished = true;

            var teamStats = teams.Values
                .Select(t => t.BuildTeamStats())
                .ToList();

            var participantStats = teams.Values
                .SelectMany(t => t.BuildParticipantStats())
                .ToList();

            // we have to send each individual player a seperate message which contains their stats
            // the client uses this to determine if your stat performance ranked (top DPS, less deaths, etc...)
            foreach (IPublicEventTeam publicEventTeam in teams.Values)
            {
                foreach (IPublicEventTeamMember publicEventTeamMember in publicEventTeam.GetMembers())
                {
                    IPlayer player = Map.PlayerManager.GetPlayer(publicEventTeamMember.Identity);
                    if (player != null)
                    {
                        InvokeScriptCollection<IPublicEventScript>(s => s.OnMemberLeave(player));

                        player.Session.EnqueueMessageEncrypted(new ServerPublicEventEnd
                        {
                            PublicEventId    = Id,
                            Reason           = publicEventTeam.Team == winnerTeam ? PublicEventRemoveReason.Success : PublicEventRemoveReason.Failure,
                            ElapsedTimeMs    = (uint)(elapsedTimer * 1000d),
                            PersonalStats    = publicEventTeamMember.BuildStats(),
                            TeamStats        = teamStats,
                            ParticipantStats = participantStats
                        });

                        if (Type == PublicEventType.LiveEvent)
                            SendServerPublicEventTriggerUiUpdates(player, false);
                    }

                    publicEventTeam.LeaveTeam(publicEventTeamMember.Identity);
                    memberTeams.Remove(publicEventTeamMember.Identity);

                    publicEventManager.RemoveEvent(publicEventTeamMember.Identity, this);
                }
            }

            IPublicEventTeam winner = null;
            if (winnerTeam.HasValue)
                winner = GetTeam(winnerTeam.Value);

            Map.OnPublicEventFinish(this, winner);

            if (template.InstantFinalise())
                Cleanup();

            log.LogTrace($"Public event {Guid} has finished.");
        }

        /// <summary>
        /// Finalise the <see cref="IPublicEvent"/> removing any spawned entities and scripts.
        /// </summary>
        /// <remarks>
        /// The event must have already been finished and not previously finalised.
        /// </remarks>
        public void Cleanup()
        {
            if (!HasFinished || IsFinalised)
                return;

            entityFactory.RemoveEntities();

            if (scriptCollection != null)
            {
                ScriptManager.Instance.Unload(scriptCollection);
                scriptCollection = null;
            }

            IsFinalised = true;
        }

        /// <summary>
        /// Create a new <see cref="IGridEntity"/> that belongs to the <see cref="IPublicEvent"/>.
        /// </summary>
        /// <remarks>
        /// Entity will be automatically removed when the <see cref="IPublicEvent"/> is finished.
        /// </remarks>
        public T CreateEntity<T>() where T : IGridEntity
        {
            return entityFactory.CreateEntity<T>();
        }

        private void Broadcast(IWritable message)
        {
            foreach (IPublicEventTeam publicEventTeam in teams.Values)
                publicEventTeam.Broadcast(message);
        }

        private IPublicEventTeam GetTeam(Static.PublicEvent.PublicEventTeam publicEventTeam)
        {
            return teams.TryGetValue(publicEventTeam, out IPublicEventTeam team) ? team : null;
        }

        /// <summary>
        /// Invoke <see cref="Action{T}"/> against <see cref="IPublicEvent"/> script collection.
        /// </summary>
        public void InvokeScriptCollection<T>(Action<T> action)
        {
            scriptCollection?.Invoke(action);
        }
    }
}
