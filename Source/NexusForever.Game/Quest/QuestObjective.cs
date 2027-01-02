using System.Numerics;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Quest
{
    public class QuestObjective : IQuestObjective
    {
        [Flags]
        public enum QuestObjectiveSaveMask
        {
            None     = 0x00,
            Create   = 0x01,
            Progress = 0x02,
            Timer    = 0x04
        }

        public IQuestInfo QuestInfo { get; }
        public IQuestObjectiveInfo ObjectiveInfo { get; }

        public byte Index { get; }

        public uint Progress
        {
            get => progress;
            set
            {
                saveMask |= QuestObjectiveSaveMask.Progress;
                progress = value;
            }
        }

        private uint progress;

        public uint? Timer
        {
            get => timer;
            set
            {
                saveMask |= QuestObjectiveSaveMask.Timer;
                timer = value;
            }
        }

        private uint? timer;

        private QuestObjectiveSaveMask saveMask;

        private readonly IPlayer player;

        /// <summary>
        /// Create a new <see cref="IQuestObjective"/> from an existing database model.
        /// </summary>
        public QuestObjective(IPlayer owner, IQuestInfo questInfo, IQuestObjectiveInfo objectiveInfo, CharacterQuestObjectiveModel model)
        {
            player        = owner;

            QuestInfo     = questInfo;
            ObjectiveInfo = objectiveInfo;
            Index         = model.Index;
            progress      = model.Progress;
            timer         = model.Timer;
        }

        /// <summary>
        /// Create a new <see cref="IQuestObjective"/> from supplied <see cref="QuestObjectiveEntry"/>.
        /// </summary>
        public QuestObjective(IPlayer owner, IQuestInfo questInfo, IQuestObjectiveInfo objectiveInfo, byte index)
        {
            player        = owner;

            QuestInfo     = questInfo;
            ObjectiveInfo = objectiveInfo;
            Index         = index;

            if (objectiveInfo.Entry.MaxTimeAllowedMS != 0u)
            {
                // TODO
            }

            saveMask = QuestObjectiveSaveMask.Create;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == QuestObjectiveSaveMask.None)
                return;

            if ((saveMask & QuestObjectiveSaveMask.Create) != 0)
            {
                context.Add(new CharacterQuestObjectiveModel
                {
                    Id       = player.CharacterId,
                    QuestId  = (ushort)QuestInfo.Entry.Id,
                    Index    = Index,
                    Progress = Progress
                });
            }
            else
            {
                var model = new CharacterQuestObjectiveModel
                {
                    Id      = player.CharacterId,
                    QuestId = (ushort)QuestInfo.Entry.Id,
                    Index   = Index
                };

                EntityEntry<CharacterQuestObjectiveModel> entity = context.Entry(model);
                if ((saveMask & QuestObjectiveSaveMask.Progress) != 0)
                {
                    model.Progress = Progress;
                    entity.Property(p => p.Progress).IsModified = true;
                }

                if ((saveMask & QuestObjectiveSaveMask.Timer) != 0)
                {
                    // TODO
                }
            }

            saveMask = QuestObjectiveSaveMask.None;
        }

        public void Update(double lastTick)
        {
            // TODO: update timer
        }

        private bool IsDynamic()
        {
            // dynamic objectives have their progress based on percentage rather than count
            return ObjectiveInfo.Type is QuestObjectiveType.KillCreature
                    or QuestObjectiveType.KillTargetGroups
                    or QuestObjectiveType.Unknown15
                    or QuestObjectiveType.KillTargetGroup
                    or QuestObjectiveType.KillCreature2
                && ObjectiveInfo.Entry.Count > 1u
                && !ObjectiveInfo.HasUnknown0200();
        }

        private bool IsChecklist()
        {
            // checklist objectives have a bit in their progress for each target
            return ObjectiveInfo.Type is QuestObjectiveType.Unknown10
                or QuestObjectiveType.SpellSuccess2
                or QuestObjectiveType.ActivateTargetGroupChecklist
                or QuestObjectiveType.TalkToTargetGroup
                or QuestObjectiveType.Unknown28;
        }

        /// <summary>
        /// Return if the <see cref="QuestObjective"/> has been completed.
        /// </summary>
        public bool IsComplete()
        {
            // any targets count, a group can have more of them than the objective needs
            if (IsChecklist())
                return BitOperations.PopCount(progress) >= ObjectiveInfo.Entry.Count;

            return progress >= GetMaxValue();
        }

        private uint GetMaxValue()
        {
            if (IsChecklist())
                return (uint)((1ul << (int)Math.Min(ObjectiveInfo.Entry.Count, 32u)) - 1ul);

            return IsDynamic() ? 1000u : ObjectiveInfo.Entry.Count;
        }

        /// <summary>
        /// Return if the target with the supplied checklist index has been finished.
        /// </summary>
        /// <remarks>
        /// This is never the case for objectives that aren't a checklist.
        /// </remarks>
        public bool IsChecked(byte checklistIndex)
        {
            return IsChecklist() && checklistIndex < 32 && (progress & (1u << checklistIndex)) != 0u;
        }

        /// <summary>
        /// Return the progress as it is shown to the player.
        /// </summary>
        /// <remarks>
        /// This is the amount of finished targets for checklist objectives and whole percent for kill objectives that are measured in percent.
        /// </remarks>
        public uint GetDisplayProgress()
        {
            if (IsChecklist())
                return (uint)BitOperations.PopCount(progress);

            return IsDynamic() ? progress / 10u : progress;
        }

        /// <summary>
        /// Return the progress that is needed to complete the objective as it is shown to the player.
        /// </summary>
        public uint GetDisplayMaxProgress()
        {
            return IsDynamic() ? 100u : ObjectiveInfo.Entry.Count;
        }

        /// <summary>
        /// Update object progress with supplied update.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        public void ObjectiveUpdate(uint update, float weight = 1f)
        {
            if (IsChecklist())
                Progress = progress | update;
            else
            {
                // each kill is worth its share in whole percent, rounded up and scaled by the weight
                if (IsDynamic())
                    update = (uint)(update * 10u * MathF.Ceiling(100f / ObjectiveInfo.Entry.Count) * weight);

                Progress = Math.Min(progress + update, GetMaxValue());
            }
        }

       
        public void Complete()
        {
            Progress = GetMaxValue();
        }
    }
}
