using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace Runestone;

internal sealed partial class DiscordApi(HttpClient http, string token, string guild, Roller roller, Quicknet? quicknet = null)
{
    internal static readonly object Command = new
    {
        name = "roll", type = 1, description = "Local dice only. For public verification, mention the bot and type fair d20+5.",
        options = new object[]
        {
            new { name = "dice", type = 3, required = true, max_length = Roller.MaxLength,
                description = "d20+5, 2d6+3, d8+1d4, 4d6kh3 or 2d20kl1" },
            new { name = "mode", type = 3, description = "For a leading d20 only",
                choices = new[]
                {
                    new { name = "Advantage", value = "adv" },
                    new { name = "Disadvantage", value = "dis" }
                }},
            new { name = "label", type = 3, max_length = 60,
                description = "Optional name, e.g. Ray of Frost" },
            new { name = "secret", type = 5, description = "Show the result only to you" }
        }
    };

    private async Task<JsonElement> RequestAsync(HttpMethod method, string path, object? data, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", token);
        if (data != null) request.Content = JsonContent.Create(data);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(ct);
    }

    public async Task<string> StartAsync(CancellationToken ct)
    {
        var app = await RequestAsync(HttpMethod.Get, "applications/@me", null, ct);
        string appId = app.GetProperty("id").GetString()!;
        if (app.TryGetProperty("interactions_endpoint_url", out var url) &&
            !string.IsNullOrEmpty(url.GetString()))
            throw new InvalidOperationException("Clear Interactions Endpoint URL for Gateway mode.");
        await RequestAsync(HttpMethod.Post, $"applications/{appId}/guilds/{guild}/commands", Command, ct);
        var gateway = await RequestAsync(HttpMethod.Get, "gateway/bot", null, ct);
        if (gateway.GetProperty("session_start_limit").GetProperty("remaining").GetInt32() == 0)
            throw new InvalidOperationException("Discord session limit reached. Try later.");
        return gateway.GetProperty("url").GetString()!;
    }

    private static object Error(string message) => new { type = 4, data = new { content = message, flags = 64 } };

    internal object? Reply(JsonElement interaction)
    {
        if (interaction.GetProperty("type").GetInt32() != 2 ||
            !interaction.TryGetProperty("guild_id", out var server) || server.GetString() != guild)
            return null;
        var data = interaction.GetProperty("data");
        if (data.GetProperty("name").GetString() != "roll") return null;
        string dice = "", mode = "normal", label = "";
        bool secret = false;
        foreach (var item in data.GetProperty("options").EnumerateArray())
        {
            var value = item.GetProperty("value");
            switch (item.GetProperty("name").GetString())
            {
                case "dice": dice = value.GetString()!; break;
                case "mode": mode = value.GetString()!; break;
                case "label": label = value.GetString()!.Trim(); break;
                case "secret": secret = value.GetBoolean(); break;
            }
        }
        try
        {
            var r = roller.Evaluate(dice, mode);
            string user = interaction.GetProperty("member").GetProperty("user").GetProperty("id").GetString()!;
            string title = label.Length > 0 ? label : "Dice roll";
            string badge = r.Natural switch { 20 => "  ·  Natural 20", 1 => "  ·  Natural 1", _ => "" };
            string method = mode switch { "adv" => "Advantage  ·  ", "dis" => "Disadvantage  ·  ", _ => "" };
            var embed = new
            {
                title = $"🎲  {title}  ·  {r.Total}{badge}",
                description = $"<@{user}>   {r.Details}",
                color = r.Natural switch { 20 => 0x13A887, 1 => 0xDB5646, _ => 0x7962D6 },
                footer = new { text = method + r.Source }
            };
            return new { type = 4, data = new { embeds = new[] { embed }, flags = secret ? 64 : 0,
                allowed_mentions = new { parse = Array.Empty<string>() } } };
        }
        catch (FormatException e) { return Error(e.Message); }
        catch (CryptographicException) { return Error("System RNG unavailable. Roll cancelled."); }
    }

    public async Task RespondAsync(JsonElement interaction, CancellationToken ct)
    {
        try
        {
            var payload = Reply(interaction);
            if (payload == null) return;
            var id = interaction.GetProperty("id").GetString();
            var ticket = Uri.EscapeDataString(interaction.GetProperty("token").GetString()!);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(2800);
            using var response = await http.PostAsJsonAsync($"interactions/{id}/{ticket}/callback", payload, timeout.Token);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception e)
        {
            // Callback URLs contain credentials. Never write exception messages or request paths.
            Console.Error.WriteLine($"Interaction failed ({e.GetType().Name}). No reroll.");
        }
    }
}
