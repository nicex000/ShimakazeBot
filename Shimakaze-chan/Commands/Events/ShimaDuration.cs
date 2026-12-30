using System;
using System.Globalization;
using System.Threading.Tasks;
using DSharpPlus.Commands.Converters;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Entities;

namespace Shimakaze
{
    /// <summary>
    /// A TimeSpan option where a plain number means seconds.
    /// Its own type so ShimaDurationConverter doesn't clash with DSharpPlus's built-in TimeSpan converter.
    /// </summary>
    readonly record struct ShimaDuration(TimeSpan Value)
    {
        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// Plain numbers are seconds; everything else (1d 2h 30m, 1:30, ...) goes to DSharpPlus's TimeSpanConverter.
    /// Registered on the SlashCommandProcessor in Program.cs.
    /// </summary>
    class ShimaDurationConverter : ISlashArgumentConverter<ShimaDuration>
    {
        private static readonly TimeSpanConverter timeSpanConverter = new();

        public DiscordApplicationCommandOptionType ParameterType => DiscordApplicationCommandOptionType.String;
        public string ReadableName => "Duration";

        public async Task<Optional<ShimaDuration>> ConvertAsync(ConverterContext context)
        {
            string value = context.Argument?.ToString()?.Trim();
            if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds))
            {
                return seconds <= TimeSpan.MaxValue.TotalSeconds ?
                    Optional.FromValue(new ShimaDuration(TimeSpan.FromSeconds(seconds))) :
                    Optional.FromNoValue<ShimaDuration>();
            }

            Optional<TimeSpan> result = await timeSpanConverter.ConvertAsync(context);
            return result.HasValue ?
                Optional.FromValue(new ShimaDuration(result.Value)) :
                Optional.FromNoValue<ShimaDuration>();
        }
    }
}
