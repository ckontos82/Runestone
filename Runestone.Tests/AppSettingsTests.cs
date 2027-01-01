using System.Text.Json;
using Xunit;

namespace Runestone.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("Runestone-");

    private async Task<AppSettings> Load(string json, bool hybrid = false)
    {
        await File.WriteAllTextAsync(Path.Combine(directory.FullName, "appsettings.json"), json);
        return await AppSettings.LoadAsync(directory.FullName, hybrid, default);
    }

    [Fact]
    public async Task NormalModeOnlyRequiresDiscordSettings()
    {
        var settings = await Load("""{"ServerId":" 1234567890123456789 ","BotToken":" test "}""");
        Assert.Equal("1234567890123456789", settings.ServerId);
        Assert.Equal("test", settings.BotToken);
        Assert.Empty(settings.RandomOrgApiKey);
    }

    [Fact]
    public async Task HybridModeRequiresKey()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Load("""{"ServerId":"123","BotToken":"test","RandomOrgApiKey":" "}""", true));
        Assert.Contains("RandomOrgApiKey", error.Message);
        var settings = await Load("""{"ServerId":"123","BotToken":"test","RandomOrgApiKey":" key "}""", true);
        Assert.Equal("key", settings.RandomOrgApiKey);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0123")]
    [InlineData("abc")]
    [InlineData("18446744073709551616")]
    [InlineData(null)]
    public async Task RejectsInvalidId(string? id)
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Load(JsonSerializer.Serialize(new { ServerId = id, BotToken = "private-value" })));
        Assert.Contains("ServerId", error.Message);
        Assert.DoesNotContain("private-value", error.Message);
    }

    [Fact]
    public async Task RejectsEmptyToken()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Load("""{"ServerId":"123","BotToken":" "}"""));
        Assert.Contains("BotToken", error.Message);
    }

    [Fact]
    public async Task MissingAndMalformedFilesFailBeforeLogin()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AppSettings.LoadAsync(directory.FullName, false, default));
        Assert.Contains("appsettings.json", error.Message);
        await Assert.ThrowsAsync<JsonException>(() => Load("{"));
    }

    public void Dispose() => directory.Delete(recursive: true);
}
