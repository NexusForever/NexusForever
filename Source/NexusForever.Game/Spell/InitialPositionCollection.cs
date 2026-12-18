using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Shared;

namespace NexusForever.Game.Spell
{
    public class InitialPositionCollection : IInitialPositionCollection
    {
        private readonly Dictionary<uint, IInitialPosition> initialPositions = [];

        #region Dependency Injection

        private readonly IFactory<IInitialPosition> initialPositionFactory;

        public InitialPositionCollection(
            IFactory<IInitialPosition> initialPositionFactory)
        {
            this.initialPositionFactory = initialPositionFactory;
        }

        #endregion

        public IEnumerable<IInitialPosition> GetInitialPositions()
        {
            return initialPositions.Values;
        }

        public void AddInitialPosition(ISpellTarget spellTarget)
        {
            if (initialPositions.ContainsKey(spellTarget.Entity.Guid))
                return;

            IInitialPosition initialPosition = initialPositionFactory.Resolve();
            initialPosition.Initialise(spellTarget);
            initialPositions.Add(spellTarget.Entity.Guid, initialPosition);
        }
    }
}
