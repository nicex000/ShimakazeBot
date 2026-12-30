using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using Shimakaze.Attributes;

namespace Shimakaze
{
    class CustomizationCommands
    {
        [Command("streamrole")]
        [Description("Sets or removes the role given to members while they're streaming.")]
        [RequireAdmin]
        public async Task SetStreamingRole(CommandContext ctx,
            [Parameter("role")][Description("The streaming role, leave empty to remove the configuration")]
                DiscordRole role = null)
        {
            if (role == null)
            {
                if (ShimakazeBot.StreamingEnabledGuilds.ContainsKey(ctx.Guild.Id))
                {
                    ShimakazeBot.StreamingEnabledGuilds.Remove(ctx.Guild.Id);
                    ShimakazeBot.DbCtx.StreamingGuild.RemoveRange(
                        ShimakazeBot.DbCtx.StreamingGuild.AsQueryable().Where(g => g.GuildId == ctx.Guild.Id));
                    await ShimakazeBot.DbCtx.SaveChangesAsync();
                    await CTX.RespondSanitizedAsync(ctx, "Streaming role configuration removed.");
                }
                else
                {
                    await CTX.RespondSanitizedAsync(ctx, "No configuration to remove.");
                }
                return;
            }

            if (ShimakazeBot.StreamingEnabledGuilds.ContainsKey(ctx.Guild.Id))
            {
                ShimakazeBot.StreamingEnabledGuilds[ctx.Guild.Id] = role.Id;
                var streamingGuild = ShimakazeBot.DbCtx.StreamingGuild.First(g => g.GuildId == ctx.Guild.Id);
                streamingGuild.RoleId = role.Id;
                ShimakazeBot.DbCtx.StreamingGuild.Update(streamingGuild);
                await CTX.RespondSanitizedAsync(ctx,
                    $"Streaming role configuration updated with role **{role.Name}**.");
            }
            else
            {
                ShimakazeBot.StreamingEnabledGuilds.Add(ctx.Guild.Id, role.Id);
                await ShimakazeBot.DbCtx.StreamingGuild.AddAsync(
                    new StreamingGuild { GuildId = ctx.Guild.Id, RoleId = role.Id });
                await CTX.RespondSanitizedAsync(ctx, $"Streaming role configuration added with role **{role.Name}**.");
            }
            await ShimakazeBot.DbCtx.SaveChangesAsync();
        }

        // #OldShimaPrefix
        // [Command("cprefix")]
        // [Description("Changes the prefix.")]
        // [RequireAdmin("Only a server admin can change the prefix.")]
        // public async Task CustomizePrefix(CommandContext ctx, [RemainingText] string newPrefix)
        // {
        //     if (ShimakazeBot.CustomPrefixes.ContainsKey(ctx.Guild.Id) || newPrefix == ShimakazeBot.DefaultPrefix)
        //     {
        //         if (string.IsNullOrWhiteSpace(newPrefix) || newPrefix == ShimakazeBot.DefaultPrefix)
        //         {
        //             ShimakazeBot.CustomPrefixes.Remove(ctx.Guild.Id);
        //             ShimakazeBot.DbCtx.GuildPrefix.RemoveRange(
        //                 ShimakazeBot.DbCtx.GuildPrefix.AsQueryable().Where(p => p.GuildId == ctx.Guild.Id));
        //             await ShimakazeBot.DbCtx.SaveChangesAsync();
        //             await CTX.RespondSanitizedAsync(ctx, $"Prefix reset to default: **{ShimakazeBot.DefaultPrefix}**");
        //         }
        //         else
        //         {
        //             ShimakazeBot.CustomPrefixes[ctx.Guild.Id] = newPrefix;
        //             var guildPrefix = ShimakazeBot.DbCtx.GuildPrefix.First(p => p.GuildId == ctx.Guild.Id);
        //             guildPrefix.Prefix = newPrefix;
        //             ShimakazeBot.DbCtx.GuildPrefix.Update(guildPrefix);
        //             await ShimakazeBot.DbCtx.SaveChangesAsync();
        //             await CTX.RespondSanitizedAsync(ctx, $"Prefix updated to: **{newPrefix}**");
        //         }
        //     }
        //     else
        //     {
        //         if (string.IsNullOrWhiteSpace(newPrefix))
        //         {
        //             await CTX.RespondSanitizedAsync(ctx,
        //                 $"Default prefix is: **{ShimakazeBot.DefaultPrefix}**\nProvide a prefix to change it.");
        //         }
        //         else
        //         {
        //             ShimakazeBot.CustomPrefixes.Add(ctx.Guild.Id, newPrefix);
        //             await ShimakazeBot.DbCtx.GuildPrefix.AddAsync(
        //                 new GuildPrefix { GuildId = ctx.Guild.Id, Prefix = newPrefix });
        //             await ShimakazeBot.DbCtx.SaveChangesAsync();
        //             await CTX.RespondSanitizedAsync(ctx, $"Prefix updated to: **{newPrefix}**");
        //         }
        //     }
        // }

