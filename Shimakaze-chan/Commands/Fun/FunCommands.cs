using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace Shimakaze
{
    class FunCommands
    {
        [Command("emote")]
        [Description("Shows an emote in full size.")]
        public async Task Emote(CommandContext ctx,
            [Parameter("emote")][Description("The emote, its name or its ID")] string message)
        {
            try
            {
                await CTX.RespondSanitizedAsync(ctx,
                    DiscordEmoji.FromName(ShimakazeBot.Client, $":{message}:").Url);
                return;
            }
            catch { }

            ulong emoteId;
            try
            {
                if (ulong.TryParse(message, out emoteId))
                {
                    await CTX.RespondSanitizedAsync(ctx,
                    DiscordEmoji.FromGuildEmote(ShimakazeBot.Client, emoteId).Url);
                    return;
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(message))
            {
                await CTX.RespondSanitizedAsync(ctx, "❓");
                return;
            }

            int index = message.LastIndexOf(":");
            if (index == -1)
            {
                await CTX.RespondSanitizedAsync(ctx, "That's not a discord emote, or one I can find.");
                return;
            }

            string endPart = message.Substring(index + 1);
            int endIndex = endPart.IndexOf(">");
            if (endIndex == -1 || !ulong.TryParse(endPart.Substring(0, endIndex), out emoteId))
            {
                await CTX.RespondSanitizedAsync(ctx, "That's not a discord emote.");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, "https://cdn.discordapp.com/emojis/" + $"{emoteId}.png");
        }

        [Command("8ball")]
        [Description("Ask the magic 8 ball a question.")]
        public async Task EightBall(CommandContext ctx,
            [Parameter("question")][Description("Your question")] string ignoredQuestion = null)
        {
            if (string.IsNullOrWhiteSpace(ignoredQuestion))
            {
                await CTX.RespondSanitizedAsync(ctx, ctx.User.Mention +
                    ", I mean I can shake this 8ball all I want but without a question it's kinda dumb.");
                return;
            }
            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null as DiscordUser, "The magic 8 ball says")
                    .WithDescription($"{ FunConsts.Random8BallChoice()}")
                    .WithTimestamp(null));
        }

        [Command("advice")]
        [Description("I'll give you some advice.")]
        public async Task Advice(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://api.adviceslip.com/advice");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "I've run out of advice ☹️");
                return;
            }
            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null, response["slip"]?["advice"]?.Value<string>(), null,
                   $"#{response["slip"]?["id"]?.Value<string>()}")
                   .WithTimestamp(null));
        }

        [Command("dice")]
        [Description("Rolls dice using rolz.org.")]
        public async Task Dice(CommandContext ctx,
            [Parameter("roll")][Description("Dice notation, e.g. 2d6+3")] string suffix)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet($"https://rolz.org/api/?{Uri.EscapeDataString(suffix ?? "")}.json");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "The dice fell under the table...");
                return;
            }
            if (string.IsNullOrEmpty(response["result"].Value<string>()) ||
                response["result"].Value<string>().StartsWith("Error"))
            {
                await CTX.RespondSanitizedAsync(ctx, $"{response["result"].Value<string>()}" +
                    "\nYou probably want to use the website for that one: https://rolz.org");
                return;
            }

            DateTime timestamp = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                .AddSeconds(response["timestamp"].Value<long>());
            DiscordEmbedBuilder embed = Utils.BaseEmbedBuilder(ctx, null,
                null, null, null, timestamp)
                .WithAuthor(response["result"].Value<string>(), "https://rolz.org", "https://rolz.org/img/n3-d20.png")
                .AddField("Input", response["input"].Value<string>())
                .AddField("Details", response["details"].Value<string>());
            if (!string.IsNullOrWhiteSpace(response["code"].Value<string>()))
            {
                embed.AddField("Code", response["code"].Value<string>());
            }

            await CTX.RespondSanitizedAsync(ctx, null, embed);
        }

        [Command("uselessfact")]
        [Description("I'll tell you a useless fact.")]
        public async Task UselessFact(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://uselessfacts.jsph.pl/random.json?language=en");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "I've run out of useless facts ☹️");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, response["text"]?.Value<string>());
        }

        [Command("inspire")]
        [Description("I'll inspire you. Maybe.")]
        public async Task Inspire(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://inspirobot.me/api?generate=true");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "help viscocchi");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, $"|| {response["data"]?.Value<string>()} ||");
        }

        [Command("leetspeak")]
        [Description("Converts your text into leet speech")]
        public async Task LeetSpeak(CommandContext ctx,
            [Parameter("text")][Description("The text to convert")] string textToConvert)
        {
            if (string.IsNullOrWhiteSpace(textToConvert))
            {
                await CTX.RespondSanitizedAsync(ctx, "❓");
                return;
            }

            var textArray = textToConvert.ToCharArray();
            string leetText = "";
            foreach (var character in textArray)
            {
                if (FunConsts.LeetKeyChars.ContainsKey(character))
                {
                    leetText += FunConsts.LeetKeyChars[character];
                }
                else
                {
                    leetText += character;
                }
            }

            await CTX.RespondSanitizedAsync(ctx, leetText);
        }

        [Command("catfact")]
        [Description("A cat fact and a cat picture.")]
        public async Task CatFact(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://catfact.ninja/fact");
            JObject image = await ShimaHttpClient.HttpGet("http://aws.random.cat/meow");
            if (response == null || image == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "Kitties are gone ☹️");
                return;
            }
            //alternatively https://cataas.com/cat
            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null as DiscordUser, response["fact"]?.Value<string>())
                   .WithTimestamp(null)
                   .WithImageUrl(image["file"]?.Value<string>()));
        }

        [Command("dogfact")]
        [Description("A dog fact and a dog picture.")]
        public async Task DogFact(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://some-random-api.ml/facts/dog");
            JObject image = await ShimaHttpClient.HttpGet("https://random.dog/woof.json?filter=mp4,webm");
            if (response == null || image == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "Doggos are gone ☹️");
                return;
            }
            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null as DiscordUser, response["fact"]?.Value<string>())
                   .WithTimestamp(null)
                   .WithImageUrl(image["url"]?.Value<string>()));
        }

        [Command("randommeme")]
        [Description("A random meme from imgur.")]
        public async Task RandomMeme(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet(
                $"https://api.imgur.com/3/g/memes/viral/{ThreadSafeRandom.ThisThreadsRandom.Next(1,9)}",
                new AuthenticationHeaderValue("Client-ID", ShimakazeBot.Config.apiKeys.imgurClientId));
            JToken item = null;
            if (response != null && response["data"].HasValues)
            {
                int size = response["data"].Children().Count();
                item = response["data"].Children().ToArray()[ThreadSafeRandom.ThisThreadsRandom.Next(0, size)];
            }
            if (item == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "The meme factory has stopped working 😩");
                return;
            }

            DateTime timestamp = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                .AddSeconds(item["datetime"].Value<long>());
            DiscordEmbedBuilder embed = Utils.BaseEmbedBuilder(ctx, null, item["title"].Value<string>(), null,
                item["id"].Value<string>(), timestamp)
                .WithUrl(item["link"].Value<string>())
                .WithImageUrl(item["link"].Value<string>());
            if (!string.IsNullOrWhiteSpace(item["description"].Value<string>()))
            {
                embed.WithDescription(item["description"].Value<string>());
            }

            await CTX.RespondSanitizedAsync(ctx, null, embed);
        }

        [Command("stroke")]
        [Description("A Chuck Norris joke, starring whoever you want.")]
        public async Task Stroke(CommandContext ctx,
            [Parameter("name")][Description("First and last name to use instead of Chuck Norris")] string name = null)
        {
            await CTX.DeferAsync(ctx);

            string url = "https://api.icndb.com/jokes/random";
            if (!string.IsNullOrWhiteSpace(name))
            {
                var nameArray = name.Split(" ");
                if (nameArray.Length >= 2)
                {
                    url += $"?firstName={Uri.EscapeDataString(nameArray[0])}&lastName={Uri.EscapeDataString(nameArray[1])}";
                }
            }
            JObject response = await ShimaHttpClient.HttpGet(url);
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "Chuck Norris kicked the jokes away 👢");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, response["value"]?["joke"]?.Value<string>());
        }

        [Command("urbandictionary")]
        [Description("Looks up a word on Urban Dictionary.")]
        public async Task UrbanDictionary(CommandContext ctx,
            [Parameter("term")][Description("The word to look up")] string suffix)
        {
            await CTX.DeferAsync(ctx);

            if (string.IsNullOrWhiteSpace(suffix))
            {
                await CTX.RespondSanitizedAsync(ctx, ctx.User.Mention +
                    ", If you actually tell me what word you want to look up that'll be great.");
                return;
            }
            JObject response = await ShimaHttpClient.HttpGet(
                $"http://api.urbandictionary.com/v0/define?term={Uri.EscapeDataString(suffix)}");
            JToken item = null;
            if (response != null && response["list"].HasValues)
            {
                var items = response["list"].Children().ToList().OrderByDescending(i => i["thumbs_up"].Value<int>());
                item = items.First();
            }
            if (item == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "I burnt all the dictionaries because they were too slow 🔥🔥🔥");
                return;
            }
            DiscordEmbedBuilder embed = Utils.BaseEmbedBuilder(ctx, null, item["word"].Value<string>(), null,
                $"{item["thumbs_up"].Value<string>()}👍 - {item["thumbs_down"].Value<string>()}👎",
                item["written_on"].Value<DateTime>())
                .WithUrl(item["permalink"].Value<string>());

            if (item["definition"].Value<string>().Length > 2048)
            {
                embed.WithDescription(item["definition"].Value<string>().Substring(0, 2042) + " [...]");
            }
            else
            {
                embed.WithDescription(item["definition"].Value<string>());
            }
            if (!string.IsNullOrWhiteSpace(item["example"].Value<string>()))
            {
                if (item["example"].Value<string>().Length > 1024)
                {
                    embed.AddField("Example", item["example"].Value<string>().Substring(0, 1018) + " [...]");
                }
                else
                {
                    embed.AddField("Example", item["example"].Value<string>());
                }
            }

            await CTX.RespondSanitizedAsync(ctx, null, embed);
        }

        [Command("xkcd")]
        [Description("Shows an xkcd comic.")]
        public async Task XKCD(CommandContext ctx,
            [Parameter("number")][Description("The comic number, random if empty")] int searchNumber = -1)
        {
            await CTX.DeferAsync(ctx);

            JObject latestComic = await ShimaHttpClient.HttpGet("https://xkcd.com/info.0.json");

            if (latestComic == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "The comic store is closed today ☹️");
                return;
            }
            int latestN = latestComic["num"].Value<int>();
            
            int searchN = searchNumber;
            if (searchN < 0)
            {
                searchN = ThreadSafeRandom.ThisThreadsRandom.Next(0, latestN + 1);
            }
            else if (searchN > latestN)
            {
                await CTX.RespondSanitizedAsync(ctx, $"**{searchN}** is not a valid number between 0 and {latestN}.");
                return;
            }

            JObject response = await ShimaHttpClient.HttpGet($"https://xkcd.com/{searchN}/info.0.json");
            DateTime timestamp = new DateTime(
                response["year"].Value<int>(),
                response["month"].Value<int>(),
                response["day"].Value<int>(), 0, 0, 0, DateTimeKind.Utc);

            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null, response["title"]?.Value<string>(), null, $"{searchN}", timestamp)
                   .WithUrl($"https://xkcd.com/{searchN}")
                   .WithImageUrl(response["img"]?.Value<string>())
                   .WithDescription(response["alt"]?.Value<string>()));
        }

        [Command("yomomma")]
        [Description("Yo momma joke.")]
        public async Task YoMomma(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet("https://api.yomomma.info");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "Yo momma so fat she broke the api.");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, response["joke"]?.Value<string>());
        }

        [Command("yesno")]
        [Description("Yes or no?")]
        public async Task YesNo(CommandContext ctx,
            [Parameter("force")][Description("Force the answer: yes, no or maybe")] string choice = null)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet($"https://yesno.wtf/api/?force={Uri.EscapeDataString(choice ?? "")}");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "**No.**\nThe api broke.");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, response["image"]?.Value<string>());
        }

        [Command("fancyinsult")]
        [Description("A fancy insult.")]
        public async Task FancyInsult(CommandContext ctx)
        {
            await CTX.DeferAsync(ctx);

            JObject response = await ShimaHttpClient.HttpGet($"http://quandyfactory.com/insult/json/");
            if (response == null)
            {
                await CTX.RespondSanitizedAsync(ctx, "Damned as thou art, thou hast broken the api.");
                return;
            }

            await CTX.RespondSanitizedAsync(ctx, null,
                Utils.BaseEmbedBuilder(ctx, null as DiscordUser, response["insult"]?.Value<string>())
                   .WithTimestamp(null)
                   .WithImageUrl(FunConsts.FancyInsultImage));
        }
    }
}
