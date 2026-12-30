#pragma warning disable CS1998 // Checks are async for consistency, even when they never await.
using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireLevelAttribute : ContextCheckAttribute
    {
        public int level;
        public string failMessage;

        public RequireLevelAttribute(int level = 1, string failMessage = "")
        {
            this.level = level;
            this.failMessage = failMessage;
        }
    }

    class RequireLevelCheck : IContextCheck<RequireLevelAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequireLevelAttribute attribute, CommandContext ctx)
        {
            if (ctx.Client.CurrentApplication == null)
            {
                return "";
            }

            if (ShimaChecks.IsShimaTeam(ctx))
            {
                return null;
            }

            var userLevel = ctx.Member != null ?
                UserLevels.GetMemberLevel(ctx.Member) :
                UserLevels.GetLevel(ctx.User.Id, ctx.Guild?.Id ?? ShimaConsts.GlobalLevelGuild);

            if (ShimaChecks.IsServerOwner(ctx) && userLevel < (int)ShimaConsts.UserPermissionLevel.DEFAULT_SERVER_OWNER)
            {
                userLevel = (int)ShimaConsts.UserPermissionLevel.DEFAULT_SERVER_OWNER;
            }

            return userLevel < attribute.level ? attribute.failMessage ?? "" : null;
        }
    }
}
