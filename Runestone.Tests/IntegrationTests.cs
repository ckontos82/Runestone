using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using Xunit;

namespace Runestone.Tests;

public sealed class IntegrationTests
{
    private sealed class Stub(Func<HttpRequestMessage, JsonElement, object> handler) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var body = req.Content == null ? default : await req.Content.ReadFromJsonAsync<JsonElement>(ct);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(handler(req, body)) };
        }
    }

    [Theory]
    [InlineData(512)]
    [InlineData(511)]
    public async Task ValidateAndConsumeBatchOnce(int size)
    {
        using var http = new HttpClient(new Stub((req, data) =>
        {
            Assert.Null(req.Headers.Authorization);
            Assert.Equal("api.random.org", req.RequestUri!.Host);
            Assert.Equal(4096, data.GetProperty("params").GetProperty("size").GetInt32());
            return new { id = data.GetProperty("id").GetString(),
                result = new { advisoryDelay = 22000, random = new { data = new[] { new byte[size] } } } };
        }));
        var pool = new NoisePool();
        var dice = new SecureDice(pool);
        if (size == 512)
        {
            Assert.Equal(22000, await pool.LoadAsync(http, "fake", default));
            for (int i = 0; i < 256; i++)
                Assert.True(dice.Roll(8).Hybrid);
        }
        else await Assert.ThrowsAsync<InvalidDataException>(() => pool.LoadAsync(http, "fake", default));
        Assert.False(dice.Roll(8).Hybrid);
    }

    private static object Interaction(string dice = "d20+5", string guild = "22") => new
    {
        type = 2, id = "33", token = "ticket", guild_id = guild,
        member = new { user = new { id = "44" } },
        data = new { name = "roll", options = new object[] {
            new { name = "dice", value = dice }, new { name = "secret", value = true },
            new { name = "label", value = "Ray of Frost" } } }
    };

    [Fact]
    public void ErrorsStayPrivateAndOtherServersAreIgnored()
    {
        using var http = new HttpClient();
        var api = new DiscordApi(http, "fake", "22", new Roller(_ => throw new Exception()));
        Assert.Null(api.Reply(JsonSerializer.SerializeToElement(Interaction(guild: "23"))));
        var error = JsonSerializer.SerializeToElement(api.Reply(JsonSerializer.SerializeToElement(Interaction("d0"))));
        Assert.Equal(64, error.GetProperty("data").GetProperty("flags").GetInt32());
    }

    [Fact]
    public async Task RegisterIdentifyRollHeartbeatResumeAndReset()
    {
        var result = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? auth = null, path = null;
        using var http = new HttpClient(new Stub((request, json) =>
        {
            var route = request.RequestUri!.AbsolutePath;
            if (route.EndsWith("/callback"))
            {
                auth = request.Headers.Authorization?.ToString();
                path = route;
                result.TrySetResult(json);
                return new { };
            }
            Assert.Equal("Bot fake", request.Headers.Authorization?.ToString());
            if (route == "/applications/@me") return new { id = "11" };
            if (route == "/gateway/bot") return new { url = "wss://gateway.discord.gg", session_start_limit = new { remaining = 1 } };
            Assert.Equal("/applications/11/guilds/22/commands", route);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("roll", json.GetProperty("name").GetString());
            return new { id = "77" };
        })) { BaseAddress = new Uri("https://discord.com/") };
        var api = new DiscordApi(http, "fake", "22", new Roller(_ => new(20)));
        var gateway = new Gateway("fake", await api.StartAsync(default), api);
        object hello = new { op = 10, d = new { heartbeat_interval = 45000 } };
        using var socket = new Script(hello,
            new { op = 0, t = "READY", s = 1, d = new { user = new { id = "11" }, session_id = "abc", resume_gateway_url = "wss://gateway.discord.gg" } },
            new { op = 0, t = "INTERACTION_CREATE", s = 2, d = Interaction() },
            new { op = 1 }, new { op = 11 }, new { op = 7 });
        await gateway.SessionAsync(socket, default);
        Assert.Equal(2, socket.Sent[0].GetProperty("op").GetInt32());
        Assert.Equal(512, socket.Sent[0].GetProperty("d").GetProperty("intents").GetInt32());
        Assert.Equal(2, socket.Sent.Last().GetProperty("d").GetInt32());
        var reply = (await result.Task.WaitAsync(TimeSpan.FromSeconds(3))).GetProperty("data");
        Assert.Null(auth);
        Assert.Equal("/interactions/33/ticket/callback", path);
        Assert.Equal(64, reply.GetProperty("flags").GetInt32());
        Assert.Contains("Ray of Frost  ·  25  ·  Natural 20", reply.GetProperty("embeds")[0].GetProperty("title").GetString());
        using var resumed = new Script(hello, new { op = 9, d = false });
        await gateway.SessionAsync(resumed, default);
        Assert.Equal(6, resumed.Sent[0].GetProperty("op").GetInt32());
        Assert.Equal(2, resumed.Sent[0].GetProperty("d").GetProperty("seq").GetInt32());
        using var fresh = new Script(hello, new { op = 7 });
        await gateway.SessionAsync(fresh, default);
        Assert.Equal(2, fresh.Sent[0].GetProperty("op").GetInt32());
    }

    private sealed class Script(params object[] frames) : WebSocket
    {
        public List<JsonElement> Sent { get; } = [];
        private int index;
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken ct)
        {
            byte[] data = JsonSerializer.SerializeToUtf8Bytes(frames[index++]);
            data.CopyTo(buffer.AsSpan());
            return Task.FromResult(new WebSocketReceiveResult(data.Length, WebSocketMessageType.Text, true));
        }
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, bool end, CancellationToken ct)
        {
            Sent.Add(JsonSerializer.Deserialize<JsonElement>(buffer.AsSpan()));
            return Task.CompletedTask;
        }
        public override WebSocketState State => WebSocketState.Open;
        public override string? SubProtocol => null;
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override void Abort() { }
        public override void Dispose() { }
        public override Task CloseAsync(WebSocketCloseStatus status, string? reason, CancellationToken ct) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus status, string? reason, CancellationToken ct) => Task.CompletedTask;
    }
}
