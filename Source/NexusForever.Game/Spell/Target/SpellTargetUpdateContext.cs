using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetUpdateContext : ISpellTargetUpdateContext
    {
        public double LastTick { get; private set; }

        private readonly List<ISpellTargetEffectInfo> spellEffectExecutions = [];
        private readonly List<ISpellTargetEffectInfo> spellEffectRemovals = [];

        public void Initialise(double lastTick)
        {
            LastTick = lastTick;
            spellEffectExecutions.Clear();
            spellEffectRemovals.Clear();
        }

        public IEnumerable<ISpellTargetEffectInfo> GetExecutions()
        {
            return spellEffectExecutions;
        }

        public bool HasExecutions()
        {
            return spellEffectExecutions.Count != 0;
        }

        public IEnumerable<ISpellTargetEffectInfo> GetRemovals()
        {
            return spellEffectRemovals;
        }

        public void AddExecution(ISpellTargetEffectInfo targetEffectInfo)
        {
            spellEffectExecutions.Add(targetEffectInfo);
        }

        public void AddRemoval(ISpellTargetEffectInfo targetEffectInfo)
        {
            spellEffectRemovals.Add(targetEffectInfo);
        }
    }
}
