using System.ComponentModel;
using System.Threading.Tasks;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using Shimakaze.Attributes;

namespace Shimakaze
{
    class DebugCommands
    {
        [Command("channelinfo")]
        [Description("Gets some debug info about user manage messages permissions for channel and server")]
        [CannotBeUsedInDM]
        public async Task GetChannelInfo(CommandContext ctx)
        {
            await CTX.RespondSanitizedAsync(ctx, $"Channel id: {ctx.Channel.Id}\n" + 
                $"Server manage messages perms:" +
                $"{ctx.Member.Guild.Permissions?.HasPermission(DiscordPermission.ManageMessages) ?? false}\n" +
                $"Channel manage messages perms:" +
                $"{ctx.Member.PermissionsIn(ctx.Channel).HasPermission(DiscordPermission.ManageMessages)}");
        }

        [Command("debug")]
        [Description("Enables or disables debug mode")]
        [RequireAdmin]
        public async Task DebugMode(CommandContext ctx,
            [Parameter("enable")][Description("true to enable")] bool enable = true)
        {
            if (!enable)
            {
                ShimakazeBot.guildDebugMode.Remove(ctx.Guild.Id);
            }
            else if (!ShimakazeBot.guildDebugMode.Contains(ctx.Guild.Id))
            {
                ShimakazeBot.guildDebugMode.Add(ctx.Guild.Id);
            }

            await CTX.RespondSanitizedAsync(ctx, "スーパーデバッグモード" + 
                $" **{(enable ? "enabled" : "disabled")}**" +
                $" for {ctx.Guild.Name} ({ctx.Guild.Id})") ;
        }
        #region Aliases
        [Command("supadebug")]
        [Description("Enables or disables debug mode")]
        [RequireAdmin]
        public async Task DebugMode_supadebug(CommandContext ctx,
            [Parameter("enable")][Description("true to enable")] bool enable = true)
        {
            await this.DebugMode(ctx, enable);
        }

        [Command("スーパーデバッグモード")]
        [Description("Enables or disables debug mode")]
        [RequireAdmin]
        public async Task DebugMode_jp(CommandContext ctx,
            [Parameter("enable")][Description("true to enable")] bool enable = true)
        {
            await this.DebugMode(ctx, enable);
        }
        #endregion


        [Command("debugchannel")]
        [Description("Enables or disables the debug channel")]
        [RequireShimaTeam]
        public async Task SetDebugChannel(CommandContext ctx, 
            [Parameter("enable")][Description("true to enable")] bool enable = true)
        {
            ShimakazeBot.shouldSendToDebugRoom = enable;
            await CTX.RespondSanitizedAsync(ctx, "Shima debug channel **" +
                $"{(ShimakazeBot.shouldSendToDebugRoom ? "enabled" : "disabled")}**");
        }

        // #OldShimaVoice
        // [SlashCommand("status", "Disaplays the current status of vc related stuff (lavalink, channel, playlist)")]
        // public async Task Status(InteractionContext ctx)
        // {
            // string responseString = "⛺\n";
        //
            // responseString += "**LavalinkNodeConnection status**\n";
        //
            // responseString += "  - connected: " + (ShimakazeBot.lvn != null ?
                // ShimakazeBot.lvn.IsConnected.ToString() : "false") + "\n";
        //
            // if (ShimakazeBot.lvn != null)
            // {
                // responseString += "  - node endpoint: " + ShimakazeBot.lvn.NodeEndpoint + "\n";
        //
        //
                // responseString += "**LavalinkGuildConnection status**\n";
        //
                // responseString += "  - connected: " +
                    // (ShimakazeBot.lvn.GetGuildConnection(ctx.Guild) != null ?
                    // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).IsConnected.ToString() :
                    // "**GetGuildConnection Failed**") + "\n";
        //
                // if (ShimakazeBot.lvn.GetGuildConnection(ctx.Guild) != null &&
                    // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).IsConnected)
                // {
                    // responseString += "  - channel: " +
                        // (ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).Channel != null ?
                        // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).Channel.Name +
                        // " (*" + ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).Channel.Id + "*)" :
                        // "**NULL**") + "\n";
        //
                    // responseString += "  - current state: ";
                    // if (ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).CurrentState != null)
                    // {
                        // responseString += "\n";
                        // responseString += "        - track: " +
                            // (ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).CurrentState.CurrentTrack != null ?
                            // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).CurrentState.CurrentTrack.Title :
                            // "**not playing**") + "\n";
        //
                        // responseString += "        - position: " +
                            // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).CurrentState.PlaybackPosition.ToString() +
                            // "\n";
        //
                        // responseString += "        - last update: " +
                            // ShimakazeBot.lvn.GetGuildConnection(ctx.Guild).CurrentState.LastUpdate.ToString() +
                            // "\n";
        //
        //
                    // }
                    // else
                    // {
                        // responseString += "**NULL**";
                    // }
                // }
            // }
        //
            // responseString += "**Playlist status**\n";
            // responseString += "  - length: " + ShimakazeBot.playlists.Count() + "\n";
            // responseString += "  - guild length: " +
                // (ShimakazeBot.playlists.ContainsKey(ctx.Guild) ?
                // ShimakazeBot.playlists[ctx.Guild].songRequests.Count().ToString() :
                // "**no playlist**");
        //
            // await SCTX.RespondSanitizedAsync(ctx, responseString);
        // }
    }
}
