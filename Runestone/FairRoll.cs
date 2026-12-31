using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Runestone;

// RS1. Only a player's original Discord message and a fixed future beacon enter the draw.
internal sealed record FairRoll(string Id, string Dice, string Mode, long Round)
{
    internal const long Genesis = 1692803367000;
    internal long Due => Genesis + (Round - 1) * 3000;

    public static FairRoll Parse(string id, string command)
    {
        if (!ulong.TryParse(id, out var snowflake) || snowflake.ToString() != id)
            throw new FormatException("Invalid Discord message ID.");
        long elapsed = (long)(snowflake >> 22) + 1420070400000 - Genesis;
        if (elapsed < 0) throw new FormatException("Message predates Quicknet.");
        // Earliest scheduled publication at or after message time + 3000 ms.
        long round = 1 + (elapsed + 3000 + 2999) / 3000;
        if (command.Length > 120 || !Regex.IsMatch(command, @"\A[0-9a-zA-Z+ -]+\z"))
            throw new FormatException("Use fair d20+5 adv, fair d20 dis or fair 4d6kh3.");
        string[] words = command.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2 || words[0] != "fair") throw new FormatException("Use fair d20+5 adv.");
        string mode = words[^1] is "adv" or "dis" ? words[^1] : "normal";
        string text = string.Join(' ', words[1..(mode == "normal" ? words.Length : words.Length - 1)]);
        Roller.Validate(text, mode);
        return new(id, text.Replace(" ", ""), mode, round);
    }

    public (Outcome Result, string Receipt) Draw(string randomness)
    {
        if (!Regex.IsMatch(randomness, @"\A[0-9a-f]{64}\z")) throw new InvalidDataException();
        int block = 0, offset = 0;
        byte[] bytes = [];
        List<int> faces = [];
        Face Next(int sides)
        {
            while (true)
            {
                if (offset == bytes.Length)
                {
                    string input = FormattableString.Invariant($"RS1|{Id}|{Round}|{Dice}|{Mode}|{randomness}|{block++}");
                    bytes = SHA256.HashData(Encoding.ASCII.GetBytes(input));
                    offset = 0;
                }
                int sample = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset));
                offset += 2;
                if (SecureDice.Map(sample, sides) is not int face) continue;
                faces.Add(face);
                return new Face(face);
            }
        }
        var result = new Roller(Next).Evaluate(Dice, Mode);
        var receipt = FormattableString.Invariant($"RS1|{Id}|{Round}|{Dice}|{Mode}|{string.Join(',', faces)}|{result.Total}");
        return (result, receipt);
    }
}

// HTTPS cross-check. This is not a BLS verifier. See the separate player verifier.
internal sealed class Quicknet(HttpClient client)
{
    public const string Chain = "52db9ba70e0cc0f6eaf7803dd07447a1f5477735fd3f661792ba94600c84e971";
    private static readonly string[] Hosts = ["api.drand.sh", "api2.drand.sh", "drand.cloudflare.com"];
    private record Beacon(long Round, string? Randomness, string? Signature);

    private async Task<string?> Fetch(string host, long round, CancellationToken ct)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(4000);
            using var response = await client.GetAsync($"https://{host}/{Chain}/public/{round}", timeout.Token);
            if (!response.IsSuccessStatusCode) return null;
            var b = await response.Content.ReadFromJsonAsync<Beacon>(timeout.Token);
            if (b?.Round != round || b.Signature?.Length != 96) throw new InvalidDataException();
            var digest = Convert.ToHexStringLower(SHA256.HashData(Convert.FromHexString(b.Signature)));
            if (digest != b.Randomness) throw new InvalidDataException();
            return digest;
        }
        catch (HttpRequestException) { return null; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
    }

    internal async Task<string?> CrossCheck(long round, CancellationToken ct)
    {
        var answers = await Task.WhenAll(Hosts.Select(h => Fetch(h, round, ct)));
        var valid = answers.OfType<string>().ToArray();
        if (valid.Distinct().Count() > 1) throw new InvalidDataException("Relay mismatch.");
        return valid.Length >= 2 ? valid[0] : null;
    }

    public async Task<string> GetAsync(FairRoll roll, CancellationToken ct)
    {
        long wait = roll.Due + 500 - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (wait > 60000) throw new InvalidOperationException("Check the system clock.");
        if (wait > 0) await Task.Delay((int)wait, ct);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            if (attempt > 0) await Task.Delay(1000 * attempt, ct);
            if (await CrossCheck(roll.Round, ct) is string value) return value;
        }
        throw new IOException("Quicknet unavailable.");
    }
}
