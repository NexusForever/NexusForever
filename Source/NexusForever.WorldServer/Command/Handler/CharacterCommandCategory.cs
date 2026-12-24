using System.Collections.Generic;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.RBAC;
using NexusForever.WorldServer.Command.Context;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Character, "A collection of commands to manage a character.", "character")]
    [CommandTarget(typeof(IPlayer))]
    public class CharacterCommandCategory : CommandCategory
    {
        [Command(Permission.CharacterXP, "Add XP to character.", "xp")]
        public void HandleCharacterXP(ICommandContext context,
            [Parameter("Amount of XP to grant character.")]
            uint amount)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (target.Level >= 50)
            {
                context.SendMessage("You must be less than max level.");
                return;
            }

            target.XpManager.GrantXp(amount);
        }

        [Command(Permission.CharacterLevel, "Add level to character", "level")]
        public void HandleCharacterLevel(ICommandContext context,
            [Parameter("Level to set character.")]
            byte level)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (level <= target.Level || level > 50)
            {
                context.SendMessage("Level must be greater than your current level and less than max level.");
                return;
            }

            target.XpManager.SetLevel(level);
        }

        [Command(Permission.CharacterSave, "Save any pending changes to the character to the database.", "save")]
        public void HandleCharacterSave(ICommandContext context)
        {
            context.GetTargetOrInvoker<IPlayer>().Save();
        }

        // the check commands below only read. Permission.Character, the category's own permission,
        // is reused for all of them rather than adding members to Permission

        [Command(Permission.Character, "Show the action bar slots of a spec, the active one if none is supplied.", "las-show")]
        public void HandleCharacterLasShow(ICommandContext context,
            [Parameter("Spec index 0 to 3 to show; the active spec if omitted.")]
            byte? spec)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!AbilityCheckReport.TryResolveSpec(target, spec, out byte specIndex, out string error))
            {
                context.SendMessage(error);
                return;
            }

            Send(context, AbilityCheckReport.LimitedActionSet(target, specIndex));
        }

        [Command(Permission.Character, "Show the ability point totals, the spend of every spec and the tier of each slotted ability.", "points-show")]
        public void HandleCharacterPointsShow(ICommandContext context)
        {
            Send(context, AbilityCheckReport.AbilityPoints(context.GetTargetOrInvoker<IPlayer>()));
        }

        [Command(Permission.Character, "Show the AMP budget, selection, category thresholds and respec cost of a spec.", "amp-show")]
        public void HandleCharacterAmpShow(ICommandContext context,
            [Parameter("Spec index 0 to 3 to show; the active spec if omitted.")]
            byte? spec)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!AbilityCheckReport.TryResolveSpec(target, spec, out byte specIndex, out string error))
            {
                context.SendMessage(error);
                return;
            }

            Send(context, AbilityCheckReport.Amps(target, specIndex));
        }

        [Command(Permission.Character, "Show the AMP gated abilities of a spec, their lock state and the state last sent.", "gate-show")]
        public void HandleCharacterGateShow(ICommandContext context,
            [Parameter("Spec index 0 to 3 to show; the active spec if omitted.")]
            byte? spec)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!AbilityCheckReport.TryResolveSpec(target, spec, out byte specIndex, out string error))
            {
                context.SendMessage(error);
                return;
            }

            Send(context, AbilityCheckReport.Gates(target, specIndex));
        }

        [Command(Permission.Character, "Show the active spec, the innate index and what each spec holds and has left.", "spec-show")]
        public void HandleCharacterSpecShow(ICommandContext context)
        {
            Send(context, AbilityCheckReport.Specs(context.GetTargetOrInvoker<IPlayer>()));
        }

        [Command(Permission.Character, "Show every ability check report for the active spec, one after another.", "all-show")]
        public void HandleCharacterAllShow(ICommandContext context)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            byte specIndex = target.SpellManager.ActiveActionSet;

            Send(context, AbilityCheckReport.Specs(target));
            context.SendMessage(AbilityCheckReport.Separator);
            Send(context, AbilityCheckReport.AbilityPoints(target));
            context.SendMessage(AbilityCheckReport.Separator);
            Send(context, AbilityCheckReport.Amps(target, specIndex));
            context.SendMessage(AbilityCheckReport.Separator);
            Send(context, AbilityCheckReport.LimitedActionSet(target, specIndex));
            context.SendMessage(AbilityCheckReport.Separator);
            Send(context, AbilityCheckReport.Gates(target, specIndex));
        }

        /// <summary>
        /// Send one chat line per report line.
        /// </summary>
        /// <remarks>
        /// One message each rather than one message holding newlines, and clamped a second time, so
        /// that a localized name longer than any the shipped tables carry still cannot produce a
        /// line the chat window has to wrap.
        /// </remarks>
        private static void Send(ICommandContext context, IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                context.SendMessage(line.Length > AbilityCheckReport.MaxLineLength
                    ? line[..AbilityCheckReport.MaxLineLength] : line);
            }
        }
    }
}
