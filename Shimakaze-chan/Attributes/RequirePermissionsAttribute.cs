using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;

namespace Shimakaze.Attributes
{
    /// <summary>
    /// Requires both the user and the bot to have the permission.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequirePermissionsAttribute : ContextCheckAttribute
    {
        public DiscordPermission permission;

        public RequirePermissionsAttribute(DiscordPermission permission)
        {
            this.permission = permission;
        }
    }

    class RequirePermissionsCheck : IContextCheck<RequirePermissionsAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequirePermissionsAttribute attribute, CommandContext ctx)
        {
            string dmResult = ShimaChecks.CheckNotDM(ctx);
            if (dmResult != null)
            {
                return dmResult;
            }

            DiscordMember user = ctx.Member;
            DiscordMember bot = await ShimaChecks.GetBotMemberAsync(ctx);
            if (user == null || bot == null)
            {
                return "";
            }

            bool userSuccess = ShimaChecks.IsServerOwner(ctx) ||
                ShimaChecks.HasPermission(user, ctx.Channel, attribute.permission);
            bool botSuccess = ShimaChecks.HasPermission(bot, ctx.Channel, attribute.permission);

            string failMessage = "";
            if (!userSuccess)
            {
                failMessage += ShimaChecks.MissingPermissionMessage(user, attribute.permission) + "\n";
            }
            if (!botSuccess)
            {
                failMessage += ShimaChecks.MissingPermissionMessage(bot, attribute.permission);
            }

            return userSuccess && botSuccess ? null : failMessage.TrimEnd();
        }
    }
}