        [Command("setlevel")]
        [Description("Sets the access level of users or roles on this server.")]
        [CannotBeUsedInDM]
        [RequireLevel(3, "You need a higher level to set levels.")]
        public async Task SetMemberLevel(CommandContext ctx,
            [Parameter("level")][Description("The level to set")] int level,
            [Parameter("targets")][Description("Users and roles to set it for (mentions or user IDs)")]
                string targets)
        {
            int requesterLevel = UserLevels.GetLevel(ctx.User.Id, ctx.Guild.Id);

            if (level >= requesterLevel)
            {
                await CTX.RespondSanitizedAsync(ctx, "You cannot assign a level higher than your own");
                return;
            }

            Dictionary<ulong, bool> idList = PrepareUserIdList(targets);

            Utils.GetRoleIdsFromText(targets).ForEach(roleId =>
            {
                if (!idList.ContainsKey(roleId)) idList.Add(roleId, true);
            });

            await SetLevelsFromList(ctx, idList, level, requesterLevel);
        }

        [Command("setgloballevel")]
        [Description("Sets the access level of users.")]
        [RequireShimaTeam]
        public async Task SetGlobalLevel(CommandContext ctx,
            [Parameter("level")][Description("The level to set")] int level,
            [Parameter("users")][Description("Users to set it for (mentions or user IDs)")] string users)
        {
            await SetLevelsFromList(ctx, PrepareUserIdList(users),
                level, (int)ShimaConsts.UserPermissionLevel.SHIMA_TEAM);
        }

