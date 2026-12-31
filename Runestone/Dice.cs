using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Runestone;

internal readonly record struct Face(int Value, bool Hybrid = false);

internal sealed class SecureDice(NoisePool? pool = null)
{
    public Face Roll(int sides)
    {
        if (sides is < 2 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(sides));

        while (pool != null && pool.TryTake(out ushort noise))
        {
            // Each candidate gets independent OS randomness, even after rejection.
            int sample = RandomNumberGenerator.GetInt32(65536) ^ noise;
            if (Map(sample, sides) is int face)
                return new Face(face, true);
        }
        // No network, time-based seed or non-cryptographic fallback.
        return new Face(RandomNumberGenerator.GetInt32(1, sides + 1));
    }

    internal static int? Map(int sample, int sides) =>
        sample < 65536 - 65536 % sides ? sample % sides + 1 : null;
}

internal sealed record Outcome(int Total, string Details, int Count, int HybridCount, int? Natural)
{
    public string Source => HybridCount switch
    {
        0 => "OS CSPRNG",
        _ when HybridCount == Count => "OS CSPRNG + RANDOM.ORG",
        _ => $"OS CSPRNG · RANDOM.ORG on {HybridCount}/{Count} dice"
    };
}

internal sealed partial class Roller(Func<int, Face> roll)
{
    private record Term(int Sign, int Count, int Sides, int Keep, bool Low);
    public const int MaxLength = 100;

    [GeneratedRegex(@"(?<sign>[+-]?) *(?:(?<count>[0-9]*)d(?<sides>[0-9]+)(?:(?<pick>kh|kl)(?<keep>[0-9]+))?|(?<mod>[0-9]+))",
        RegexOptions.NonBacktracking)]
    private static partial Regex TermPattern();

    private static int Number(Group g, int min, int max)
    {
        if (!int.TryParse(g.Value, out int n) || n < min || n > max)
            throw new FormatException($"Allowed range for {g.Name} is {min}–{max}.");
        return n;
    }

    public static void Validate(string input, string mode) => Parse(input, mode);

    private static List<Term> Parse(string input, string mode)
    {
        if (input.Length > MaxLength || mode is not ("normal" or "adv" or "dis"))
            throw new FormatException("Invalid length or mode.");
        var terms = new List<Term>();
        int pos = 0, dice = 0;
        string text = input.Trim().ToLowerInvariant();
        while (pos < text.Length)
        {
            Match match = TermPattern().Match(text, pos);
            if (!match.Success || match.Index != pos || terms.Count == 12)
                throw new FormatException("Use up to 12 terms, e.g. d20+5 or 2d6+1d4-2.");
            var g = match.Groups;
            if (pos > 0 && g["sign"].Length == 0)
                throw new FormatException("Separate terms with + or -.");
            int sign = g["sign"].Value == "-" ? -1 : 1;
            if (g["mod"].Success)
            {
                terms.Add(new(sign, 0, Number(g["mod"], 0, 9999), 0, false));
            }
            else
            {
                int count = g["count"].Length == 0 ? 1 : Number(g["count"], 1, 100);
                int sides = Number(g["sides"], 2, 1000);
                int keep = g["keep"].Success ? Number(g["keep"], 1, count) : count;
                bool low = g["pick"].Value == "kl";
                if (terms.Count == 0 && mode != "normal")
                {
                    if (sign < 0 || count != 1 || sides != 20 || g["pick"].Success)
                        throw new FormatException("Advantage/disadvantage needs a leading d20, e.g. d20+5.");
                    count = 2;
                    low = mode == "dis";
                }
                dice += count;
                terms.Add(new(sign, count, sides, keep, low));
            }
            pos = match.Index + match.Length;
            while (pos < text.Length && text[pos] == ' ') pos++;
        }
        if (dice is < 1 or > 100) throw new FormatException("Roll 1–100 dice in total.");
        if (mode != "normal" && (terms[0].Count == 0 || terms.Skip(1).Any(t => t.Sides == 20 && t.Count > 0)))
            throw new FormatException("Use one leading d20 for advantage/disadvantage.");
        return terms;
    }

    public Outcome Evaluate(string input, string mode = "normal")
    {
        // Spaces around operators are allowed, spaces inside numbers are not.
        if (input.Length > MaxLength) throw new FormatException("Expression too long.");
        var terms = Parse(input, mode);
        int total = 0, count = 0, hybrid = 0;
        int? natural = null;
        var parts = new List<string>();
        foreach (var t in terms)
        {
            var prefix = t.Sign < 0 ? "− " : parts.Count > 0 ? "+ " : "";
            if (t.Count == 0)
            {
                total += t.Sign * t.Sides;
                parts.Add(prefix + t.Sides);
                continue;
            }

            var faces = Enumerable.Range(0, t.Count).Select(_ => roll(t.Sides)).ToArray();
            count += t.Count;
            hybrid += faces.Count(x => x.Hybrid);
            var kept = Enumerable.Range(0, t.Count)
                .OrderBy(i => t.Low ? faces[i].Value : -faces[i].Value)
                .Take(t.Keep).ToHashSet();
            int subtotal = kept.Sum(i => faces[i].Value);
            total += t.Sign * subtotal;
            if (parts.Count == 0 && t.Sign > 0 && t.Sides == 20 && t.Keep == 1)
                natural = subtotal;
            var shown = faces.Select((f, i) => kept.Contains(i) ? $"{f.Value}" : $"~~{f.Value}~~");
            string pick = t.Keep == t.Count ? "" : (t.Low ? "kl" : "kh") + t.Keep;
            parts.Add($"{prefix}{t.Count}d{t.Sides}{pick} [{string.Join(", ", shown)}]");
        }
        return new(total, string.Join(" ", parts), count, hybrid, natural);
    }
}
