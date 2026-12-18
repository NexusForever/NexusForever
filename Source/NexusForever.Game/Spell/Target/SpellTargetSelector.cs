using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetSelector : ISpellTargetSelector
    {
        #region Dependency Injection

        private readonly IEnumerable<ISpellTargetSelector> spellTargetSelectors;

        public SpellTargetSelector(
            IEnumerable<ISpellTargetSelector> spellTargetSelectors)
        {
            this.spellTargetSelectors = spellTargetSelectors;
        }

        #endregion

        public void SelectTargets(ISpellTargetSelectorContext selectorContext)
        {
            foreach (ISpellTargetSelector spellTargetSelector in spellTargetSelectors)
                spellTargetSelector.SelectTargets(selectorContext);
        }
    }
}
