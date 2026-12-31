using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace Runestone;

internal sealed class Gateway(string token, string baseUrl, DiscordApi api)
{
    private string? session, resumeUrl;
    private string? botId;
    private long? seq;
    private int retry = 5;

    private void Reset() { session = resumeUrl = null; seq = null; }

    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();
            try
            {
                var endpoint = new Uri((resumeUrl ?? baseUrl).TrimEnd('/') + "/?v=10&encoding=json");
                if (endpoint.Scheme != "wss" || !endpoint.Host.EndsWith(".discord.gg", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Unexpected Discord Gateway address.");
                using var connect = CancellationTokenSource.CreateLinkedTokenSource(ct);
                connect.CancelAfter(20000);
                await socket.ConnectAsync(endpoint, connect.Token);
                await SessionAsync(socket, ct);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException or OperationCanceledException or JsonException)
            {
                if (ct.IsCancellationRequested) return;
                int code = (int?)socket.CloseStatus ?? 0;
                if (code == 4004 || code is >= 4010 and <= 4014)
                    throw new InvalidOperationException($"Discord Gateway rejected configuration ({code}).");
                if (code is 4007 or 4009 or 4003) Reset();
                Console.Error.WriteLine($"Gateway disconnected ({code}, {ex.GetType().Name}).");
            }
            finally { socket.Abort(); }
            Console.WriteLine($"Reconnecting in {retry}s...");
            await Task.Delay(retry * 1000, ct);
            retry = Math.Min(120, retry * 2);
        }
    }

    internal async Task SessionAsync(WebSocket socket, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(20000);
        var hello = await ReadAsync(socket, limit.Token);
        if (hello.GetProperty("op").GetInt32() != 10) throw new IOException();
        int interval = hello.GetProperty("d").GetProperty("heartbeat_interval").GetInt32();
        var timer = Task.Delay(RandomNumberGenerator.GetInt32(interval), ct);
        if (session == null)
        {
            string os = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";
            await SendAsync(socket, new { op = 2, d = new { token, intents = 512,
                properties = new { os, browser = "Runestone", device = "Runestone" } } }, ct);
        }
        else await SendAsync(socket, new { op = 6, d = new { token, session_id = session, seq } }, ct);

        bool awaitingAck = false;
        var incoming = ReadAsync(socket, ct);
        while (!ct.IsCancellationRequested)
        {
            // Keep a single receive outstanding. Heartbeats and replies share one writer.
            if (await Task.WhenAny(timer, incoming) == timer)
            {
                ct.ThrowIfCancellationRequested();
                if (awaitingAck) throw new IOException("Missing heartbeat ACK.");
                await SendAsync(socket, new { op = 1, d = seq }, ct);
                awaitingAck = true;
                timer = Task.Delay(interval, ct);
                continue;
            }

            var packet = await incoming;
            packet.TryGetProperty("d", out var data);
            switch (packet.GetProperty("op").GetInt32())
            {
                case 0:
                    seq = packet.GetProperty("s").GetInt64();
                    switch (packet.GetProperty("t").GetString())
                    {
                        case "READY":
                            botId = data.GetProperty("user").GetProperty("id").GetString();
                            session = data.GetProperty("session_id").GetString();
                            resumeUrl = data.GetProperty("resume_gateway_url").GetString();
                            retry = 5;
                            Console.WriteLine("Online. Mention the bot followed by fair d20+5 or use /roll for local dice. Ctrl+C to stop.");
                            break;
                        case "RESUMED":
                            retry = 5;
                            Console.WriteLine("Session resumed.");
                            break;
                        case "INTERACTION_CREATE":
                            _ = api.RespondAsync(data, ct);
                            break;
                        case "MESSAGE_CREATE" when botId != null:
                            _ = api.FairAsync(data, botId, ct);
                            break;
                    }
                    break;
                case 1:
                    await SendAsync(socket, new { op = 1, d = seq }, ct);
                    break;
                case 7: return;
                case 9:
                    if (data.ValueKind != JsonValueKind.True) Reset();
                    return;
                case 11: awaitingAck = false; break;
            }
            incoming = ReadAsync(socket, ct);
        }
    }

    private static async Task SendAsync(WebSocket socket, object payload, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(10000);
        await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(payload).AsMemory(),
            WebSocketMessageType.Text, true, timeout.Token);
    }

    private static async Task<JsonElement> ReadAsync(WebSocket socket, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        byte[] chunk = new byte[8192];
        while (true)
        {
            var frame = await socket.ReceiveAsync(chunk.AsMemory(), ct);
            if (frame.MessageType != WebSocketMessageType.Text || buffer.Length + frame.Count > 8_388_608)
                throw new IOException("Gateway closed or invalid frame.");
            buffer.Write(chunk, 0, frame.Count);
            if (frame.EndOfMessage)
                return JsonSerializer.Deserialize<JsonElement>(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        }
    }
}
