using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    public class BaseSpellApplicationExecutor : BaseSpellExecutor
    {
        #region Dependency Injeciton

        private readonly IPrerequisiteManager prerequisiteManager;
        private readonly IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory;

        public BaseSpellApplicationExecutor(
            IPrerequisiteManager prerequisiteManager,
            IFactory<ISpellTargetEffectInfo> spellTargetEffectInfoFactory)
        {
            this.prerequisiteManager          = prerequisiteManager;
            this.spellTargetEffectInfoFactory = spellTargetEffectInfoFactory;
        }

        #endregion

        protected ISpellTargetEffectInfo CreateSpellEffectTargetInfo(Spell4EffectsEntry spell4EffectsEntry, ISpellTargetInfo targetInfo)
        {
            // TODO: replace with proper calculation including missiles
            TimeSpan effectDelay = TimeSpan.FromMilliseconds(spell4EffectsEntry.DelayTime);

            ISpellTargetEffectInfo spellTargetEffectInfo = spellTargetEffectInfoFactory.Resolve();
            spellTargetEffectInfo.Initialise(targetInfo, spell4EffectsEntry, effectDelay.TotalMilliseconds > 0 ? effectDelay : null);

            return spellTargetEffectInfo;
        }

        protected bool CheckEffectApplyPrerequisites(Spell4EffectsEntry spell4EffectsEntry, IUnitEntity unit, SpellEffectTargetFlags targetFlags)
        {
            // TODO: Possibly update PrerequisiteManager to handle other units
            if (unit is not IPlayer player)
                return true;

            uint prerequisiteId = (targetFlags & SpellEffectTargetFlags.Caster) != 0
                ? spell4EffectsEntry.PrerequisiteIdCasterApply
                : spell4EffectsEntry.PrerequisiteIdTargetApply;

            return prerequisiteId == 0 || prerequisiteManager.Meets(player, prerequisiteId);
        }
    }
}
