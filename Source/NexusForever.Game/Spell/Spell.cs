using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Spell.Target.Explicit;
using NexusForever.Game.Spell.Type;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Script;
using NexusForever.Script.Template.Collection;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Spell
{
    public abstract class Spell : ISpell
    {
        public abstract CastMethod CastMethod { get; }

        public ISpellParameters Parameters { get; private set; }
        public IUnitEntity Caster { get; private set; }
        public uint CastingId { get; private set; }
        public uint Spell4Id => Parameters.SpellInfo.Entry.Id;

        /// <summary>
        /// <see cref="Spell4Entry"/> of this <see cref="ISpell"/> with the spell modifications the caster had when it was initialised.
        /// </summary>
        public Spell4Entry Entry { get; private set; }

        public byte Phase { get; protected set; } = 255;

        public bool IsCasting => _IsCasting();
        public bool IsFinished => status == SpellStatus.Finished || IsFailed;
        public bool IsFailed => status == SpellStatus.Failed;
        public bool IsWaiting => status == SpellStatus.Waiting;

        protected SpellStatus status
        {
            get => _status;
            set
            {
                if (_status == value)
                    return;

                var previousStatus = _status;
                _status = value;
                OnStatusChange(previousStatus, value);
            }
        }
        private SpellStatus _status;

        protected readonly ISpellEventCollection events;
        protected readonly IInitialPositionCollection initialPositions;
        protected readonly ISpellTargetInfoCollection spellTargets;
        protected readonly List<ITelegraph> telegraphs = [];

        private readonly UpdateTimer persistCheck = new(TimeSpan.FromMilliseconds(100));

        private IScriptCollection scriptCollection;

        #region Dependency Injection

        private readonly ILogger log;
        private readonly ISpellExecutorFactory spellExecutorFactory;
        private readonly ISpellTargetUpdateContext spellTargetUpdateContext;
        private readonly IGlobalSpellManager globalSpellManager;
        private readonly ICastResultValidatorManager castResultValidatorManager;
        private readonly IDisableManager disableManager;
        private readonly IScriptManager scriptManager;

        public Spell(
            ILogger log,
            ISpellEventCollection spellEventCollection,
            IInitialPositionCollection initialPositionCollection,
            ISpellTargetInfoCollection spellTargetInfoCollection,
            ISpellExecutorFactory spellExecutorFactory,
            ISpellTargetUpdateContext spellTargetUpdateContext,
            IGlobalSpellManager globalSpellManager,
            ICastResultValidatorManager castResultValidatorManager,
            IDisableManager disableManager,
            IScriptManager scriptManager)
        {
            this.log                        = log;
            this.events                     = spellEventCollection;
            this.initialPositions           = initialPositionCollection;
            this.spellTargets               = spellTargetInfoCollection;
            this.spellExecutorFactory       = spellExecutorFactory;
            this.spellTargetUpdateContext   = spellTargetUpdateContext;
            this.globalSpellManager         = globalSpellManager;
            this.castResultValidatorManager = castResultValidatorManager;
            this.disableManager             = disableManager;
            this.scriptManager              = scriptManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ISpell"/> with the supplied <see cref="IUnitEntity"/> and <see cref="ISpellParameters"/>.
        /// </summary>
        public virtual void Initialise(IUnitEntity caster, ISpellParameters parameters)
        {
            if (Caster != null)
                throw new InvalidOperationException();

            Caster     = caster;
            Parameters = parameters;
            Entry      = caster.SpellModificationManager.GetSpellEntry(parameters.SpellInfo);
            CastingId  = globalSpellManager.NextCastingId;

            status = SpellStatus.Initiating;

            parameters.RootSpellInfo ??= parameters.SpellInfo;

            if (this is not SpellThreshold && parameters.SpellInfo.Thresholds.Count > 0)
                throw new NotImplementedException();

            spellTargets.Initialise(this);

            scriptCollection = scriptManager.InitialiseOwnedCollection<ISpell>(this);
            scriptManager.InitialiseOwnedScripts<ISpell>(scriptCollection, parameters.SpellInfo.Entry.Id);
        }

        public void Dispose()
        {
            if (scriptCollection != null)
                scriptManager.Unload(scriptCollection);

            scriptCollection = null;
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public virtual void Update(double lastTick)
        {
            if (status == SpellStatus.Initiating)
                return;

            spellTargetUpdateContext.Initialise(lastTick);
            spellTargets.Update(spellTargetUpdateContext);

            HandleEffectScheduledExecution();
            HandleEffectRemoval();

            scriptCollection.Invoke<IUpdate>(s => s.Update(lastTick));

            events.Update(lastTick);
            CheckPersistance(lastTick);
        }

        private void HandleEffectRemoval()
        {
            foreach (ISpellTargetEffectInfo targetEffectInfo in spellTargetUpdateContext.GetRemovals())
            {
                if (targetEffectInfo.IsFinalised)
                    continue;

                // it is possible for an effect marked for removal during the update to be invalidated during effect execution
                // this would normally happen when the effect execution updates the effect duration
                if (targetEffectInfo.Duration != null)
                    continue;

                targetEffectInfo.Finish();
            }
        }

        private void HandleEffectScheduledExecution()
        {
            if (!spellTargetUpdateContext.HasExecutions())
                return;

            var executorContext = spellExecutorFactory.GetSpellExecutorContext<IScheduledSpellExecutorContext>();
            executorContext.Initialise(this, events, spellTargets);
            executorContext.Initialise(spellTargetUpdateContext.GetExecutions());

            IScheduledSpellExecutor executor = spellExecutorFactory.GetSpellExecutor<IScheduledSpellExecutor>();
            executor.Initialise(executorContext);
            
            try
            {
                executor.Execute();
            }
            catch (Exception ex)
            {
                log.LogError(ex, "An exception occured during scheduled spell effect execution!");
            }
        }

        /// <summary>
        /// Invoked each world tick, after Update() for this <see cref="ISpell"/>, with the delta since the previous tick occurred.
        /// </summary>
        public void LateUpdate(double lastTick)
        {
            if (CanFinish())
            {
                status = SpellStatus.Finished;

                if (Parameters.PositionalUnitId > 0)
                    Caster.SummonFactory.Unsummon(Parameters.PositionalUnitId);

                SendSpellFinish();
                log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has finished.");
            }
        }

        /// <summary>
        /// Return <see cref="ISpellTargetInfo"/> for the supplied <see cref="IUnitEntity"/>.
        /// </summary>
        public ISpellTargetInfo GetTarget(IUnitEntity entity)
        {
            return spellTargets.GetSpellTargetInfo(entity.Guid);
        }

        /// <summary>
        /// Begin cast, checking prerequisites before initiating.
        /// </summary>
        protected bool CanCast()
        {
            if (status != SpellStatus.Initiating)
                throw new InvalidOperationException();

            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started initating.");

            CastResult result = CheckCast();
            if (result != CastResult.Ok)
            {
                // Swallow Proxy CastResults
                if (Parameters.IsProxy)
                    return false;

                if (Caster is IPlayer player)
                    player.SpellManager.SetAsContinuousCast(null);

                SendSpellCastResult(result);
                status = SpellStatus.Failed;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Begin cast, checking prerequisites before initiating.
        /// </summary>
        public virtual bool Cast()
        {
            if (!CanCast())
                return false;

            // TODO: Handle all GlobalCooldownEnums. It looks like it's just a "Type" that the GCD is stored against. Each spell checks the GCD for its type.
            if (Caster is IPlayer player)
            {
                if (Parameters.SpellInfo.GlobalCooldown != null && !Parameters.IsProxy)
                    player.SpellManager.SetGlobalSpellCooldown(Parameters.SpellInfo.Entry.GlobalCooldownEnum, Parameters.SpellInfo.GlobalCooldown.CooldownTime / 1000d);
                else if (Parameters.IsProxy)
                    player.SpellManager.SetSpellCooldown(Parameters.SpellInfo, Parameters.CooldownOverride / 1000d);
            }

            // It's assumed that non-player entities will be stood still to cast (most do). 
            // TODO: There are a handful of telegraphs that are attached to moving units (specifically rotating units) which this needs to be updated to account for.
            if (Caster is not IPlayer)
                InitialiseTelegraphs();

            if ((Parameters.SpellInfo.Entry.PropertyFlags & SpellPropertyFlags.InitialPosition) != 0)
            {
                var spellTargetSelectorContext  = LegacyServiceProvider.Provider.GetService<ISpellTargetSelectorContext>();
                spellTargetSelectorContext.Initialise(this, telegraphs);
                var spellTargetExplicitSelector = LegacyServiceProvider.Provider.GetService<SpellTargetExplicitSelector>();

                spellTargetExplicitSelector.SelectTargets(spellTargetSelectorContext);
                foreach (ISpellTarget spellTarget in spellTargetSelectorContext.SpellTargets.GetTargets())
                    initialPositions.AddInitialPosition(spellTarget);
            }

            // TODO: Fire Script's OnCast

            if (Parameters.ClientSpellCastUniqueId != 0)
                SendSpellConfirmCast();
            else
                SendSpellStart();

            return true;
        }

        /// <summary>
        /// Returns a <see cref="CastResult"/> describing whether or not this <see cref="ISpell"/> can be cast by its caster.
        /// </summary>
        protected CastResult CheckCast()
        {
            // TODO: replace the rest of this method with cast result validators...
            CastResult castResult = castResultValidatorManager.GetCastResult(this);
            if (castResult != CastResult.Ok)
                return castResult;

            CastResult preReqCheck = CheckPrerequisites();
            if (preReqCheck != CastResult.Ok)
                return preReqCheck;

            if (Caster is IPlayer player)
            {
                if (IsCasting && Parameters.UserInitiatedSpellCast && !Parameters.IsProxy)
                    return CastResult.SpellAlreadyCasting;

                // TODO: Some spells can be cast during other spell casts. Reflect that in this check
                if (Caster.IsCasting() && Parameters.UserInitiatedSpellCast && !Parameters.IsProxy)
                    return CastResult.SpellAlreadyCasting;

                if (player.SpellManager.GetSpellCooldown(Parameters.SpellInfo.Entry.Id) > 0d &&
                    Parameters.UserInitiatedSpellCast &&
                    !Parameters.IsProxy)
                    return CastResult.SpellCooldown;

                foreach (SpellCoolDownEntry coolDownEntry in Parameters.SpellInfo.Cooldowns)
                {
                    if (player.SpellManager.GetSpellCooldownByCooldownId(coolDownEntry.Id) > 0d &&
                        Parameters.UserInitiatedSpellCast &&
                        !Parameters.IsProxy)
                        return CastResult.SpellCooldown;
                }

                if (player.SpellManager.GetGlobalSpellCooldown(Parameters.SpellInfo.Entry.GlobalCooldownEnum) > 0d &&
                    !Parameters.IsProxy &&
                    Parameters.UserInitiatedSpellCast)
                    return CastResult.SpellGlobalCooldown;

                if (Parameters.CharacterSpell?.MaxAbilityCharges > 0 && Parameters.CharacterSpell?.AbilityCharges == 0)
                    return CastResult.SpellNoCharges;

                CastResult resourceConditions = CheckResourceConditions();
                if (resourceConditions != CastResult.Ok)
                {
                    if (Parameters.UserInitiatedSpellCast && !Parameters.IsProxy)
                        player.SpellManager.SetAsContinuousCast(null);

                    return resourceConditions;
                }
            }

            return CastResult.Ok;
        }

        private CastResult CheckPrerequisites()
        {
            // TODO: Remove below line and evaluate PreReq's for Non-Player Entities
            if (Caster is not IPlayer player)
                return CastResult.Ok;

            // Runners override the Caster Check, allowing the Caster to Cast the spell due to this Prerequisite being met
            if (Parameters.SpellInfo.CasterCastPrerequisite != null && !CheckRunnerOverride(player))
            {
                var parameters = new PrerequisiteParameters
                {
                    TaxiNode = Parameters.TaxiNode,
                };
                if (!PrerequisiteManager.Instance.Meets(player, Parameters.SpellInfo.CasterCastPrerequisite.Id, parameters))
                    return parameters.CastResult != null ? parameters.CastResult.Value : CastResult.PrereqCasterCast;
            }

            // not sure if this should be for explicit and/or implicit targets
            if (Parameters.SpellInfo.TargetCastPrerequisites != null)
            {
            }

            // this probably isn't the correct place, name implies this should be constantly checked
            if (Parameters.SpellInfo.CasterPersistencePrerequisites != null)
            {
            }

            if (Parameters.SpellInfo.TargetPersistencePrerequisites != null)
            {
            }

            return CastResult.Ok;
        }

        /// <summary>
        /// Returns whether the Caster is in a state where they can ignore Resource or other constraints.
        /// </summary>
        private bool CheckRunnerOverride(IPlayer player)
        {
            foreach (PrerequisiteEntry runnerPrereq in Parameters.SpellInfo.PrerequisiteRunners)
                if (PrerequisiteManager.Instance.Meets(player, runnerPrereq.Id))
                    return true;

            return false;
        }

        protected CastResult CheckResourceConditions()
        {
            if (Caster is not IPlayer player)
                return CastResult.Ok;

            bool runnerOveride = CheckRunnerOverride(player);
            if (runnerOveride)
                return CastResult.Ok;

            for (int i = 0; i < Parameters.SpellInfo.Entry.CasterInnateRequirements.Length; i++)
            {
                uint innateRequirement = Parameters.SpellInfo.Entry.CasterInnateRequirements[i];
                if (innateRequirement == 0)
                    continue;

                switch (Parameters.SpellInfo.Entry.CasterInnateRequirementEval[i])
                {
                    case 2:
                        if (Caster.GetVitalValue((Vital)innateRequirement) < Entry.CasterInnateRequirementValues[i])
                            return GlobalSpellManager.Instance.GetFailedCastResultForVital((Vital)innateRequirement);
                        break;
                }
            }

            for (int i = 0; i < Parameters.SpellInfo.Entry.InnateCostTypes.Length; i++)
            {
                uint innateCostType = Parameters.SpellInfo.Entry.InnateCostTypes[i];
                if (innateCostType == 0)
                    continue;

                if (Caster.GetVitalValue((Vital)innateCostType) < Entry.InnateCosts[i])
                    return GlobalSpellManager.Instance.GetFailedCastResultForVital((Vital)innateCostType);
            }

            return CastResult.Ok;
        }

        /// <summary>
        /// Initialises a <see cref="ITelegraph"/> per <see cref="TelegraphDamageEntry"/> as associated with this <see cref="ISpell"/>.
        /// </summary>
        private void InitialiseTelegraphs()
        {
            telegraphs.Clear();

            Vector3 position = Caster.Position;
            if (Parameters.PositionalUnitId > 0)
                position = Caster.GetVisible<IWorldEntity>(Parameters.PositionalUnitId)?.Position ?? Caster.Position;

            Vector3 rotation = Caster.Rotation;
            if (Parameters.PositionalUnitId > 0)
                rotation = Caster.GetVisible<IWorldEntity>(Parameters.PositionalUnitId)?.Rotation ?? Caster.Rotation;

            foreach (TelegraphDamageEntry telegraphDamageEntry in Parameters.SpellInfo.Telegraphs)
                if (IsTelegraphValid(telegraphDamageEntry))
                    telegraphs.Add(new Telegraph(telegraphDamageEntry, Caster, position, rotation));
        }

        protected virtual bool IsTelegraphValid(TelegraphDamageEntry telegraph)
        {
            // by default, all telegraphs are valid
            return true;
        }

        /// <summary>
        /// Cancel cast with supplied <see cref="CastResult"/>.
        /// </summary>
        public virtual void CancelCast(CastResult result)
        {
            if (!IsCasting)
                return;

            if (Caster is IPlayer player && !player.IsLoading)
            {
                player.Session.EnqueueMessageEncrypted(new ServerSpellInterrupted1
                {
                    ServerUniqueId = CastingId,
                    CastResult     = result,
                    CancelCast     = true
                });

                if (result == CastResult.CasterMovement)
                    player.SpellManager.SetGlobalSpellCooldown(Parameters.SpellInfo.Entry.GlobalCooldownEnum, 0d);

                player.SpellManager.SetAsContinuousCast(null);

                SendSpellCastResult(result);
            }

            Finish();

            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} cast was cancelled.");
        }

        protected virtual void Execute(bool handleCDAndCost = true)
        {
            if (handleCDAndCost)
            {
                if (Phase == 0 || Phase == 255)
                {
                    if (!ConsumeResources())
                    {
                        Finish();
                        return;
                    }
                }
            }

            var executorContext = spellExecutorFactory.GetSpellExecutorContext<IStandardSpellExecutorContext>();
            executorContext.Initialise(this, events, spellTargets);
            executorContext.Initialise(initialPositions);

            foreach (Spell4EffectsEntry entry in Parameters.SpellInfo.Effects)
                if (CanExecuteEffect(entry))
                    executorContext.AddSpellEffect(Caster.SpellModificationManager.GetSpellEffectEntry(Parameters.SpellInfo, entry));

            InitialiseTelegraphs();
            foreach (ITelegraph telegraph in telegraphs)
                executorContext.AddTelegraph(telegraph);

            Execute(executorContext);
        }

        protected void Execute(IStandardSpellExecutorContext executorContext)
        {
            if (!executorContext.GetSpellEffects().Any())
                return;

            status = SpellStatus.Executing;
            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started executing.");

            var executor = spellExecutorFactory.GetSpellExecutor<IStandardSpellExecutor>();
            executor.Initialise(executorContext);
            executor.Execute();
        }

        protected virtual bool CanExecuteEffect(Spell4EffectsEntry spell4EffectsEntry)
        {
            if (disableManager.IsDisabled(DisableType.SpellEffect, spell4EffectsEntry.Id))
                return false;

            if (Caster is IPlayer player)
            {
                // Ensure caster can apply this effect
                if (spell4EffectsEntry.PrerequisiteIdCasterApply > 0 && !PrerequisiteManager.Instance.Meets(player, spell4EffectsEntry.PrerequisiteIdCasterApply))
                    return false;
            }

            return true;
        }

        protected bool ConsumeResources()
        {
            CostSpell();
            if (!ConsumeItem())
                return false;

            //SetCooldown();

            return true;
        }

        /// <summary>
        /// Consume the item this cast was requested with, returning whether the cast may continue.
        /// </summary>
        private bool ConsumeItem()
        {
            if (Parameters.ConsumeItemGuid == null || Caster is not IPlayer player)
                return true;

            IItem item = player.Inventory.GetItem(Parameters.ConsumeItemGuid.Value);
            if (item == null)
            {
                log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} aborted: item {Parameters.ConsumeItemGuid} is no longer in the slot it was used from.");
                return false;
            }

            if (!player.Inventory.ItemUse(item))
            {
                log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} aborted: item {item.Guid} had nothing left to consume.");
                return false;
            }

            return true;
        }

        protected void SetCooldown()
        {
            if (Caster is not IPlayer player)
                return;

            if (Entry.SpellCoolDown != 0u)
                player.SpellManager.SetSpellCooldown(Parameters.SpellInfo, Entry.SpellCoolDown / 1000d, true);
        }

        private void CostSpell()
        {
            if (Parameters.CharacterSpell?.MaxAbilityCharges > 0)
                Parameters.CharacterSpell.UseCharge();

            for (int i = 0; i < Parameters.SpellInfo.Entry.InnateCostTypes.Length; i++)
            {
                uint innateCostType = Parameters.SpellInfo.Entry.InnateCostTypes[i];
                if (innateCostType == 0)
                    continue;

                Caster.ModifyVital((Vital)innateCostType, Entry.InnateCosts[i] * -1f);
            }
        }

        public bool IsMovingInterrupted()
        {
            // TODO: implement correctly
            return Parameters.UserInitiatedSpellCast && Parameters.SpellInfo.BaseInfo.SpellType.Id != 5 && Entry.CastTime > 0;
        }

        /// <summary>
        /// Finish this <see cref="ISpell"/> and end all effects associated with it.
        /// </summary>
        public virtual void Finish()
        {
            if (status is SpellStatus.Finishing or SpellStatus.Finished)
                return;

            events.CancelEvents();
            spellTargets.Finish();

            status = SpellStatus.Finishing;

            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} is finishing.");
        }

        /// <summary>
        /// Finish all effects of this <see cref="ISpell"/> on the supplied <see cref="IUnitEntity"/>, other targets are not changed.
        /// </summary>
        public void FinishTarget(IUnitEntity entity)
        {
            ISpellTargetInfo targetInfo = GetTarget(entity);
            if (targetInfo == null || targetInfo.IsFinalised)
                return;

            targetInfo.Finish();

            Caster.EnqueueToVisible(new ServerSpellBuffRemove
            {
                ServerUniqueId = CastingId,
                Targets        = [entity.Guid]
            }, true);
        }

        /// <summary>
        /// Finish all effects of this <see cref="ISpell"/> on every target except the caster.
        /// </summary>
        public void FinishOtherTargets()
        {
            foreach (ISpellTargetInfo targetInfo in spellTargets.GetSpellTargetInfo())
            {
                if (targetInfo.Guid == Caster.Guid)
                    continue;

                IUnitEntity target = targetInfo.GetTarget();
                if (target != null)
                    FinishTarget(target);
            }
        }

        /// <summary>
        /// Update the guid of the caster after it was added to another map.
        /// </summary>
        /// <remarks>
        /// Targets other than the caster are removed, they are still on the previous map.
        /// </remarks>
        public virtual void UpdateCasterGuid(uint previousGuid)
        {
            spellTargets.UpdateCasterGuid(previousGuid, Caster.Guid);

            if (Parameters.PrimaryTargetId == previousGuid)
                Parameters.PrimaryTargetId = Caster.Guid;
        }

        private bool PassEntityChecks()
        {
            if (Caster is IPlayer)
                return Parameters.UserInitiatedSpellCast;

            return true;
        }

        protected virtual bool _IsCasting()
        {
            if (Parameters.IsProxy)
                return false;

            if ((Caster is not IPlayer) && status == SpellStatus.Initiating)
                return true;

            return PassEntityChecks();
        }

        protected void SendSpellCastResult(CastResult castResult)
        {
            if (castResult == CastResult.Ok)
                return;

            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} failed to cast {castResult}.");

            if (Caster is IPlayer player && !player.IsLoading)
            {
                player.Session.EnqueueMessageEncrypted(new ServerSpellCastResult
                {
                    // without the client's own cast id the client shows the failure text but keeps the
                    // cast pending for the rest of the session
                    ClientSpellCastUniqueId = Parameters.ClientSpellCastUniqueId,
                    Spell4Id                = Parameters.SpellInfo.Entry.Id,
                    CastResult              = castResult
                });
            }
        }

        protected virtual uint GetPrimaryTargetId()
        {
            if (Parameters.PrimaryTargetId > 0)
                return Parameters.PrimaryTargetId;

            if (Parameters.PositionalUnitId > 0)
                return Parameters.PositionalUnitId;

            return Caster.Guid;
        }

        /// <summary>
        /// Tell the client that the cast it requested was accepted, and which casting id it was given.
        /// </summary>
        private void SendSpellConfirmCast()
        {
            if (Parameters.ClientSpellCastUniqueId == 0 || Parameters.IsProxy)
                return;

            if (Caster is not IPlayer player || player.IsLoading)
                return;

            var confirm = new ServerSpellConfirmCast
            {
                ClientSpellCastUniqueId = Parameters.ClientSpellCastUniqueId,
                CastingId               = CastingId,
                PrimaryTargetId         = GetPrimaryTargetId(),
                Position                = new Position(Caster.Position),
                Yaw                     = Caster.Rotation.X
            };

            foreach (IInitialPosition initialPosition in initialPositions.GetInitialPositions())
                confirm.InitialPositionData.Add(initialPosition.Build());

            foreach (ITelegraph telegraph in telegraphs)
            {
                confirm.TelegraphPositionData.Add(new TelegraphPosition
                {
                    TelegraphId    = (ushort)telegraph.TelegraphDamage.Id,
                    AttachedUnitId = Caster.Guid,
                    TargetFlags    = 3,
                    Position       = new Position(telegraph.Position),
                    Yaw            = telegraph.Rotation.X
                });
            }

            player.Session.EnqueueMessageEncrypted(confirm);
        }

        private void SendSpellStart()
        {
            var spellStart = new ServerSpellStart
            {
                ServerUniqueId         = CastingId,
                CasterId               = Caster.Guid,
                PrimaryTargetId        = GetPrimaryTargetId(),
                Spell4Id               = Parameters.SpellInfo.Entry.Id,
                RootSpell4Id           = Parameters.RootSpellInfo?.Entry.Id ?? 0,
                ParentSpell4Id         = Parameters.ParentSpellInfo?.Entry.Id ?? 0,
                FieldPosition          = new Position(Caster.Position),
                Yaw                    = Caster.Rotation.X,
                UserInitiatedSpellCast = Parameters.UserInitiatedSpellCast
            };

            foreach (IInitialPosition initialPosition in initialPositions.GetInitialPositions())
                spellStart.InitialPositionData.Add(initialPosition.Build());

            var unitsCasting = new List<IUnitEntity>
            {
                Caster
            };

            foreach (IUnitEntity unit in unitsCasting)
            {
                if (unit == null)
                    continue;

                foreach (ITelegraph telegraph in telegraphs)
                {
                    spellStart.TelegraphPositionData.Add(new TelegraphPosition
                    {
                        TelegraphId    = (ushort)telegraph.TelegraphDamage.Id,
                        AttachedUnitId = unit.Guid,
                        TargetFlags    = 3,
                        Position       = new Position(telegraph.Position),
                        Yaw            = telegraph.Rotation.X
                    });
                }
            }

            Caster.EnqueueToVisible(spellStart, Parameters.ClientSpellCastUniqueId == 0);
        }

        private void SendSpellFinish()
        {
            if (status != SpellStatus.Finished)
                return;

            Caster.EnqueueToVisible(new ServerSpellFinish
            {
                ServerUniqueId = CastingId,
            }, true);
        }

        public SpellInit BuildSpellInit()
        {
            var spellInit = new SpellInit
            {
                CasterId         = Caster.Guid,
                OriginalTargetId = GetPrimaryTargetId(),
                ServerUniqueId   = CastingId,
                SpellId          = Parameters.SpellInfo.Entry.Id
            };

            foreach (ISpellTargetInfo targetInfo in spellTargets.GetSpellTargetInfo())
                spellInit.TargetInfoData.Add(targetInfo.Build());

            foreach (IInitialPosition initialPosition in initialPositions.GetInitialPositions())
                spellInit.InitialPositionData.Add(initialPosition.Build());

            var unitsCasting = new List<IUnitEntity>
            {
                Caster
            };

            foreach (IUnitEntity unit in unitsCasting)
            {
                foreach (ITelegraph telegraph in telegraphs)
                {
                    spellInit.TelegraphPositionData.Add(new TelegraphPosition
                    {
                        TelegraphId    = (ushort)telegraph.TelegraphDamage.Id,
                        AttachedUnitId = unit.Guid,
                        TargetFlags    = 3,
                        Position       = new Position(telegraph.Position),
                        Yaw            = telegraph.Rotation.X
                    });
                }
            }

            return spellInit;
        }

        private void CheckPersistance(double lastTick)
        {
            if (Caster is not IPlayer player)
                return;

            if (Parameters.SpellInfo.Entry.PrerequisiteIdCasterPersistence == 0 && Parameters.SpellInfo.Entry.PrerequisiteIdTargetPersistence == 0)
                return;

            persistCheck.Update(lastTick);
            if (persistCheck.HasElapsed)
            {
                var parameters = new PrerequisiteParameters
                {
                    TaxiNode = Parameters.TaxiNode,
                };
                if (Parameters.SpellInfo.Entry.PrerequisiteIdCasterPersistence > 0 && !PrerequisiteManager.Instance.Meets(player, Parameters.SpellInfo.Entry.PrerequisiteIdCasterPersistence, parameters))
                    Finish();

                // TODO: Check if target can still persist

                persistCheck.Reset();
            }
        }

        /// <summary>
        /// Called when this <see cref="ISpell"/> <see cref="SpellStatus"/> changes.
        /// </summary>
        protected virtual void OnStatusChange(SpellStatus previousStatus, SpellStatus status)
        {
        }

        protected virtual bool CanFinish()
        {
            return (status == SpellStatus.Executing
                    && spellTargets.IsFinalised
                    && !events.HasPendingEvent
                    && !Parameters.ForceCancelOnly)
                || status == SpellStatus.Finishing;
        }
    }
}
