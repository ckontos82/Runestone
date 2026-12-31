using System.Text.Json;

namespace Runestone;

internal sealed partial class DiscordApi
{
    private readonly SemaphoreSlim capacity = new(24);

    internal async Task FairAsync(JsonElement msg, string botId, CancellationToken ct)
    {
        if (quicknet == null || !msg.TryGetProperty("guild_id", out var server) || server.GetString() != guild ||
            !msg.TryGetProperty("content", out var text) || text.GetString() is not string content ||
            !content.StartsWith($"<@{botId}> ", StringComparison.Ordinal) &&
            !content.StartsWith($"<@!{botId}> ", StringComparison.Ordinal)) return;

        string command = content[(content.IndexOf('>') + 1)..].Trim(' ');
        if (!command.StartsWith("fair ", StringComparison.OrdinalIgnoreCase) &&
            !command.Equals("fair", StringComparison.OrdinalIgnoreCase)) return;
        if (msg.TryGetProperty("webhook_id", out _) ||
            msg.TryGetProperty("edited_timestamp", out var edit) && edit.ValueKind != JsonValueKind.Null ||
            !msg.TryGetProperty("author", out var author) ||
            author.TryGetProperty("bot", out var bot) && bot.ValueKind == JsonValueKind.True ||
            !msg.TryGetProperty("type", out var kind) || kind.GetInt32() is not (0 or 19)) return;

        if (!capacity.Wait(0)) { Console.Error.WriteLine("Fair queue full. Original IDs remain valid."); return; }
        try
        {
            string id = msg.GetProperty("id").GetString()!;
            string channel = msg.GetProperty("channel_id").GetString()!;
            string user = author.GetProperty("id").GetString()!;
            string link = $"https://discord.com/channels/{guild}/{channel}/{id}";
            object embed;
            try
            {
                var request = FairRoll.Parse(id, command);
                try
                {
                    string value = await quicknet.GetAsync(request, ct);
                    var (result, receipt) = request.Draw(value);
                    string badge = result.Natural switch { 20 => " · Natural 20", 1 => " · Natural 1", _ => "" };
                    embed = new
                    {
                        title = $"🎲 Fair roll  ·  {result.Total}{badge}",
                        url = link,
                        color = 0x19867C,
                        description = $"<@{user}>  ·  {request.Mode}  ·  [Original message]({link})\n{result.Details}",
                        fields = new[] { new { name = "Receipt · copy to verifier", value = $"`{receipt}`" } },
                        footer = new { text = $"RS1  ·  Quicknet #{request.Round}  ·  Check the first unedited message" }
                    };
                }
                catch (Exception e) when (!ct.IsCancellationRequested)
                {
                    Console.Error.WriteLine($"Quicknet check failed ({e.GetType().Name}).");
                    embed = new { title = "Fair roll pending · do not reroll", color = 0xCA853C,
                        description = $"Check [the original message]({link}) in the independent verifier. Quicknet #{request.Round}." };
                }
            }
            catch (FormatException e)
            {
                embed = new { title = "Invalid fair roll", description = e.Message, color = 0xAE4545 };
            }
            // One public response per Discord message, including after a Gateway replay.
            await RequestAsync(HttpMethod.Post, $"channels/{channel}/messages", new
            {
                embeds = new[] { embed }, nonce = id, enforce_nonce = true,
                allowed_mentions = new { parse = Array.Empty<string>() }
            }, ct);
        }
        catch (Exception e) { Console.Error.WriteLine($"Fair reply failed ({e.GetType().Name}). Keep original ID."); }
        finally { capacity.Release(); }
    }
}
