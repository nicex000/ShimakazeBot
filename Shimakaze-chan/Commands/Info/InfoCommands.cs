using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using Shimakaze.Attributes;

namespace Shimakaze
{
    class InfoCommands
    {
        [Command("info")]
        [Description("I'll tell you some information about myself.")]
        public async Task DisplayInfo(CommandContext ctx)
        {
            var uptime = (DateTime.Now - ShimaConsts.applicationStartTime);
            var botInfo = new DiscordEmbedBuilder()
                .WithAuthor($"Shimakaze-chan", "", $"{ctx.Client.CurrentUser.AvatarUrl}")
                .WithColor(new DiscordColor("#3498db"))
                .WithTitle($"Running on ShimaEngine version {ShimaConsts.Version}")
                .WithUrl($"https://github.com/nicex000/ShimakazeBot")
                .WithTimestamp(DateTime.Now)
                .AddField($"Servers connected", $"```{ctx.Client.Guilds.Count}```", true)
                .AddField($"Users known", $"```{ctx.Client.Guilds.Sum(guild => guild.Value.MemberCount)}```", true)
                .AddField($"Channels connected",
                    $"```{ctx.Client.Guilds.Sum(guild => guild.Value.Channels.Count)}```", true)
                .AddField($"Private channels", $"```{ctx.Client.PrivateChannels.Count}```", true)
                .AddField($"Owners", $@"{string.Join("\n",
                    from owner in ctx.Client.CurrentApplication.Owners.Reverse()
                    select owner.Mention)}", true)
                .WithFooter($"Online for {uptime.Days} days, " +
                            $"{uptime.Hours} {(uptime.Hours is 1 ? "hour, " : "hours, ")}" +
                            $"{uptime.Minutes} {(uptime.Minutes is 1 ? "minute, " : "minutes, ")}" +
                            $"{uptime.Seconds} {(uptime.Seconds is 1 ? "second." : "seconds.")}");
            await CTX.RespondSanitizedAsync(ctx, null, botInfo.Build());
        }

        [Command("server_info")]
        [Description("I'll tell you some information about the server you're currently in.")]
        [CannotBeUsedInDM]
        public async Task DisplayServerInfo(CommandContext ctx)
        {
            var textChannels = string.Join(", ",
                from channel in ctx.Guild.Channels.Values
                where channel.Type is DiscordChannelType.Text
                select channel.Name);
            if (textChannels.Length > 1018)
            {
                textChannels = "Too many to list!";
            }
            var voiceChannels = string.Join(", ",
                from channel in ctx.Guild.Channels.Values
                where channel.Type is DiscordChannelType.Voice
                select channel.Name);
            if (voiceChannels.Length > 1018)
            {
                voiceChannels = "Too many to list!";
            }
            var roles = string.Join(", ",
                from role in ctx.Guild.Roles.Values
                select role.Name);
            if (roles.Length > 1018)
            {
                roles = "Too many to list!";
            }
            DiscordChannel afkChannel = await ctx.Guild.GetAfkChannelAsync();
            var serverInfo = new DiscordEmbedBuilder()
                .WithAuthor($"Information requested by {ctx.Member.Username}", "",
                    $"{ctx.Member.AvatarUrl}")
                .WithTimestamp(DateTime.Now)
                .WithColor(new DiscordColor("#3498db"))
                .AddField($"Server name", $"{ctx.Guild.Name} [{ctx.Guild.Id}]")
                .AddField($"Server owner", $@"<@{ctx.Guild.OwnerId}> [{ctx.Guild.OwnerId}]")
                .AddField($"Members", $"```{ctx.Guild.Members.Count}```", true)
                .AddField($"Text Channels",
                    $"```{ctx.Guild.Channels.Values.Count(chn => chn.Type == DiscordChannelType.Text)}```", true)
                .AddField($"Voice Channels",
                    $"```{ctx.Guild.Channels.Values.Count(chn => chn.Type == DiscordChannelType.Voice)}```", true)
                .AddField($"Text Channels", $"```{textChannels}```")
                .AddField($"Voice Channels", $"```{voiceChannels}```")
                .AddField($"AFK-channel", afkChannel == null ? "```None```" : $"```{afkChannel.Name} [{afkChannel.Id}]```")
                .AddField($"Total Roles", $"```{ctx.Guild.Roles.Count}```", true)
                .AddField($"Roles", $"```{roles}```")
                .WithThumbnail($"{ctx.Guild.IconUrl}");

            await CTX.RespondSanitizedAsync(ctx, null, serverInfo.Build());
        }

