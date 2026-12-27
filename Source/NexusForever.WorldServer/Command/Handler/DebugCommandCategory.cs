using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.RBAC;
using NexusForever.WorldServer.Command.Context;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Debug, "A collection of commands to handle debug operations.", "debug")]
    public class DebugCommandCategory : CommandCategory
    {
        [Command(Permission.DebugEnable, "Enable debug mode for various managers.", "enable")]
        public void HandleDebugEnable(ICommandContext context)
        {
            IPlayer target = context.Invoker as IPlayer;
            target?.TriggerVolumeBoundManager.DebugEnabled = true;
        }

        [Command(Permission.DebugDisable, "Disable debug mode for various managers.", "disable")]
        public void HandleDebugDisable(ICommandContext context)
        {
            IPlayer target = context.Invoker as IPlayer;
            target?.TriggerVolumeBoundManager.DebugEnabled = false;
        }
    }
}
