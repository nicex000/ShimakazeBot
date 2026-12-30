using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using Shimakaze.Attributes;

namespace Shimakaze
{
    class GeneralCommands
    {
        [Command("f")]
        [Description("Pay your respects.")]
        public async Task PressF(CommandContext ctx)
        {
            var DbItem = await ShimakazeBot.DbCtx.ShimaGeneric.FindAsync(ShimaConsts.DbPressFKey);
            int totalFCount;
            if (DbItem == null || !int.TryParse(DbItem.Value, out totalFCount))
            {
                totalFCount = 0;
            }
            DiscordEmbedBuilder embedBuilder = new DiscordEmbedBuilder()
                .WithTitle("🇫")
                .WithAuthor($"{(ctx.Guild == null ? ctx.User.Username : ctx.Member.DisplayName)}" +
                " has paid their respects.", null, ctx.User.AvatarUrl)
                .WithDescription($"Today: **{++ShimakazeBot.DailyFCount}**" +
                $"\nTotal: **{++totalFCount}**");

            await CTX.RespondSanitizedAsync(ctx, null, embedBuilder);

            if (DbItem == null)
            {
                await ShimakazeBot.DbCtx.ShimaGeneric.AddAsync(new ShimaGeneric
                {
                    Key = ShimaConsts.DbPressFKey,
                    Value = totalFCount.ToString()
                });
            }
            else
            {
                DbItem.Value = totalFCount.ToString();
                ShimakazeBot.DbCtx.ShimaGeneric.Update(DbItem);
            }
            await ShimakazeBot.DbCtx.SaveChangesAsync();
        }

        [Command("hello")]
        [Description("I'll say hi back because I'm not rude.")]
        public async Task Hello(CommandContext ctx)
        {
            await CTX.RespondSanitizedAsync(ctx,
                $"Hi {(ctx.Guild == null ? ctx.User.Mention : ctx.Member.Mention)}! Let's race!");
        }

        [Command("autodelete")]
        [Description("I'll post your message and delete it again after a while.")]
        // no dm attribute here tyvm
        public async Task AutoDelete(CommandContext ctx,
            [Parameter("seconds")][Description("How long until the message is deleted")] double timeout,
            [Parameter("message")][Description("The message to post")] string message)
        {
            if (timeout <= 0 || timeout > TimeSpan.FromDays(1).TotalSeconds)
            {
                await CTX.RespondSanitizedAsync(ctx, "Pick a time between 0 seconds and a day.", null, null, true);
                return;
            }

            string author = ctx.Guild == null ? ctx.User.Mention : ctx.Member.Mention;
            await CTX.RespondSanitizedAsync(ctx, "Deleting <t:" + new DateTimeOffset(DateTime.UtcNow.AddSeconds(timeout)).ToUnixTimeSeconds() + ":R>...", null, null, true);
            DiscordMessage messageToDelete = await CTX.SendSanitizedMessageAsync(ctx.Channel, $"**{author}:** {message}", null, []);
            await Task.Delay(TimeSpan.FromSeconds(timeout));
            await messageToDelete.DeleteAsync();
            await ctx.EditResponseAsync("Deleted.");
        }

        [Command("goodmorning")]
        [Description("Good morning!")]
        public async Task GoodMorning(CommandContext ctx,
            [Parameter("message")][Description("Who to say good morning to")] string message = null)
        {
            DiscordEmoji goodMorningEmoji = DiscordEmoji.FromGuildEmote(
                ShimakazeBot.Client, ShimaConsts.GoodMorningEmojiId);

            if (!string.IsNullOrWhiteSpace(message))
            {
                await CTX.RespondSanitizedAsync(ctx, $"{goodMorningEmoji}/ {message}!", null, []);
                return;
            }

            if (ctx.User.Id == 155038222794227712)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    $"We have finally awoken, that was slow, wasn't it?\n{goodMorningEmoji}/ everyone!");
                return;
            }

            if (ThreadSafeRandom.ThisThreadsRandom.Next(0, 2) == 1)
            {
                await CTX.RespondSanitizedAsync(ctx, $"You're finally awake? You're too slow! {goodMorningEmoji}/");
            }
            else
            {
                await CTX.RespondSanitizedAsync(ctx, $"{goodMorningEmoji}/ Wanna race? I won't lose!");
            }
        }

        [Command("goodnight")]
        [Description("Good night!")]
        public async Task GoodNight(CommandContext ctx,
            [Parameter("message")][Description("Who to say good night to")] string message = null)
        {
            DiscordEmoji goodNightEmoji = DiscordEmoji.FromGuildEmote(
                ShimakazeBot.Client, ShimaConsts.GoodNightEmojiId);

            if (!string.IsNullOrWhiteSpace(message))
            {
                await CTX.RespondSanitizedAsync(ctx, $"{goodNightEmoji}/ {message}!", null, []);
                return;
            }

            if (ctx.User.Id == 155038222794227712)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    $"{goodNightEmoji}/ everyone! {ctx.User.Username} and I are going to bed now.");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, $"Go sleep already! You're so slow! {goodNightEmoji}/");
        }

        [Command("hug")]
        [Description("I guess i can give you a friendly hug...")]
        public async Task Hug(CommandContext ctx)
        {
            if (ctx.User.Id == 155038222794227712)
            {
                await CTX.RespondSanitizedAsync(ctx, $"*hugs {ctx.User.Mention} with lots of love ♥♥♥*");
            }
            else
            {
                await CTX.RespondSanitizedAsync(ctx, $"*hugs {ctx.User.Mention} in a friendly manner*");
            }
        }

        [Command("kiss")]
        [Description("I'll kiss my loved one ♥")]
        public async Task Kiss(CommandContext ctx)
        {
            if (ctx.User.Id == 155038222794227712)
            {
                await CTX.RespondSanitizedAsync(ctx, $"*gives {ctx.User.Mention} a lovers kiss ♥♥♥*");
            }
            else if (ThreadSafeRandom.ThisThreadsRandom.Next(0, 1000) < 5)
            {
                await CTX.RespondSanitizedAsync(ctx, $"{ctx.User.Mention} you Baka!" +
                    "\n*gives him a small kiss on the cheek ♥*");
            }
            else
            {
                await CTX.RespondSanitizedAsync(ctx, "I'm not going to kiss you!");
            }
        }
    }
}
