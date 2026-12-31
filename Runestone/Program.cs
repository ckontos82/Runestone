using System.Text;
using Runestone;

Console.OutputEncoding = Encoding.UTF8;
if (args is ["--sample", var countText] && int.TryParse(countText, out int count) && count is >= 1 and <= 10000000)
{
    var dice = new SecureDice();
    int[] counts = new int[20];
    for (int i = 0; i < count; i++) counts[dice.Roll(20).Value - 1]++;
    Console.WriteLine($"d20 | {count:N0} local OS CSPRNG rolls | expected 5% per face");
    for (int i = 0; i < counts.Length; i++)
        Console.WriteLine($"{i + 1,2}  {counts[i],9}  {(double)counts[i] / count,9:P3}");
    Console.WriteLine("A sample measures observed frequencies, not unpredictability.");
    return 0;
}
if (args is ["--local", _] or ["--local", _, _])
{
    try
    {
        var result = new Roller(new SecureDice().Roll).Evaluate(args[1], args.Length == 3 ? args[2] : "normal");
        Console.WriteLine($"{result.Details} = {result.Total} | {result.Source}");
        return 0;
    }
    catch (FormatException e) { Console.Error.WriteLine(e.Message); return 1; }
}
if (args.Length != 0 && args is not ["--hybrid"])
{
    Console.WriteLine("Runestone [--hybrid]   |   --local \"d20+5\" [adv|dis]   |   --sample 1000000");
    return args is ["--help"] ? 0 : 1;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
Task background = Task.CompletedTask;
bool interactive = false;
try
{
    Console.WriteLine("Runestone  |  D&D dice for Discord");
    string guild = Environment.GetEnvironmentVariable("DISCORD_GUILD_ID")?.Trim() ?? "";
    if (guild.Length == 0 && !Console.IsInputRedirected)
    {
        interactive = true;
        Console.Write("Discord server ID: ");
        guild = Console.ReadLine()?.Trim() ?? "";
    }
    if (!ulong.TryParse(guild, out var number) || number == 0 || number.ToString() != guild)
        throw new InvalidOperationException("Set DISCORD_GUILD_ID to your numeric server ID.");
    string token = Secret("DISCORD_BOT_TOKEN");
    NoisePool? pool = args.Length == 1 ? new NoisePool() : null;
    string key = pool != null ? Secret("RANDOM_ORG_API_KEY") : "";
    using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
    {
        BaseAddress = new Uri("https://discord.com/api/v10/"), Timeout = TimeSpan.FromSeconds(15)
    };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("DiscordBot (https://discord.com/developers/docs, 1.0) Runestone/1.0");
    using var publicHttp = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        { MaxResponseContentBufferSize = 16384 };
    var api = new DiscordApi(client, token, guild, new Roller(new SecureDice(pool).Roll), new Quicknet(publicHttp));
    string endpoint = await api.StartAsync(stop.Token);
    if (pool != null) background = pool.PumpAsync(key, stop.Token);
    await new Gateway(token, endpoint, api).RunAsync(stop.Token);
    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 0; }
catch (Exception ex)
{
    Console.Error.WriteLine(ex switch
    {
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "Check your Discord bot token.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound }
            => "Check server ID and installation (bot + applications.commands).",
        HttpRequestException e => $"Discord HTTP error {(int?)e.StatusCode}. Check network or retry later.",
        InvalidOperationException e => e.Message,
        _ => $"Startup error ({ex.GetType().Name}). Check the configuration and network."
    });
    if (interactive) { Console.WriteLine("Press Enter to exit."); Console.ReadLine(); }
    return 1;
}
finally
{
    stop.Cancel();
    try { await background; } catch (OperationCanceledException) { }
}

string Secret(string name)
{
    var value = Environment.GetEnvironmentVariable(name)?.Trim();
    if (!string.IsNullOrEmpty(value)) return value;
    if (Console.IsInputRedirected) throw new InvalidOperationException($"Missing {name}.");
    interactive = true;
    Console.Write($"{name} (hidden, paste then Enter): ");
    var input = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Escape) throw new InvalidOperationException("Cancelled.");
        if (key.Key == ConsoleKey.Backspace && input.Length > 0) input.Length--;
        else if (!char.IsControl(key.KeyChar)) input.Append(key.KeyChar);
    }
    Console.WriteLine();
    value = input.ToString().Trim();
    return value.Length > 0 ? value : throw new InvalidOperationException($"Missing {name}.");
}
