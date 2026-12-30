using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ArgumentModifiers;
using DSharpPlus.Entities;
using DSharpPlus.Exceptions;
using Shimakaze.Attributes;

namespace Shimakaze
{
    class ManagementCommands
    {
        [Command("shimasay")]
        [Description(":)")]
        [RequireShimaTeam]
        public async Task ShimaSay(CommandContext ctx,
            [Parameter("ch")][Description(":)")][ChannelTypes(DiscordChannelType.Text)] DiscordChannel channel = null,
            [Parameter("message")][Description(":)")] string fullMessage = "")
        {
            if (fullMessage.Length == 0)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    channel == null ? "Please write the guild, channel and message" : "Please write the message");
                return;
            }

            DiscordGuild guild = null;
            string message = "";

            if (channel == null)
            {
                if (!ExtractFromFullMessage(fullMessage, out guild, out channel, out message, out var errorMessage))
                {
                    await CTX.RespondSanitizedAsync(ctx, errorMessage);
                    return;
                }
            }
            else
            {
                guild = channel.Guild;
                message = fullMessage;
            }

            // send message
            await CTX.SendSanitizedMessageAsync(channel, message);

            if (guild == null && string.IsNullOrWhiteSpace(channel.Name))
                await CTX.RespondSanitizedAsync(ctx, $"_{message}_ sent in **DM**");
            else
                await CTX.RespondSanitizedAsync(ctx, $"_{message}_ sent to **{channel.Name}** in **{guild.Name}**");
        }

        public bool ExtractFromFullMessage(string fullMessage,
            out DiscordGuild guild, out DiscordChannel channel, out string message, out string errorMessage)
        {
            string[] idArray = fullMessage.Split(" ");
            int channelIndex = fullMessage.IndexOf("#");

            guild = null;
            channel = null;
            message = "";
            errorMessage = "";

            // get guild
            ulong guildId = 0;
            if (!ulong.TryParse(idArray[0], out guildId))
            {
                if (channelIndex <= 0)
                {
                    errorMessage = "Please **ALSO** write the channel and text, or use IDs for both guild and channel." +
                                   "\nDon't forget the **#** on the channel name!";
                    return false;
                }

                string guildName = fullMessage.Substring(0, channelIndex - 1);
                if (guildName[guildName.Length - 1] == ' ') //fixes channel mentions
                {
                    guildName = guildName.Substring(0, guildName.Length - 1);
                }

                guild = ShimakazeBot.Client.Guilds.Values.ToList().FirstOrDefault(item => item.Name == guildName);
                if (guild == null)
                {
                    errorMessage = $"Guild **{guildName}** not found!";
                    return false;
                }
            }
            if (guild == null)
            {
                if (guildId == 0)
                {
                    errorMessage = $"Guild ID **{guildId}** is not a valid ID!";
                    return false;
                }
                else
                {
                    guild = ShimakazeBot.Client.Guilds.Values.ToList().FirstOrDefault(item => item.Id == guildId);
                    if (guild == null)
                    {
                        errorMessage = $"Guild with ID **{guildId}** not found!";
                        return false;
                    }
                }
            }

            // remove the guild
            if (channelIndex > 0)
            {
                idArray = fullMessage.Substring(channelIndex + 1).Split(" ");
            }
            else
            {
                idArray = idArray.Skip(1).ToArray();
            }

            // get channel
            ulong channelId = 0;
            // a channel mention (<#id>) leaves "id>" once everything up to the # is cut off
            if (channelIndex > 0 && idArray[0].EndsWith(">") &&
                ulong.TryParse(idArray[0].TrimEnd('>'), out channelId))
            { }
            else if (!ulong.TryParse(idArray[0], out channelId) && channelIndex > 0)
            {
                channel = guild.Channels.Values.ToList().FirstOrDefault(item => item.Name == idArray[0]);
                if (channel == null)
                {
                    errorMessage = $"Channel **{idArray[0]}** not found in **{guild.Name}**!";
                    return false;
                }
            }
            if (channel == null)
            {
                if (channelId == 0)
                {
                    errorMessage = $"Channel ID **{channelId}** is not a valid ID!";
                    return false;
                }
                else
                {
                    channel = guild.Channels.Values.ToList().FirstOrDefault(item => item.Id == channelId);
                    if (channel == null)
                    {
                        errorMessage = $"Channel with ID **{channelId}** not found in **{guild.Name}**!";
                        return false;
                    }
                }
            }

            // remove the channel
            idArray = idArray.Skip(1).ToArray();
            if (idArray.Length == 0)
            {
                errorMessage = "Please **ALSO** write the message";
                return false;
            }

            // get message
            message = string.Join(" ", idArray);
            return true;
        }

        [Command("addrole")]
        [Description("Give yourself one of the self assignable roles")]
        [RequireBotPermissions(DiscordPermission.ManageRoles, "I don't have enough permissions to do this!")]
        public async Task AddRole(CommandContext ctx, [Parameter("role")][Description("The role to add")] DiscordRole role)
        {
            await SetRole(ctx, role);
        }

        [Command("removerole")]
        [Description("Remove one of the self assignable role from yourself")]
        [RequireBotPermissions(DiscordPermission.ManageRoles, "I don't have enough permissions to do this!")]
        public async Task RemoveRole(CommandContext ctx, [Parameter("role")][Description("The role to remove")] DiscordRole role)
        {
            await SetRole(ctx, role, false);
        }

        [Command("purge")]
        [Description("Deletes recent messages, optionally only from specific users.")]
        [RequirePermissions(DiscordPermission.ManageMessages)]
        public async Task Purge(CommandContext ctx,
            [Parameter("amount")][Description("How many messages to delete (1-100)")] int purgeAmount,
            [Parameter("users")][Description("Only delete messages from these users (mentions or IDs)")]
                string users = null)
        {
            List<ulong> usersToPurge = Utils.GetUserIdsFromText(users);
            string usersToPurgeString = "";
            foreach (var id in usersToPurge)
            {
                if (ctx.Guild.Members.ContainsKey(id))
                {
                    usersToPurgeString += ctx.Guild.Members[id].DisplayName;
                }
                else
                {
                    await CTX.RespondSanitizedAsync(ctx, $"Unable to find member with ID {id}");
                    return;
                }
            }

            if (purgeAmount <= 0)
            {
                await CTX.RespondSanitizedAsync(ctx, $"{purgeAmount} is not a valid number between 1 and 100.");
                return;
            }
            else if (purgeAmount > 100)
            {
                await CTX.RespondSanitizedAsync(ctx, "I can only remove up to 100 messages at a time.");
                return;
            }

            // ephemeral, so the "thinking..." response isn't a channel message that could get purged
            await CTX.DeferAsync(ctx, true);

            List<DiscordMessage> messagesToDelete = new List<DiscordMessage>();
            if (usersToPurge.Count > 0)
            {
                List<DiscordMessage> readMessages = await ctx.Channel.GetMessagesAsync(
                    ShimaConsts.MaxMessageHistoryLoadCount).ToListAsync();
                while (true)
                {
                    foreach (var message in readMessages.Where(message => usersToPurge.Contains(message.Author.Id)))
                    {
                        messagesToDelete.Add(message);
                        if (messagesToDelete.Count == purgeAmount)
                        {
                            break;
                        }
                    }

                    if (readMessages.Count < ShimaConsts.MaxMessageHistoryLoadCount ||
                        messagesToDelete.Count >= purgeAmount)
                    {
                        break;
                    }

                    readMessages = await ctx.Channel.GetMessagesBeforeAsync(
                        readMessages.Last().Id, ShimaConsts.MaxMessageHistoryLoadCount).ToListAsync();
                }
            }
            else
            {
                messagesToDelete = await ctx.Channel.GetMessagesAsync(purgeAmount).ToListAsync();
            }

            try
            {
                await ctx.Channel.DeleteMessagesAsync(messagesToDelete);
            }
            catch (Exception ex)
            {
                await CTX.RespondSanitizedAsync(ctx, $"Failed to delete the messages, reason:\n{ex.Message}");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, $"Successfully purged **{messagesToDelete.Count}** messages" +
                (usersToPurge.Count > 0 ? $" from **{usersToPurgeString}**" : ""));
        }

        [Command("warn")]
        [Description("Adds a warning to a user.")]
        [RequireAdmin]
        public async Task Warn(CommandContext ctx,
            [Parameter("user")][Description("Who to warn (pick, mention or paste a user ID)")] DiscordUser user,
            [Parameter("message")][Description("The warning message")] string message = "")
        {
            await ModerateUser(ctx, user, message, ShimaConsts.ModerationType.WARN);
        }

        [Command("kick")]
        [Description("Kicks a member from the server.")]
        [RequireAdmin]
        public async Task Kick(CommandContext ctx,
            [Parameter("user")][Description("Who to kick (pick, mention or paste a user ID)")] DiscordUser user,
            [Parameter("reason")][Description("Why they're being kicked")] string reason = "")
        {
            await ModerateUser(ctx, user, reason, ShimaConsts.ModerationType.KICK);
        }

        [Command("ban")]
        [Description("Bans a user from the server, even if they aren't on it.")]
        [RequireAdmin]
        public async Task Ban(CommandContext ctx,
            [Parameter("user")][Description("Who to ban (pick, mention or paste a user ID, works for non-members too)")] DiscordUser user,
            [Parameter("reason")][Description("Why they're being banned")] string reason = "")
        {
            await ModerateUser(ctx, user, reason, ShimaConsts.ModerationType.BAN);
        }

        [Command("removewarn")]
        [Description("Removes all warnings of a user, or a single warning by its ID.")]
        [RequireAdmin]
        public async Task RemoveWarn(CommandContext ctx,
            [Parameter("user")][Description("Remove all warnings of this user (pick, mention or paste a user ID)")] DiscordUser user = null,
            [Parameter("warn_id")][Description("Remove only the warning with this ID")] int warnId = 0)
        {
            if (user != null)
            {
                string displayName = GetDisplayName(user, await GetMemberOrNullAsync(ctx.Guild, user.Id));
                ShimakazeBot.DbCtx.GuildWarn.RemoveRange(ShimakazeBot.DbCtx.GuildWarn.AsQueryable().Where(g =>
                    g.UserId == user.Id && g.GuildId == ctx.Guild.Id));
                await ShimakazeBot.DbCtx.SaveChangesAsync();

                await CTX.RespondSanitizedAsync(ctx, $"Successfully removed all warnings for **{displayName}**.", null, null, true);
                return;
            }

            if (warnId <= 0)
            {
                await CTX.RespondSanitizedAsync(ctx, "Please provide a user or a warn ID.", null, null, true);
                return;
            }

            GuildWarn warn = await ShimakazeBot.DbCtx.GuildWarn.FindAsync(warnId);
            if (warn == null)
            {
                await CTX.RespondSanitizedAsync(ctx, $"Unable to find warning with ID **{warnId}**", null, null, true);
                return;
            }
            else if (warn.GuildId != ctx.Guild.Id && !ShimaChecks.IsShimaTeam(ctx))
            {
                await CTX.RespondSanitizedAsync(ctx, $"Unable to find warning with ID **{warnId}** on this server.", null, null, true);
                return;
            }

            ShimakazeBot.DbCtx.GuildWarn.Remove(warn);
            await ShimakazeBot.DbCtx.SaveChangesAsync();
            await CTX.RespondSanitizedAsync(ctx, $"Successfully removed warning with ID **{warnId}**", null, null, true);
        }

        [Command("warns")]
        [Description("Shows the warnings of a user (yourself by default), or a single warning by its ID.")]
        [CannotBeUsedInDM]
        public async Task Warns(CommandContext ctx,
            [Parameter("user")][Description("Whose warnings to show (pick, mention or paste a user ID)")] DiscordUser user = null,
            [Parameter("warn_id")][Description("Show only the warning with this ID")] int warnId = 0)
        {
            const string notAdminMessage = "Only server admins are allowed to view warnings of other users.";

            if (warnId > 0 && user == null)
            {
                GuildWarn warn = await ShimakazeBot.DbCtx.GuildWarn.FindAsync(warnId);
                if (warn?.UserId != ctx.User.Id && !ShimaChecks.IsAdmin(ctx))
                {
                    await CTX.RespondSanitizedAsync(ctx, notAdminMessage, null, null, true);
                    return;
                }
                if (warn == null)
                {
                    await CTX.RespondSanitizedAsync(ctx, $"Unable to find warning with ID **{warnId}**", null, null, true);
                    return;
                }
                if (warn.GuildId != ctx.Guild.Id && !ShimaChecks.IsShimaTeam(ctx))
                {
                    await CTX.RespondSanitizedAsync(ctx, $"Unable to find warning with ID **{warnId}** on this server.", null, null, true);
                    return;
                }

                await CTX.RespondSanitizedAsync(ctx, $"{warn.TimeStamp} - {warn.WarnMessage}", null, null, true);
                return;
            }

            user ??= ctx.User;
            ulong userId = user.Id;
            if (userId != ctx.User.Id && !ShimaChecks.IsAdmin(ctx))
            {
                await CTX.RespondSanitizedAsync(ctx, notAdminMessage, null, null, true);
                return;
            }

            // null if they left the server, their warnings are still there
            DiscordMember member = await GetMemberOrNullAsync(ctx.Guild, userId);
            string displayName = GetDisplayName(user, member);
            DiscordEmbedBuilder warnEmbed = Utils.BaseEmbedBuilder(ctx,
                $"Warnings for {displayName} ({userId})",
                (member ?? user).AvatarUrl,
                null, member?.Color.PrimaryColor);

            var warns = ShimakazeBot.DbCtx.GuildWarn.AsQueryable().Where(g =>
                    g.UserId == userId && g.GuildId == ctx.Guild.Id
                ).ToList();

            if (warns.Count == 0)
            {
                warnEmbed.WithDescription($"{displayName} has no warnings.");
            }
            else
            {
                warns.ForEach(item => warnEmbed.AddField($"#{item.Id} - {item.TimeStamp}",
                    string.IsNullOrWhiteSpace(item.WarnMessage) ? "*No message.*" :
                    item.WarnMessage.Length > 1024 ? $"{item.WarnMessage.Substring(0, 1021)}..." : item.WarnMessage));
            }

            await CTX.RespondSanitizedAsync(ctx, null, warnEmbed, null, true);
        }

        [Command("setnickname")]
        [Description("Changes my nickname on this server. Leave empty to remove it.")]
        [RequireBotPermissions(DiscordPermission.ChangeNickname, "The server won't let me change my nickname :(")]
        [RequireAdmin("Only a server admin can use this command.", true)]
        public async Task SetNickname(CommandContext ctx,
            [Parameter("nickname")][Description("My new nickname")] string nickname = null)
        {
            var bot = await ctx.Guild.GetMemberAsync(ctx.Client.CurrentUser.Id);
            await bot.ModifyAsync((member) => member.Nickname = nickname);
            await CTX.RespondSanitizedAsync(ctx, "Nickname " + (string.IsNullOrWhiteSpace(nickname) ?
                $"removed.": $"changed to **{nickname}**."));
        }

        [Command("leave_server")]
        [Description("Makes me leave this server.")]
        [RequireAdmin]
        public async Task LeaveServer(CommandContext ctx)
        {
            if (!ShimaChecks.IsShimaTeam(ctx))
            {
                await CTX.RespondSanitizedAsync(ctx,
                    "Ok, I understand... I'm no longer wanted here. I'm sorry 😢\n*Runs away*");
            }
            else
            {
                await CTX.RespondSanitizedAsync(ctx, $"Leaving **{ctx.Guild.Name}**.", null, null, true);
            }
            ShimakazeBot.SendToDebugRoom(
                $"Left **{ctx.Guild.Name}** ({ctx.Guild.Id}). Triggered by **{ctx.User.Username}** ({ctx.User.Id})");

            await ctx.Guild.LeaveAsync();
        }

        private async Task SetRole(CommandContext ctx, DiscordRole role, bool assign = true)
        {
            int selfAssignLimit = -1;
            if (ShimakazeBot.SelfAssignRoleLimit.ContainsKey(ctx.Guild.Id))
            {
                if (ctx.Guild.Roles.ContainsKey(ShimakazeBot.SelfAssignRoleLimit[ctx.Guild.Id]))
                {
                    selfAssignLimit = ctx.Guild.Roles[ShimakazeBot.SelfAssignRoleLimit[ctx.Guild.Id]].Position;
                }
                else
                {
                    await CTX.RespondSanitizedAsync(ctx, "Self assignable role isn't properly set up. " +
                        "Please contact an Admin to reset it in the customization command.");
                    return;
                }
            }

            if (selfAssignLimit == -1)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    $"I am not allowed to {(assign ? "assign" : "unassign")} roles on this server. " +
                    $"Please contact an Admin to {(assign ? "add" : "remove")} your role.");
                return;
            }

            int highestRolePos = ctx.Guild.Members[ShimakazeBot.Client.CurrentUser.Id].Roles.
                OrderByDescending(role => role.Position).First().Position;

            string responseString = "";

            if (role != null)
            {
                if (role.Id == ctx.Guild.EveryoneRole.Id)
                {
                    responseString += $"**{role.Mention}** can't be {(assign ? "assigned" : "removed")}";
                }
                else if (selfAssignLimit > 0 && role.Position >= selfAssignLimit)
                {
                    responseString += $"**{role.Mention}** is not a self-assignable role\n";
                }
                else if (role.Position >= highestRolePos)
                {
                    responseString += $"**{role.Mention}** is too high for me to reach\n";
                }
                else
                {
                    try
                    {
                        if (assign)
                        {
                            await ctx.Member.GrantRoleAsync(role);
                        }
                        else
                        {
                            await ctx.Member.RevokeRoleAsync(role);
                        }
                        responseString += $"**{role.Mention}** was successfully " +
                            $"{(assign ? "assigned to" : "removed from")} **{ctx.Member.Mention}**";
                    }
                    catch
                    {
                        responseString += $"Failed to {(assign ? "assign" : "remove")} role **{role.Mention}** " +
                            $"{(assign ? "to" : "from")} **{ctx.Member.Mention}**";
                    }
                }
            }
            else
            {
                responseString += "Please provide a role.";
            }

            await CTX.RespondSanitizedAsync(ctx, responseString, null, [], true);
        }

        private static async Task<DiscordMember> GetMemberOrNullAsync(DiscordGuild guild, ulong userId)
        {
            try
            {
                return await guild.GetMemberAsync(userId);
            }
            catch (NotFoundException)
            {
                return null;
            }
        }

        private static string GetDisplayName(DiscordUser user, DiscordMember member)
        {
            return member?.DisplayName ?? user.GlobalName ?? user.Username;
        }

        private async Task ModerateUser(CommandContext ctx, DiscordUser user, string message,
            ShimaConsts.ModerationType type)
        {
            if (user == null)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    $"Please pick, mention or type a user ID to {type.ToString().ToLower()}.", null, null, true);
                return;
            }
            ulong userToModerate = user.Id;

            // Only kicking needs them to be on the server.
            DiscordMember exMember = await GetMemberOrNullAsync(ctx.Guild, userToModerate);
            if (exMember == null && type == ShimaConsts.ModerationType.KICK)
            {
                await CTX.RespondSanitizedAsync(ctx, $"Unable to find member with ID **{userToModerate}**", null, null, true);
                return;
            }

            string displayName = GetDisplayName(user, exMember);
            string avatarUrl = (exMember ?? user).AvatarUrl;
            DiscordColor? color = exMember?.Color.PrimaryColor;
            message ??= "";

            DiscordEmbedBuilder embed;
            //moderate
            switch (type)
            {
                case ShimaConsts.ModerationType.WARN:
                    if (message.Length > 1024)
                    {
                        await CTX.RespondSanitizedAsync(ctx, "Warning message must be under 1024 characters.", null, null, true);
                        return;
                    }

                    GuildWarn warn = (await ShimakazeBot.DbCtx.GuildWarn.AddAsync(new GuildWarn
                    {
                        GuildId = ctx.Guild.Id,
                        UserId = userToModerate,
                        WarnMessage = message,
                        TimeStamp = DateTime.UtcNow
                    })).Entity;
                    await ShimakazeBot.DbCtx.SaveChangesAsync();

                    embed = Utils.BaseEmbedBuilder(ctx,
                            $"Added new warning for {displayName} ({userToModerate})",
                            avatarUrl,
                            null, color, $"warning ID: {warn.Id}");
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        embed.AddField("Message", message);
                    }

                    await CTX.RespondSanitizedAsync(ctx, null, embed, null, true);
                    break;
                case ShimaConsts.ModerationType.KICK:
                    try
                    {
                        await exMember.RemoveAsync(message);

                        embed = Utils.BaseEmbedBuilder(ctx,
                            $"Kicked {displayName} ({userToModerate})",
                            avatarUrl, null, color);
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            embed.AddField("Reason", message);
                        }

                        await CTX.RespondSanitizedAsync(ctx, "Do you think they'll learn their lesson?", embed, null, true);
                    }
                    catch
                    {
                        await CTX.RespondSanitizedAsync(ctx,
                            $"Failed to kick **{displayName}** ({userToModerate})", null, null, true);
                    }
                    break;
                case ShimaConsts.ModerationType.BAN:
                    try
                    {
                        await ctx.Guild.BanMemberAsync(userToModerate, TimeSpan.Zero, message);

                        embed = Utils.BaseEmbedBuilder(ctx,
                               $"Banned {displayName} ({userToModerate})",
                               avatarUrl, null, color);
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            embed.AddField("Reason", message);
                        }

                        await CTX.RespondSanitizedAsync(ctx, "Good riddance.", embed, null, true);
                    }
                    catch
                    {
                        await CTX.RespondSanitizedAsync(ctx,
                            $"Failed to ban **{displayName}** ({userToModerate})", null, null, true);
                    }
                    break;
            }
        }
    }
}
