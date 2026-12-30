using System;
using DSharpPlus.Entities;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;

namespace Shimakaze
{
    static class CTX
    {
        private static readonly IEnumerable<IMention> DefaultMentions =
            new List<IMention>() { RoleMention.All, UserMention.All };

        // Interactions whose deferred "thinking..." response has already been replaced by a real message.
        private static readonly ConditionalWeakTable<DiscordInteraction, object> FilledDeferredResponses = new();
        private static readonly object DummyValue = new();

        /// <summary>
        /// Responds to the command. Can be called more than once: the first call answers the interaction
        /// (or fills in a deferred response), any later call is sent as a follow-up message.
        /// </summary>
        public static async Task RespondSanitizedAsync(
            CommandContext ctx, string content = null, DiscordEmbed embed = null,
            IEnumerable<IMention> mentions = null, bool ephemeral = false)
        {
            if (string.IsNullOrWhiteSpace(content) && embed == null)
            {
                return;
            }

            DiscordInteractionResponseBuilder builder = new DiscordInteractionResponseBuilder()
                .WithContent(content)
                .AddMentions(mentions ?? DefaultMentions);

            if (embed != null)
            {
                builder.AddEmbed(embed);
            }
            if (ephemeral)
            {
                builder.AsEphemeral();
            }

            if (ctx is not SlashCommandContext slashCtx)
            {
                await ctx.RespondAsync(builder);
                return;
            }

            DiscordInteraction interaction = slashCtx.Interaction;
            if (interaction.ResponseState == DiscordInteractionResponseState.Unacknowledged)
            {
                await slashCtx.RespondAsync(builder);
            }
            else if (interaction.ResponseState == DiscordInteractionResponseState.Deferred &&
                     !FilledDeferredResponses.TryGetValue(interaction, out _))
            {
                FilledDeferredResponses.AddOrUpdate(interaction, DummyValue);
                await slashCtx.EditResponseAsync(builder);
            }
            else
            {
                await slashCtx.FollowupAsync(builder);
            }
        }

        /// <summary>
        /// Acknowledges the command straight away, for commands that might take longer than
        /// the 3 seconds Discord allows. RespondSanitizedAsync then fills in the response.
        /// </summary>
        public static async Task DeferAsync(CommandContext ctx, bool ephemeral = false)
        {
            if (ctx is SlashCommandContext slashCtx)
            {
                await slashCtx.DeferResponseAsync(ephemeral);
                return;
            }
            await ctx.DeferResponseAsync();
        }

        public static async Task<DiscordMessage> SendSanitizedMessageAsync(
            DiscordChannel channel, string content = null, DiscordEmbed embed = null,
            IEnumerable<IMention> mentions = null)
        {
            if (string.IsNullOrWhiteSpace(content) && embed == null)
            {
                return null;
            }

            DiscordMessageBuilder builder = new DiscordMessageBuilder();
            builder.WithContent(content);
            builder.WithAllowedMentions(mentions ?? DefaultMentions);

            if (embed != null)
            {
                builder.AddEmbed(embed);
            }

            return await channel.SendMessageAsync(builder);
        }
    }

    class DebugString
    {
        private string value = "";
        public void AddWithDebug(string text, CommandContext ctx, bool condition = true)
        {
            if (condition && ShimakazeBot.guildDebugMode.Contains(ctx.Guild.Id))
            {
                value += text + "\n";
            }
        }
        public override string ToString()
        {
            return value;
        }
    }

    class Utils
    {
        public static bool MemberHasPermissions(DiscordMember member, DiscordPermission permission)
        {
            foreach (var role in member.Roles)
            {
                if (role.CheckPermission(permission) == DiscordPermissionLevel.Allowed)
                {
                    return true;
                }
            }
            return false;
        }

        private static readonly Regex UserMentionRegex = new Regex(@"<@!?(\d+)>");
        private static readonly Regex RoleMentionRegex = new Regex(@"<@&(\d+)>");
        private static readonly Regex ChannelMentionRegex = new Regex(@"<#(\d+)>");

        /// <summary>
        /// Gets the IDs of the users mentioned in the text (&lt;@id&gt;), plus any plain numeric IDs
        /// separated by spaces. Replaces reading ctx.Message.MentionedUsers, which slash commands don't have.
        /// </summary>
        public static List<ulong> GetUserIdsFromText(string text, bool includeRawIds = true)
        {
            var idList = GetIdsFromRegex(UserMentionRegex, text);
            if (!includeRawIds || string.IsNullOrWhiteSpace(text))
            {
                return idList;
            }

            foreach (var word in text.Split(" ", StringSplitOptions.RemoveEmptyEntries))
            {
                if (ulong.TryParse(word, out ulong idFromText) && !idList.Contains(idFromText))
                {
                    idList.Add(idFromText);
                }
            }

            return idList;
        }

        /// <summary>
        /// Gets the IDs of the roles mentioned in the text (&lt;@&amp;id&gt;).
        /// </summary>
        public static List<ulong> GetRoleIdsFromText(string text)
        {
            return GetIdsFromRegex(RoleMentionRegex, text);
        }

        /// <summary>
        /// Gets the IDs of the channels mentioned in the text (&lt;#id&gt;).
        /// </summary>
        public static List<ulong> GetChannelIdsFromText(string text)
        {
            return GetIdsFromRegex(ChannelMentionRegex, text);
        }

