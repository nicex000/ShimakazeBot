#pragma warning disable CS1998 // Checks are async for consistency, even when they never await.
using System;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class CannotBeUsedInDMAttribute : ContextCheckAttribute
    {
        public string failMessage;

        public CannotBeUsedInDMAttribute(string failMessage = ShimaChecks.DMMessage)
        {
            this.failMessage = failMessage;
        }
    }

    class CannotBeUsedInDMCheck : IContextCheck<CannotBeUsedInDMAttribute>
    {
        public async ValueTask<string> ExecuteCheckAsync(CannotBeUsedInDMAttribute attribute, CommandContext ctx)
        {
            return ShimaChecks.CheckNotDM(ctx, attribute.failMessage);
        }
    }
}