        [Command("userinfo")]
        [Description("Displays information about the specified user account or the sender")]
        [CannotBeUsedInDM]
        public async Task DisplayUserInfo(CommandContext ctx,
            [Parameter("user")][Description("Who to show information about (yourself by default)")]
                DiscordUser user = null)
        {
            ulong userId = user?.Id ?? ctx.User.Id;
            if (!ctx.Guild.Members.ContainsKey(userId))
            {
                await CTX.RespondSanitizedAsync(ctx, $"Unable to find user with ID {userId} on the server");
                return;
            }

            DiscordMember member = ctx.Guild.Members[userId];
            var userLevel = UserLevels.GetLevel(member.Id, ctx.Guild.Id);
            var globalUserLevel = UserLevels.GetMemberLevel(member);
            var roles = string.Join(", ",
                from role in member.Roles
                select role.Mention);
            var customStatus = string.Concat(
                member.Presence?.Activity?.CustomStatus?.Emoji ?? "",
                member.Presence?.Activity?.CustomStatus?.Name ?? "");
            if (string.IsNullOrEmpty(customStatus))
            {
                customStatus = null;
            }
            // Header
            var userInfo = new DiscordEmbedBuilder()
                .WithAuthor($"{member.Username}#{member.Discriminator} ({member.Id})",
                    "", member.AvatarUrl)
                .WithTimestamp(DateTime.Now)
                .WithColor(new DiscordColor("#3498db"))
                .WithThumbnail(member.AvatarUrl)
                .WithUrl(member.AvatarUrl)
                .AddField($"Status", $"```\n{member.Presence?.Status.ToString() ?? "Offline"}```", true);
            // Activities
            string streams = null;
            string games = null;
            foreach (var act in member.Presence?.Activities ?? Enumerable.Empty<DiscordActivity>())
            {
                switch (act.ActivityType)
                {
                    case DiscordActivityType.Watching:
                        userInfo.AddField($"Watching", $"```{act.Name}```");
                        break;
                    case DiscordActivityType.ListeningTo:
                        userInfo.AddField($"Listening to", $"```{act.Name}```");
                        break;
                    case DiscordActivityType.Playing:
                        games += $"```{act.Name}```";
                        break;
                    case DiscordActivityType.Streaming:
                        streams += $"```{act.RichPresence?.Details}```\n{act.StreamUrl}";
                        break;
                    // custom status is shown separately, other types aren't shown
                }
            }

            if (games?.Length > 0)
            {
                userInfo.AddField($"Playing", $"{games} ");
            }

            if (streams?.Length > 0)
            {
                userInfo.AddField($"Streaming", $"{streams} ");
            }
            // Account info
            userInfo
                .AddField($"Custom status", $"\n{customStatus ?? "No custom status set"}")
                .AddField($"Account Creation",
                    $"```\n{member.CreationTimestamp.UtcDateTime} UTC```", false)
                .AddField($"Joined on", $"```\n{member.JoinedAt.UtcDateTime} UTC```")
                .AddField($"Server access level",
                    $@"```{
                            userLevel switch
                            {
                                (int) ShimaConsts.UserPermissionLevel.DEFAULT =>
                                    $"Default ({(int) ShimaConsts.UserPermissionLevel.DEFAULT})",
                                (int) ShimaConsts.UserPermissionLevel.DEFAULT_SERVER_OWNER =>
                                    $"Server owner ({(int) ShimaConsts.UserPermissionLevel.DEFAULT_SERVER_OWNER})",
                                (int) ShimaConsts.UserPermissionLevel.SHIMA_TEAM => "Bot owner",
                                _ => userLevel.ToString()
                            }
                        }```", true)
                .AddField($"Global access level",
                    $@"```{
                            globalUserLevel switch
                            {
                                (int) ShimaConsts.UserPermissionLevel.DEFAULT =>
                                    $"Default ({(int) ShimaConsts.UserPermissionLevel.DEFAULT})",
                                (int) ShimaConsts.UserPermissionLevel.SHIMA_TEAM => "Bot owner",
                                _ => globalUserLevel.ToString()
                            }
                        }```",
                    true)
                .AddField($"Roles", $"\n {(string.IsNullOrEmpty(roles) ? "None" : roles)}");

            await CTX.RespondSanitizedAsync(ctx, null, userInfo.Build());
        }

        // #OldShimaPrefix
        // [Command("prefix")]
        // [Description("Displays the current prefix, if you\'re that confused.")]
        // public async Task DisplayPrefix(CommandContext ctx)
        // {
        //     string prefix = ShimakazeBot.CustomPrefixes.ContainsKey(ctx.Guild.Id) ?
        //                     ShimakazeBot.CustomPrefixes[ctx.Guild.Id] :
        //                     ShimakazeBot.DefaultPrefix;
        //     await CTX.RespondSanitizedAsync(ctx,$"This server\'s prefix is: **{prefix}**" +
        //         "\n You can change the prefix with **cprefix**");
        // }

        [Command("ping")]
        [Description("I'll reply to you with pong!")]
        public async Task Ping(CommandContext ctx)
        {
            await CTX.RespondSanitizedAsync(ctx, "Pong!", null, null, true);
            await ctx.EditResponseAsync("Pong! Bottom text");
        }

        [Command("join_server")]
        [Description("Gives you a link to invite me to your server.")]
        public async Task JoinServer(CommandContext ctx)
        {
            await CTX.RespondSanitizedAsync(ctx, $"Here's an invite link: {ShimakazeBot.Config.settings.oauth}\n" +
                "An admin of the server will need to use this link to let me join the server.\n" +
                "*Can't wait to join a new server~~*  **Hurry up!**");
        }
    }
}
