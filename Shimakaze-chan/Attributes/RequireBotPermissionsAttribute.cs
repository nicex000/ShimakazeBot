using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireBotPermissionsAttribute : ContextCheckAttribute
    {
        public DiscordPermission permission;
        public string failMessage;

        public RequireBotPermissionsAttribute(DiscordPermission permission, string failMessage = "")
        {
            this.permission = permission;
            this.failMessage = failMessage;
        }
    }

    class RequireBotPermissionsCheck : IContextCheck<RequireBotPermissionsAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequireBotPermissionsAttribute attribute, CommandContext ctx)
        {
            string dmResult = ShimaChecks.CheckNotDM(ctx);
            if (dmResult != null)
            {
                return dmResult;
            }

            DiscordMember bot = await ShimaChecks.GetBotMemberAsync(ctx);
            if (bot == null)
            {
                return "";
            }

            if (ShimaChecks.HasPermission(bot, ctx.Channel, attribute.permission))
            {
                return null;
            }

            return string.IsNullOrWhiteSpace(attribute.failMessage) ?
                ShimaChecks.MissingPermissionMessage(bot, attribute.permission) :
                attribute.failMessage;
        }
    }
}
