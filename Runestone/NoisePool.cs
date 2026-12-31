using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;

namespace Runestone;

// The optional provider runs independently. No roll waits for a web request.
internal sealed class NoisePool
{
    private readonly ConcurrentQueue<ushort> samples = new();
    private const int Bytes = 512;

    public bool TryTake(out ushort word) => samples.TryDequeue(out word);

    internal async Task<int> LoadAsync(HttpClient client, string key, CancellationToken ct)
    {
        var id = Guid.NewGuid().ToString("N");
        using var response = await client.PostAsJsonAsync("https://api.random.org/json-rpc/4/invoke",
            new { jsonrpc = "2.0", method = "generateBlobs", id,
                @params = new { apiKey = key, n = 1, size = Bytes * 8, format = "base64" } }, ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        if (body.GetProperty("id").GetString() != id || body.TryGetProperty("error", out _))
            throw new InvalidDataException();
        var result = body.GetProperty("result");
        var data = result.GetProperty("random").GetProperty("data");
        if (data.GetArrayLength() != 1) throw new InvalidDataException();
        byte[] bytes = data[0].GetBytesFromBase64();
        if (bytes.Length != Bytes) throw new InvalidDataException();
        int delay = Math.Max(10000, result.GetProperty("advisoryDelay").GetInt32());
        for (int i = 0; i < bytes.Length; i += 2)
            samples.Enqueue(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i)));
        return delay;
    }

    public async Task PumpAsync(string key, CancellationToken ct)
    {
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 32768
        };
        while (!ct.IsCancellationRequested)
        {
            int delay = 1000;
            if (samples.Count < 100)
            {
                try
                {
                    delay = await LoadAsync(client, key, ct);
                    Console.WriteLine("RANDOM.ORG batch ready.");
                }
                catch (Exception) when (!ct.IsCancellationRequested)
                {
                    Console.Error.WriteLine("RANDOM.ORG unavailable. Check key/quota. Retrying in 15 minutes.");
                    delay = 900000;
                }
            }
            await Task.Delay(delay, ct);
        }
    }
}
