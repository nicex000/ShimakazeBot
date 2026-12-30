using System.Linq;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;

namespace Shimakaze.Attributes
{
    /// <summary>
    /// Shared logic and standard messages for the context checks. Every attribute goes through these.
    /// A check returns null when it passes, or the message to show the user when it fails
    /// (an empty string fails without a message). ShimaCommandExecutor.OnCommandErrored sends it.
    /// </summary>
    static class ShimaChecks
    {
        public const string DMMessage = "You can't use this command in a DM dummy~!";
        public const string AdminMessage = "Only a server admin can use this command.";
        public const string ServerOwnerMessage = "Only the server owner can use this command.";
        public const string ShimaTeamMessage = "Only Shima Staff can use this command.";

        public static bool IsDM(CommandContext ctx)
        {
            return ctx.Guild == null;
        }

        /// <summary>
        /// The DM check: null in a server, failMessage in a DM.
        /// <returns
        /// </summary>
        public static string CheckNotDM(CommandContext ctx, string failMessage = DMMessage)
        {
            return IsDM(ctx) ? failMessage ?? "" : null;
        }

        /// <summary>
        /// True when the user is one of the bot's application owners.
        /// </summary>
        public static bool IsShimaTeam(CommandContext ctx)
        {
            var app = ctx.Client.CurrentApplication;
            return app != null && app.Owners.Any(owner => owner.Id == ctx.User.Id);
        }

        /// <summary>
        /// Used when the application info isn't loaded: only the bot itself passes.
        /// </summary>
        public static bool IsBotItself(CommandContext ctx)
        {
            return ctx.User.Id == ctx.Client.CurrentUser.Id;
        }

        public static bool IsServerOwner(CommandContext ctx)
        {
            return ctx.Member?.IsOwner == true;
        }

        /// <summary>
        /// Server owner, Shima team, or a member with the Administrator permission in this channel.
        /// </summary>
        public static bool IsAdmin(CommandContext ctx)
        {
            if (IsDM(ctx) || ctx.Member == null)
            {
                return false;
            }

            return IsServerOwner(ctx) || IsShimaTeam(ctx) || HasPermission(ctx.Member, ctx.Channel, DiscordPermission.Administrator);
        }

        /// <summary>
        /// Administrator counts as having every permission.
        /// </summary>
        public static bool HasPermission(DiscordMember member, DiscordChannel channel, DiscordPermission permission)
        {
            var permissions = member.PermissionsIn(channel);
            return permissions.HasPermission(DiscordPermission.Administrator) || permissions.HasPermission(permission);
        }

        public static string MissingPermissionMessage(DiscordMember member, DiscordPermission permission)
        {
            return $"**Permissions missing for {member.DisplayName}:** {permission.ToStringFast()}";
        }

        public static async Task<DiscordMember> GetBotMemberAsync(CommandContext ctx)
        {
            return IsDM(ctx) ? null : await ctx.Guild.GetMemberAsync(ctx.Client.CurrentUser.Id);
        }
    }
}