        [Command("setselfassign")]
        [Description("Sets or removes the highest role members can assign to themselves.")]
        [RequireAdmin]
        public async Task SetSelfAssign(CommandContext ctx,
            [Parameter("role")][Description("Roles below this one can be self-assigned")] DiscordRole role = null,
            [Parameter("disable")][Description("Disable self-assigning roles completely")] bool disable = false)
        {
            //specific case for disabling self assign
            if (disable)
            {
                if (ShimakazeBot.SelfAssignRoleLimit.ContainsKey(ctx.Guild.Id))
                {
                    ShimakazeBot.SelfAssignRoleLimit[ctx.Guild.Id] = 0;
                    var guildSelfAssign = ShimakazeBot.DbCtx.GuildSelfAssign.First(p => p.GuildId == ctx.Guild.Id);
                    guildSelfAssign.RoleId = 0;
                    ShimakazeBot.DbCtx.GuildSelfAssign.Update(guildSelfAssign);
                    await CTX.RespondSanitizedAsync(ctx,
                        $"Successfully updated the configuration to disable self assigning roles.");
                }
                else
                {
                    ShimakazeBot.SelfAssignRoleLimit.Add(ctx.Guild.Id, 0);
                    await ShimakazeBot.DbCtx.GuildSelfAssign.AddAsync(
                        new GuildSelfAssign { GuildId = ctx.Guild.Id, RoleId = 0 });
                    await CTX.RespondSanitizedAsync(ctx,
                        $"Successfully added the configuration to disable self assigning roles.");
                }
                await ShimakazeBot.DbCtx.SaveChangesAsync();
                return;
            }

            // removes config
            if (role == null)
            {
                if (ShimakazeBot.SelfAssignRoleLimit.ContainsKey(ctx.Guild.Id))
                {
                    ShimakazeBot.SelfAssignRoleLimit.Remove(ctx.Guild.Id);
                    ShimakazeBot.DbCtx.GuildSelfAssign.RemoveRange(
                        ShimakazeBot.DbCtx.GuildSelfAssign.AsQueryable().Where(p => p.GuildId == ctx.Guild.Id));
                    await ShimakazeBot.DbCtx.SaveChangesAsync();
                    await CTX.RespondSanitizedAsync(ctx, "Successfully removed the configuration.");
                }
                else
                {
                    await CTX.RespondSanitizedAsync(ctx, "No configuration to remove.");
                }
                return;
            }

            if (role.Id == ctx.Guild.EveryoneRole.Id)
            {
                await CTX.RespondSanitizedAsync(ctx, $"You cannot set the self assign limit to {role.Mention}.", null, null, true);
                return;
            }

            if (ShimakazeBot.SelfAssignRoleLimit.ContainsKey(ctx.Guild.Id))
            {
                ShimakazeBot.SelfAssignRoleLimit[ctx.Guild.Id] = role.Id;
                var guildSelfAssign = ShimakazeBot.DbCtx.GuildSelfAssign.First(p => p.GuildId == ctx.Guild.Id);
                guildSelfAssign.RoleId = role.Id;
                ShimakazeBot.DbCtx.GuildSelfAssign.Update(guildSelfAssign);
                await CTX.RespondSanitizedAsync(ctx,
                    $"Successfully updated the configuration to use role **{role.Mention}**.", null, null, false);
            }
            else
            {
                ShimakazeBot.SelfAssignRoleLimit.Add(ctx.Guild.Id, role.Id);
                await ShimakazeBot.DbCtx.GuildSelfAssign.AddAsync(
                    new GuildSelfAssign { GuildId = ctx.Guild.Id, RoleId = role.Id });
                await CTX.RespondSanitizedAsync(ctx,
                    $"Successfully added the configuration with role **{role.Mention}**.", null, null, false);
            }
            await ShimakazeBot.DbCtx.SaveChangesAsync();
        }

        /// <summary>
        /// User mentions and plain IDs from the text, all marked as not being roles.
        /// </summary>
        private Dictionary<ulong, bool> PrepareUserIdList(string text)
        {
            Dictionary<ulong, bool> idList = new Dictionary<ulong, bool>();
            Utils.GetUserIdsFromText(text).ForEach(userId =>
            {
                if (!idList.ContainsKey(userId))
                {
                    idList.Add(userId, false);
                }
            });

            return idList;
        }

        private async Task SetLevelsFromList(CommandContext ctx, Dictionary<ulong, bool> idList, int level,
            int requesterLevel)
        {
            if (idList.Count == 0)
            {
                await CTX.RespondSanitizedAsync(ctx, "Please mention or type the IDs to set the level for.");
                return;
            }

            List<ulong> failedIDs = new List<ulong>();
            bool isGlobal = requesterLevel == (int)ShimaConsts.UserPermissionLevel.SHIMA_TEAM;

            foreach (var item in idList)
            {
                if (isGlobal || UserLevels.GetLevel(item.Key, ctx.Guild.Id) < requesterLevel)
                {
                    if (!await UserLevels.SetLevel(item.Key, ctx.Guild.Id, item.Value, level))
                    {
                        failedIDs.Add(item.Key);
                    }
                }
            }

            string response = $"Successfully assigned level to {idList.Count() - failedIDs.Count()} IDs";
            if (failedIDs.Count() > 0)
            {
                response += $"\nFailed to assign level to: {string.Join(", ", failedIDs)}";
            }

            await CTX.RespondSanitizedAsync(ctx, response);
        }
    }
}
