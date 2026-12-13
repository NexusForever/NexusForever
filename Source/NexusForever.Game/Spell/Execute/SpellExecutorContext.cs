using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Network.World.Combat;

namespace NexusForever.Game.Spell.Execute
{
    public abstract class SpellExecutorContext : ISpellExecutorContext
    {
        public ISpell Spell { get; private set; }
        public ISpellEventCollection Events { get; private set; }
        public ISpellTargetInfoCollection SpellTargets { get; private set; }

        private readonly List<ITelegraph> telegraphs = [];
        private readonly List<IProxy> proxies = [];
        private readonly Dictionary<uint /*effectId*/, uint/*count*/> effectTriggerCount = [];
        private readonly List<ICombatLog> combatLogs = [];

        public void Initialise(ISpell spell, ISpellEventCollection events, ISpellTargetInfoCollection spellTargets)
        {
            Spell        = spell;
            Events       = events;
            SpellTargets = spellTargets;
        }

        public void AddTelegraph(ITelegraph telegraph)
        {
            telegraphs.Add(telegraph);
        }

        public IEnumerable<ITelegraph> GetTelegraphs()
        {
            return telegraphs;
        }

        /// <summary>
        /// Add <see cref="IProxy"/> to the spell execution.
        /// </summary>
        public void AddProxy(IProxy proxy)
        {
            proxies.Add(proxy);
        }

        /// <summary>
        /// Get all <see cref="IProxy"/> from spell execution.
        /// </summary>
        public IEnumerable<IProxy> GetProxies()
        {
            return proxies;
        }

        /// <summary>
        /// Increment effect trigger count of supplied effect id for spell execution.
        /// </summary>
        public void IncrementEffectTriggerCount(uint effectId)
        {
            if (effectTriggerCount.ContainsKey(effectId))
                effectTriggerCount[effectId]++;
            else
                effectTriggerCount[effectId] = 1;
        }

        /// <summary>
        /// Returns number of times a certain effect has been triggered, for this spell cast, with a given ID.
        /// </summary>
        public bool GetEffectTriggerCount(uint effectId, out uint count)
        {
            return effectTriggerCount.TryGetValue(effectId, out count);
        }

        /// <summary>
        /// Add combat log to the effect.
        /// </summary>
        public void AddCombatLog(ICombatLog combatLog)
        {
            combatLogs.Add(combatLog);
        }

        /// <summary>
        /// Get all combat logs for the spell execution.
        /// </summary>
        public IEnumerable<ICombatLog> GetCombatLogs()
        {
            return combatLogs;
        }
    }
}
