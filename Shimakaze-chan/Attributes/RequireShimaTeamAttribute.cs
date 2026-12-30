#pragma warning disable CS1998 // Checks are async for consistency, even when they never await.
using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireShimaTeamAttribute : ContextCheckAttribute
    {
        public string failMessage;

        public RequireShimaTeamAttribute(string failMessage = ShimaChecks.ShimaTeamMessage)
        {
            this.failMessage = failMessage;
        }
    }

    class RequireShimaTeamCheck : IContextCheck<RequireShimaTeamAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequireShimaTeamAttribute attribute, CommandContext ctx)
        {
            if (ctx.Client.CurrentApplication == null)
            {
                return ShimaChecks.IsBotItself(ctx) ? null : "";
            }

            return ShimaChecks.IsShimaTeam(ctx) ? null : attribute.failMessage ?? "";
        }
    }
}
