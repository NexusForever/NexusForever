using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Network.World.Combat;

namespace NexusForever.Game.Abstract.Spell.Execute
{
    public interface ISpellExecutorContext
    {
        ISpell Spell { get; }
        ISpellEventCollection Events { get; }
        ISpellTargetInfoCollection SpellTargets { get; }

        void Initialise(ISpell spell, ISpellEventCollection events, ISpellTargetInfoCollection spellTargets);

        /// <summary>
        ///  Add <see cref="IProxy"/> to the spell execution.
        /// </summary>
        void AddProxy(IProxy proxy);

        /// <summary>
        /// Get all <see cref="IProxy"/> from spell execution.
        /// </summary>
        IEnumerable<IProxy> GetProxies();

        /// <summary>
        /// Increment effect trigger count of supplied effect id for spell execution.
        /// </summary>
        void IncrementEffectTriggerCount(uint effectId);

        /// <summary>
        /// Returns number of times a certain effect has been triggered, for this spell cast, with a given ID.
        /// </summary>
        bool GetEffectTriggerCount(uint effectId, out uint count);

        /// <summary>
        /// Add combat log to the effect.
        /// </summary>
        void AddCombatLog(ICombatLog combatLog);

        /// <summary>
        /// Get all combat logs for the spell execution.
        /// </summary>
        IEnumerable<ICombatLog> GetCombatLogs();
    }
}
