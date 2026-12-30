using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.EventArgs;
using DSharpPlus.Commands.Exceptions;
using DSharpPlus.Commands.Processors.SlashCommands;
// #OldShimaVoice
// using DSharpPlus.Lavalink;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shimakaze.Attributes;
using Shimakaze.Logger;

namespace Shimakaze
{
    //lets use singletons because haHAA
    //but first the struct
    // Visco: Useless since we can use lavalink internal stuff
    // nice lie ^

    public class ShimaCommandExecutor : DefaultCommandExecutor
    {
        // Runs for every command, before checks and before the command itself.
        public override ValueTask ExecuteAsync(CommandContext ctx, CancellationToken cancellationToken)
        {
            ctx.Client.Logger.Log(
                LogLevel.Information,
                LogSources.SLASH_COMMAND_EXECUTION_EVENT,
                $"Executing {PrintCommandData(ctx)} from {ctx.User.Username} ({ctx.User.Id}) in " +
                (ctx.Guild == null ? "DM" : $"{ctx.Guild.Name} ({ctx.Guild.Id})"));

            return base.ExecuteAsync(ctx, cancellationToken);
        }

        public static string PrintCommandData(CommandContext ctx)
        {
            string stringData = "/" + (ctx.Command?.FullName ?? "unknown command");

            if (ctx.Arguments != null && ctx.Arguments.Count > 0)
            {
                stringData += " [" +
                    string.Join(", ", ctx.Arguments.Select(arg => $"{arg.Key.Name}={arg.Value ?? "none"}")) +
                    "]";
            }

            return stringData;
        }

        // Subscribed to CommandsExtension.CommandErrored.
        public static async Task OnCommandErrored(CommandsExtension extension, CommandErroredEventArgs e)
        {
            // A check failed: checks return their messages, this is where they get shown.
            if (e.Exception is ChecksFailedException checksFailed)
            {
                string message = string.Join("\n", checksFailed.Errors
                    .Select(error => error.ErrorMessage)
                    .Where(errorMessage => !string.IsNullOrWhiteSpace(errorMessage))
                    .Distinct());

                await CTX.RespondSanitizedAsync(e.Context,
                    string.IsNullOrWhiteSpace(message) ? "You can't use this command." : message, null, null, true);
                return;
            }

            if (e.Exception is ArgumentParseException parseException)
            {
                await CTX.RespondSanitizedAsync(e.Context,
                    $"I couldn't understand the value for **{parseException.Parameter?.Name}**.", null, null, true);
                return;
            }

            e.Context.Client.Logger.Log(
                LogLevel.Error,
                LogSources.SLASH_ERROR_EXECUTION_EVENT,
                e.Exception,
                $"Failed {PrintCommandData(e.Context)} from {e.Context.User.Username} " +
                $"in {e.Context.Guild?.Name ?? "DM"}");

            try
            {
                await CTX.RespondSanitizedAsync(e.Context, "Something went wrong running that command.", null, null, true);
            }
            catch
            {
                // the interaction may be gone (e.g. the bot left the server), nothing left to tell anyone
            }
        }
    }

    class Program
    {
        static void Main(string[] args) => MainAsync(args).ConfigureAwait(false).GetAwaiter().GetResult();

        static async Task MainAsync(string[] args)
        {
            // Without this, server/user names with non-ASCII characters show up as "??" in the console.
            System.Console.OutputEncoding = System.Text.Encoding.UTF8;

            ShimakazeBot.Config = ShimaConfig.LoadConfig();
            if (ShimakazeBot.Config.Equals(null) ||
                (ShimakazeBot.Config.settings.liveToken == null &&
                ShimakazeBot.Config.settings.testToken == null))
            {
                throw new System.ArgumentNullException("", "Config ain't set up properly (:");
            }

            ShimakazeBot.DbCtx = new ShimaContext();

            await ShimakazeBot.DbCtx.Database.MigrateAsync();

            // prefixes are no longer used by any command, but they're still loaded so the data stays around
            ShimakazeBot.FetchPrefixes();
            ShimakazeBot.FetchStreamingRoles();
            ShimakazeBot.FetchSelfAssignLimits();
            ShimakazeBot.FetchPermissionLevels();

            DiscordClientBuilder builder = DiscordClientBuilder.CreateDefault(
                ShimakazeBot.Config.settings.isTest ?
                    ShimakazeBot.Config.settings.testToken :
                    ShimakazeBot.Config.settings.liveToken,
                DiscordIntents.All);

            builder.DisableDefaultLogging();
            builder.ConfigureLogging(logging => logging
                .AddProvider(new ShimaLoggerProvider())
                .SetMinimumLevel(LogLevel.Information)
                // DSharpPlus's REST client logs every request at Information; only keep its problems.
                .AddFilter("System.Net.Http.HttpClient", LogLevel.Warning));

            builder.ConfigureEventHandlers(ShimakazeBot.events.RegisterHandlers);

            
            // #OldShimaPrefix
            // CommandsNextConfiguration commandConfig = new CommandsNextConfiguration
            // {
            //     PrefixResolver = (msg) =>
            //     {
            //         return Task.Run(() =>
            //         {
            //             var guild = msg.Channel.Guild;
            //             if (guild is null)
            //             {
            //                 return msg.GetStringPrefixLength(ShimakazeBot.DefaultPrefix);
            //             }
            //             return msg.GetStringPrefixLength(ShimakazeBot.CustomPrefixes.ContainsKey(guild.Id)
            //                 ? ShimakazeBot.CustomPrefixes[guild.Id]
            //                 : ShimakazeBot.DefaultPrefix);
            //         });
            //     }
            // };
            
            CommandsConfiguration commandConfig = new CommandsConfiguration
            {
                CommandExecutor = new ShimaCommandExecutor(),
                UseDefaultCommandErrorHandler = false,
                RegisterDefaultCommandProcessors = false
            };

            builder.UseCommands((services, extension) =>
            {
                // slash only: no text processor, so no prefix commands
                SlashCommandProcessor slashProcessor = new SlashCommandProcessor();
                slashProcessor.AddConverter(typeof(ShimaDuration), new ShimaDurationConverter());
                extension.AddProcessor(slashProcessor);

                extension.AddCommands<DebugCommands>();
                extension.AddCommands<InfoCommands>();
                extension.AddCommands<GeneralCommands>();
                extension.AddCommands<FunCommands>();
                // #OldShimaVoice
                // extension.AddCommands<VoiceCommands>();
                extension.AddCommands<CustomizationCommands>();
                extension.AddCommands<ManagementCommands>();
                extension.AddCommands<EventCommands>();
                extension.AddCommands<AddReminderCommands>();
                extension.AddCommands<AddEventCommands>();

                extension.AddChecks(typeof(Program).Assembly);

                extension.CommandErrored += ShimaCommandExecutor.OnCommandErrored;
            }, commandConfig);

            // #OldShimaVoice
            // ShimakazeBot.Client.UseLavalink();

            ShimakazeBot.Client = builder.Build();

            await ShimakazeBot.Client.ConnectAsync();
            await Task.Delay(-1);
        }
    }
}
