namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetUpdateContext
    {
        double LastTick { get; }

        void Initialise(double lastTick);

        IEnumerable<ISpellTargetEffectInfo> GetExecutions();

        bool HasExecutions();

        IEnumerable<ISpellTargetEffectInfo> GetRemovals();

        void AddExecution(ISpellTargetEffectInfo targetEffectInfo);

        void AddRemoval(ISpellTargetEffectInfo targetEffectInfo);
    }
}
