using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using System;
using System.Threading.Tasks;

namespace Shimakaze.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    class RequirePermissionsAttribute : SlashCheckBaseAttribute
    {
        public DiscordPermission permission;

        public RequirePermissionsAttribute(DiscordPermission permission)
        {
            this.permission = permission;
        }

        public override async Task<bool> ExecuteChecksAsync(InteractionContext ctx)
        {
            CannotBeUsedInDMAttribute checkDM = new CannotBeUsedInDMAttribute();
            if (!await checkDM.ExecuteChecksAsync(ctx))
            {
                return false;
            }

            var user = ctx.Member;
            if (user == null)
            {
                return false;
            }
            var pUser = user.PermissionsIn(ctx.Channel);

            var bot = await ctx.Guild.GetMemberAsync(ctx.Client.CurrentUser.Id).ConfigureAwait(false);
            if (bot == null)
            {
                return false;
            }
          
            var pBot = bot.PermissionsIn(ctx.Channel);

            var userSuccess = user.IsOwner ||
                        (pUser.HasPermission(DiscordPermission.Administrator) || pUser.HasPermission(permission));
            var botSuccess = pBot.HasPermission(DiscordPermission.Administrator) || pBot.HasPermission(permission);

            string failMessage = "";
            if (!userSuccess)
            {
                failMessage += $"**Permissions missing for {user.DisplayName}:** " +
                    $"{permission.ToStringFast()}\n";
            }
            if (!botSuccess)
            {
                failMessage += $"**Permissions missing for {bot.DisplayName}:** " +
                    $"{permission.ToStringFast()}";
            }

            if (!string.IsNullOrWhiteSpace(failMessage)) await SCTX.RespondSanitizedAsync(ctx, failMessage);
            return userSuccess && botSuccess;
        }
    }
}
