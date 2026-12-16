using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using System;
using System.Threading.Tasks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequireBotPermissionsAttribute : SlashCheckBaseAttribute
    {
        public DiscordPermission permission;
        public string failMessage;

        public RequireBotPermissionsAttribute(DiscordPermission permission, string failMessage = "")
        {
            this.permission = permission;
            this.failMessage = failMessage;
        }

        public override async Task<bool> ExecuteChecksAsync(InteractionContext ctx)
        {
            CannotBeUsedInDMAttribute checkDM = new CannotBeUsedInDMAttribute();
            if (!await checkDM.ExecuteChecksAsync(ctx))
            {
                return false;
            }

            var bot = await ctx.Guild.GetMemberAsync(ctx.Client.CurrentUser.Id).ConfigureAwait(false);
            if (bot == null)
            {
                return false;
            }

            var pBot = bot.PermissionsIn(ctx.Channel);
            var botSuccess = pBot.HasPermission(DiscordPermission.Administrator) || pBot.HasPermission(permission);

            if (!botSuccess && string.IsNullOrWhiteSpace(failMessage))
            {
                failMessage = $"**Permissions missing for {bot.DisplayName}:** " +
                    $"{permission.ToStringFast()}";
            }

            if (!botSuccess) await SCTX.RespondSanitizedAsync(ctx, failMessage);
            return botSuccess;
        }
    }
}
