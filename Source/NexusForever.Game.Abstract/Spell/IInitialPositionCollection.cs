using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Abstract.Spell
{
    public interface IInitialPositionCollection
    {
        IEnumerable<IInitialPosition> GetInitialPositions();

        void AddInitialPosition(ISpellTarget spellTarget);
    }
}
