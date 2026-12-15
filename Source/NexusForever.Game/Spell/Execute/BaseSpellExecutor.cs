using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Network.World.Combat;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.Game.Spell.Execute
{
    public abstract class BaseSpellExecutor : ISpellExecutor
    {
        private ISpellExecutorContext executorContext;

        public void Initialise(ISpellExecutorContext executorContext)
        {
            this.executorContext = executorContext;
        }

        public virtual void Execute()
        {
            HandleProxies();
            SendCombatLogs();
        }

        private void HandleProxies()
        {
            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Evaluate();

            foreach (IProxy proxy in executorContext.GetProxies())
                proxy.Cast(executorContext.Spell.Caster, executorContext.Events);
        }

        private void SendCombatLogs()
        {
            foreach (ICombatLog combatLog in executorContext.GetCombatLogs())
            {
                executorContext.Spell.Caster.EnqueueToVisible(new ServerCombatLog
                {
                    CombatLog = combatLog
                }, true);
            }
        }
    }
}