        private static List<ulong> GetIdsFromRegex(Regex regex, string text)
        {
            var idList = new List<ulong>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return idList;
            }

            foreach (Match match in regex.Matches(text))
            {
                if (ulong.TryParse(match.Groups[1].Value, out ulong id) && !idList.Contains(id))
                {
                    idList.Add(id);
                }
            }

            return idList;
        }

        public static DiscordEmbedBuilder BaseEmbedBuilder(
            CommandContext ctx, DiscordUser author = null, string title = null, DiscordColor? color = null,
            string footer = null, DateTime? timestamp = null)
        {
            if (author == null)
            {
                return BaseEmbedBuilder(ctx, null, null, title, color, footer, timestamp);
            }

            if (color == null && ctx.Guild != null && ctx.Guild.Members.ContainsKey(author.Id))
            {
                color = ctx.Guild.Members[author.Id].Color.PrimaryColor;
            }
            return BaseEmbedBuilder(ctx,
                (ctx.Guild == null || !ctx.Guild.Members.ContainsKey(author.Id)) ?
                        $"{author.Username}#{author.Discriminator} ({author.Id})" :
                        $"{ctx.Guild.Members[author.Id].DisplayName} ({author.Id})",
                author.AvatarUrl,
                title, color, footer, timestamp);
        }

        public static DiscordEmbedBuilder BaseEmbedBuilder(
            CommandContext ctx, string authorText = null, string authorUrl = null, string title = null,
            DiscordColor? color = null, string footer = null, DateTime? timestamp = null)
        {
            if (timestamp == null)
            {
                timestamp = DateTime.Now;
            }
            if (color == null)
            {
                color = ctx.Guild == null ?
                    new DiscordColor(ThreadSafeRandom.ThisThreadsRandom.Next(0, 16777216)) :
                        ctx.Guild.Members[ShimakazeBot.Client.CurrentUser.Id].Color.PrimaryColor;
            }

            DiscordEmbedBuilder baseEmbedBuilder = new DiscordEmbedBuilder()
              .WithTitle(title)
              .WithColor(color.Value)
              .WithFooter(footer)
              .WithTimestamp(timestamp);

            if (!string.IsNullOrWhiteSpace(authorText) || !string.IsNullOrWhiteSpace(authorUrl))
            {
                baseEmbedBuilder.WithAuthor(authorText, null, authorUrl);
            }

            return baseEmbedBuilder;
        }

        public static List<DiscordRole> GetRolesFromString(DiscordGuild guild, string roleString)
        {
            List<DiscordRole> roles = new List<DiscordRole>();

            if (string.IsNullOrWhiteSpace(roleString))
            {
                return roles;
            }

            string[] roleArray = roleString.Split(",");
            List<DiscordRole> guildRoles = guild.Roles.Values.ToList();
            ulong roleId;
            DiscordRole guildRole = null;

            foreach (var role in roleArray)
            {
                role.Trim();
                if (ulong.TryParse(role, out roleId))
                {
                    if (guild.Roles.ContainsKey(roleId))
                    {
                        roles.Add(guild.Roles[roleId]);
                    }
                    else
                    {
                        guildRole = guildRoles.FirstOrDefault(item => item.Name == role);
                        if (guildRole != null)
                        {
                            roles.Add(guildRole);
                        }
                    }
                }
            }

            return roles;
        }
    }

    public static class ShimaHttpClient
    {
        private static HttpClient Client = new HttpClient();

        public static async Task<JObject> HttpGet(string url, AuthenticationHeaderValue authentication = null)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }
            try
            {
                using (var requestMessage = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (authentication != null)
                    {
                        requestMessage.Headers.Authorization = authentication;
                    }
                    var response = await Client.SendAsync(requestMessage);
                    response.EnsureSuccessStatusCode();
                    string objectString = await response.Content.ReadAsStringAsync();
                    if (!objectString.StartsWith("{") && !objectString.EndsWith("}"))
                    {
                        objectString = $"{{\"data\":\"{objectString}\"}}";
                    }
                    return JObject.Parse(objectString);
                }
            }
            catch (Exception e)
            {
                ShimakazeBot.SendToDebugRoom($"Http GET failed.\nURL: **{url}**\nError: **{e.Message}**");
                return null;
            }
        }

        public static async Task<JObject> HttpPost(string url, AuthenticationHeaderValue authentication = null)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }
            try
            {
                using (var requestMessage = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    if (authentication != null)
                    {
                        requestMessage.Headers.Authorization = authentication;
                    }
                    requestMessage.Content = new StringContent("grant_type=client_credentials");
                    requestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
                    var response = await Client.SendAsync(requestMessage);
                    response.EnsureSuccessStatusCode();
                    string objectString = await response.Content.ReadAsStringAsync();
                    if (!objectString.StartsWith("{") && !objectString.EndsWith("}"))
                    {
                        objectString = $"{{\"data\":\"{objectString}\"}}";
                    }
                    return JObject.Parse(objectString);
                }
            }
            catch (Exception e)
            {
                ShimakazeBot.SendToDebugRoom($"Http POST failed.\nURL: **{url}**\nError: **{e.Message}**");
                return null;
            }
        }
    }

    public static class ThreadSafeRandom
    {
        [ThreadStatic] private static Random Local;

        public static Random ThisThreadsRandom
        {
            get 
            { 
                return Local ?? (Local = new Random(
                    unchecked(Environment.TickCount * 31 + Thread.CurrentThread.ManagedThreadId))); 
            }
        }
    }
}