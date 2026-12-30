#pragma warning disable CS1998 // Checks are async for consistency, even when they never await.
using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireAdminAttribute : ContextCheckAttribute
    {
        public string failMessage;
        public bool skipDMMessage;

        public RequireAdminAttribute(string failMessage = ShimaChecks.AdminMessage, bool skipDMMessage = false)
        {
            this.failMessage = failMessage;
            this.skipDMMessage = skipDMMessage;
        }
    }

    class RequireAdminCheck : IContextCheck<RequireAdminAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(RequireAdminAttribute attribute, CommandContext ctx)
        {
            string dmResult = ShimaChecks.CheckNotDM(ctx, attribute.skipDMMessage ? "" : ShimaChecks.DMMessage);
            if (dmResult != null)
            {
                return dmResult;
            }

            return ShimaChecks.IsAdmin(ctx) ? null : attribute.failMessage ?? "";
        }
    }
}
