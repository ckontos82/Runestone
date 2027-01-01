using System.Text.Json;

namespace Runestone;

internal sealed class AppSettings
{
    public string ServerId { get; init; } = "";
    public string BotToken { get; init; } = "";
    public string RandomOrgApiKey { get; init; } = "";

    public static async Task<AppSettings> LoadAsync(string directory, bool hybrid, CancellationToken ct)
    {
        string path = Path.Combine(directory, "appsettings.json");
        if (!File.Exists(path))
            throw new InvalidOperationException($"Configuration file not found: {path}");

        string json = await File.ReadAllTextAsync(path, ct);
        var settings = JsonSerializer.Deserialize<AppSettings>(json)
            ?? throw new InvalidOperationException("Invalid appsettings.json configuration.");

        string guild = settings.ServerId?.Trim() ?? "";
        if (!ulong.TryParse(guild, out var number) || number == 0 || number.ToString() != guild)
            throw new InvalidOperationException("Invalid ServerId in appsettings.json.");
        if (string.IsNullOrWhiteSpace(settings.BotToken))
            throw new InvalidOperationException("Missing BotToken in appsettings.json.");
        if (hybrid && string.IsNullOrWhiteSpace(settings.RandomOrgApiKey))
            throw new InvalidOperationException("RandomOrgApiKey is required for hybrid mode.");

        return new AppSettings
        {
            ServerId = guild,
            BotToken = settings.BotToken.Trim(),
            RandomOrgApiKey = settings.RandomOrgApiKey?.Trim() ?? ""
        };
    }
}
