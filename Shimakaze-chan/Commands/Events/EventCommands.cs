using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ArgumentModifiers;
using DSharpPlus.Entities;

namespace Shimakaze
{
    // Command groups (classes with [Command]) have to be registered on their own in Program.cs:
    // DSharpPlus doesn't look for nested groups inside a plain command class like EventCommands.

    [Command("addreminder")]
    [Description("Reminds you about something later.")]
    class AddReminderCommands
    {
        [Command("in")]
        [Description("Reminds you after a set amount of time.")]
        public async Task In(CommandContext ctx,
            [Parameter("duration")][Description(EventCommands.DurationDescription)] ShimaDuration duration,
            [Parameter("message")][Description(EventCommands.ReminderMessageDescription)] string message = "")
        {
            await EventCommands.AddEventAsync(ctx, EventCommands.TimeFromNow(duration.Value), message, null,
                EventType.REMINDER);
        }

        [Command("at")]
        [Description("Reminds you at a set date and time.")]
        public async Task At(CommandContext ctx,
            [Parameter("time")][Description(EventCommands.TimeDescription)] DateTimeOffset time,
            [Parameter("message")][Description(EventCommands.ReminderMessageDescription)] string message = "")
        {
            await EventCommands.AddEventAsync(ctx, time.UtcDateTime, message, null, EventType.REMINDER);
        }
    }

    [Command("addevent")]
    [Description("Announces an event later, in this channel or another one.")]
    class AddEventCommands
    {
        [Command("in")]
        [Description("Announces an event after a set amount of time.")]
        public async Task In(CommandContext ctx,
            [Parameter("duration")][Description(EventCommands.DurationDescription)] ShimaDuration duration,
            [Parameter("message")][Description(EventCommands.EventMessageDescription)] string message = "",
            [Parameter("channel")][Description(EventCommands.ChannelDescription)]
            [ChannelTypes(DiscordChannelType.Text)] DiscordChannel channel = null)
        {
            await EventCommands.AddEventAsync(ctx, EventCommands.TimeFromNow(duration.Value), message, channel,
                EventType.EVENT);
        }

        [Command("at")]
        [Description("Announces an event at a set date and time.")]
        public async Task At(CommandContext ctx,
            [Parameter("time")][Description(EventCommands.TimeDescription)] DateTimeOffset time,
            [Parameter("message")][Description(EventCommands.EventMessageDescription)] string message = "",
            [Parameter("channel")][Description(EventCommands.ChannelDescription)]
            [ChannelTypes(DiscordChannelType.Text)] DiscordChannel channel = null)
        {
            await EventCommands.AddEventAsync(ctx, time.UtcDateTime, message, channel, EventType.EVENT);
        }
    }

    class EventCommands
    {
        // Parsed by ShimaDurationConverter (plain number = seconds, otherwise DSharpPlus's TimeSpanConverter).
        internal const string DurationDescription = "How long from now, e.g. 1d 2h 30m (y, mo, w, d, h, m, s). A plain number is seconds";
        // Parsed by DSharpPlus's built-in DateTimeOffsetConverter (InvariantCulture, so keep the year first).
        internal const string TimeDescription = "UTC date and/or time, year first: y-M-d H:m, e.g. 2026-6-5 18:30";
        internal const string ReminderMessageDescription = "What to remind you about. Mentions get pinged too";
        internal const string EventMessageDescription = "The event message. Mentions get pinged too";
        internal const string ChannelDescription = "Where to announce it (this channel by default)";

        [Command("removeevent")]
        [Description("Removes an event or reminder you created.")]
        public async Task RemoveEvent(CommandContext ctx,
            [Parameter("id")][Description("The event or reminder ID")] int id)
        {
            var tEvent = ShimakazeBot.events.GetTimerEvent(id);

            if (tEvent != null)
            {
                if (tEvent.dbEvent.UserId != ctx.User.Id &&
                   !ShimakazeBot.Client.CurrentApplication.Owners.ToList().Any(user => user.Id == ctx.User.Id))
                {
                    await CTX.RespondSanitizedAsync(ctx,
                        "You're not allowed to remove " +
                        $"{(tEvent.dbEvent.Type == EventType.EVENT ? "events" : "reminders")}" +
                        $" that you didn't create." +
                        (tEvent.dbEvent.Type == EventType.EVENT ?
                            $"\n<@{tEvent.dbEvent.UserId}> created this event." : ""),
                        null,
                        new List<IMention>() { });
                    return;
                }

                if (await ShimakazeBot.events.RemoveTimerEvent(id))
                {
                    await CTX.RespondSanitizedAsync(ctx, $"Sucessfully stopped and removed the event with ID #{id}.");
                    return;
                }
            }

            await CTX.RespondSanitizedAsync(ctx, $"No event was found that matched ID #{id}.");
        }

        /// <summary>
        /// Null when the duration goes past what DateTime can hold.
        /// </summary>
        internal static DateTime? TimeFromNow(TimeSpan duration)
        {
            DateTime now = DateTime.UtcNow;
            return duration > DateTime.MaxValue - now ? null : now + duration;
        }

        /// <summary>
        /// eventTime has to be UTC: the event columns are timestamptz, which only accept UTC DateTimes.
        /// </summary>
        internal static async Task AddEventAsync(CommandContext ctx, DateTime? eventTime, string message,
            DiscordChannel channel, EventType type)
        {
            if (eventTime == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "That's way too far in the future.");
                return;
            }

            if (eventTime.Value <= DateTime.UtcNow)
            {
                await CTX.RespondSanitizedAsync(ctx, "That time is already in the past.");
                return;
            }

            if (channel != null && channel.GuildId != ctx.Guild?.Id)
            {
                await CTX.RespondSanitizedAsync(ctx, "The channel has to be on this server.");
                return;
            }

            int id = await ShimakazeBot.events.AddTimerEvent(
                ctx.User.Id,
                channel?.Id ?? ctx.Channel.Id,
                type,
                message ?? "",
                eventTime.Value,
                Utils.GetUserIdsFromText(message, false),
                Utils.GetRoleIdsFromText(message));
            if (id < 0)
            {
                await CTX.RespondSanitizedAsync(ctx,
                    $"Database didn't make an ID, the {(type == EventType.EVENT ? "event" : "reminder")}" +
                    $" was probably created but good luck removing it now.");
                return;
            }

            long unixTime = new DateTimeOffset(eventTime.Value).ToUnixTimeSeconds();
            DiscordEmbedBuilder card = Utils.BaseEmbedBuilder(ctx, ctx.User,
                    $"{(type == EventType.EVENT ? "Event" : "Reminder")} created")
                .AddField("ID", $"#{id}", true)
                .AddField("Happens", $"<t:{unixTime}:R>", true)
                .AddField("When", $"<t:{unixTime}:F>")
                .AddField("UTC", $"{eventTime.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} UTC");

            if (!string.IsNullOrWhiteSpace(message))
            {
                card.AddField(type == EventType.EVENT ? "With description" : "With message", message);
            }

            if (channel != null || type == EventType.EVENT)
            {
                card.AddField("Channel", channel != null ? channel.Mention : ctx.Channel.Mention, true);
            }

            await CTX.RespondSanitizedAsync(ctx, null, card);
        }
    }
}
