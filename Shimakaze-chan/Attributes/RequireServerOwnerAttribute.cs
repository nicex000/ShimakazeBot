#pragma warning disable CS1998 // Checks are async for consistency, even when they never await.
using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireServerOwnerAttribute : ContextCheckAttribute
    {
        public string failMessage;

        public RequireServerOwnerAttribute(string failMessage = ShimaChecks.ServerOwnerMessage)
        {
            this.failMessage = failMessage;
        }
    }

    class RequireServerOwnerCheck : IContextCheck<RequireServerOwnerAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequireServerOwnerAttribute attribute, CommandContext ctx)
        {
            string dmResult = ShimaChecks.CheckNotDM(ctx);
            if (dmResult != null)
            {
                return dmResult;
            }

            if (ctx.Client.CurrentApplication == null)
            {
                return ShimaChecks.IsBotItself(ctx) ? null : "";
            }

            bool success = ShimaChecks.IsServerOwner(ctx) || ShimaChecks.IsShimaTeam(ctx);
            return success ? null : attribute.failMessage ?? "";
        }
    }
}
