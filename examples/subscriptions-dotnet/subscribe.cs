#:property TargetFramework=net10.0
#:property PublishAot=false
#:package DotNetEnv@3.2.0

// Subscribe to a value and receive changes by long poll.
//
// This creates a subscription on one property, polls it, and prints each value change.
// The first poll returns the current value. Each later poll waits up to 10 seconds and
// returns as soon as the value changes. The subscription is deleted on exit.
//
// Usage:
//     dotnet run --file ./subscribe.cs -- --path "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature"
//     dotnet run --file ./subscribe.cs -- --id <object id> --polls 20

using System.Net;
using System.Text;
using System.Text.Json;
using DotNetEnv;

const string BaseUrlEnv = "FORESIGHT_REST_BASE_URL";
const string UserEnv = "FORESIGHT_REST_USER";
const string PasswordEnv = "FORESIGHT_REST_PASSWORD";

string? objectPath = null;
string? objectId = null;
string property = "Value";
int polls = 12;
string? baseUrlArg = null;
bool insecure = false;
int timeout = 30;

for (int i = 0; i < args.Length; i++)
{
    string a = args[i];
    switch (a)
    {
        case "--insecure": insecure = true; break;
        case "--help": PrintUsage(); return 0;
        case "--path": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --path"); return 2; } objectPath = args[i]; break;
        case "--id": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --id"); return 2; } objectId = args[i]; break;
        case "--property": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --property"); return 2; } property = args[i]; break;
        case "--polls": if (++i >= args.Length || !int.TryParse(args[i], out polls)) { Console.Error.WriteLine("--polls must be an integer"); return 2; } break;
        case "--base-url": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --base-url"); return 2; } baseUrlArg = args[i]; break;
        case "--timeout": if (++i >= args.Length || !int.TryParse(args[i], out timeout)) { Console.Error.WriteLine("--timeout must be an integer"); return 2; } break;
        default: Console.Error.WriteLine($"unknown option: {a}"); PrintUsage(); return 2;
    }
}

if (objectPath is null == objectId is null)
{
    Console.Error.WriteLine("give exactly one of --path or --id");
    return 2;
}

try { Env.Load(options: new LoadOptions(clobberExistingVars: false)); } catch (FileNotFoundException) { }

string? baseUrl = baseUrlArg ?? Environment.GetEnvironmentVariable(BaseUrlEnv);
string? user = Environment.GetEnvironmentVariable(UserEnv);
string? password = Environment.GetEnvironmentVariable(PasswordEnv);
if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
{
    Console.Error.WriteLine($"set {BaseUrlEnv}, {UserEnv} and {PasswordEnv} in your environment or a .env file");
    return 2;
}

using var session = new ForesightSession(baseUrl!, user!, password!, insecure, Math.Max(timeout, 15));
long? subscriptionId = null;
int exitCode = 0;
// Ctrl+C lets the current poll finish, at most 10 s, then the subscription is deleted.
bool interrupted = false;
Console.CancelKeyPress += (_, e) =>
{
    if (interrupted)
    {
        return;
    }
    e.Cancel = true;
    interrupted = true;
    Console.Error.WriteLine("\ninterrupted, deleting the subscription after the current poll");
};

try
{
    string id = objectId ?? await session.ResolveIdAsync(objectPath!);
    var createBody = new Dictionary<string, object>
    {
        ["subscriptions"] = new[]
        {
            new Dictionary<string, object> { ["objectProperty"] = new Dictionary<string, string> { ["id"] = id, ["name"] = property } },
        },
    };
    JsonElement created = await session.SendAsync(HttpMethod.Post, "/subscriptions", createBody);
    if (created.TryGetProperty("subscriptions", out JsonElement sub)
        && sub.TryGetProperty("subscriptionId", out JsonElement sid))
    {
        subscriptionId = sid.GetInt64();
    }
    // A refused item, for example an id that does not exist, comes back here and is never polled.
    if (created.TryGetProperty("subscriptions", out JsonElement createdSub)
        && createdSub.TryGetProperty("subscriptionErrors", out JsonElement refused)
        && refused.ValueKind == JsonValueKind.Array && refused.GetArrayLength() > 0)
    {
        foreach (JsonElement e in refused.EnumerateArray())
        {
            JsonElement err = e.TryGetProperty("error", out JsonElement x) ? x : default;
            Console.Error.WriteLine($"subscription refused for {Str(e, "name")}: "
                + (err.ValueKind == JsonValueKind.Object ? $"{Str(err, "message")} (id {Str(err, "id")})" : "no reason given"));
        }
        exitCode = 1;
        return exitCode;
    }
    if (subscriptionId is null)
    {
        Console.Error.WriteLine($"could not create a subscription: {created.GetRawText()}");
        return 1;
    }
    Console.WriteLine($"subscription {subscriptionId} created on {property}");
    Console.WriteLine($"polling up to {polls} times, each poll waits up to 10 s for a change");

    for (int poll = 1; poll <= polls; poll++)
    {
        if (interrupted)
        {
            break;
        }
        JsonElement result = await session.SendAsync(HttpMethod.Get, $"/subscriptions/{subscriptionId}", null);
        if (!result.TryGetProperty("subscriptions", out JsonElement s))
        {
            Console.WriteLine($"poll {poll}: no change");
            continue;
        }
        if (s.TryGetProperty("error", out JsonElement error))
        {
            Console.Error.WriteLine($"poll {poll}: {Str(error, "message")} (id {Str(error, "id")})");
            exitCode = 1;
            break;
        }
        if (s.TryGetProperty("items", out JsonElement items) && items.ValueKind == JsonValueKind.Array && items.GetArrayLength() > 0)
        {
            foreach (JsonElement item in items.EnumerateArray())
            {
                JsonElement pv = item.GetProperty("propertyValue");
                string val = pv.TryGetProperty("value", out JsonElement v) ? v.ToString() : "";
                Console.WriteLine($"poll {poll}: {val}  at {Str(item, "propertyPath")}");
            }
        }
        else if (poll == 1)
        {
            // The first poll returns the current value of every subscribed property. Nothing back means
            // the server accepted a property it will never deliver, usually a misspelled name.
            Console.Error.WriteLine($"poll 1 returned no value. Check that {property} is a property of the object.");
            exitCode = 1;
            break;
        }
        else
        {
            Console.WriteLine($"poll {poll}: no change");
        }
    }
    if (interrupted && exitCode == 0)
    {
        exitCode = 130;
    }
}
catch (ApiException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    exitCode = 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine(ex.StatusCode is { } code ? $"HTTP {(int)code}: {ex.Message}" : $"network error: {ex.Message}");
    exitCode = 1;
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("network error: request timed out");
    exitCode = 1;
}
finally
{
    if (subscriptionId is not null)
    {
        try
        {
            await session.SendAsync(HttpMethod.Delete, $"/subscriptions/{subscriptionId}", null);
            Console.WriteLine($"subscription {subscriptionId} deleted");
        }
        catch (Exception) { /* best effort on cleanup */ }
    }
}

return exitCode;


static string Str(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) ? value.ToString() : "";

void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --file ./subscribe.cs -- (--path <path> | --id <id>) [--property Value] [--polls 12]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --path <path>      object path, for example /Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature");
    Console.WriteLine("  --id <id>          object id, as returned by a listing");
    Console.WriteLine("  --property <name>  property name (default: Value)");
    Console.WriteLine("  --polls <n>        how many long polls to make before exiting (default: 12)");
    Console.WriteLine("  --base-url <url>   overrides FORESIGHT_REST_BASE_URL");
    Console.WriteLine("  --insecure         skip TLS certificate validation, lab first test only");
    Console.WriteLine("  --timeout <sec>    request timeout in seconds (default: 30)");
}


sealed class ApiException(string message) : Exception(message);

sealed class ForesightSession : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _base;
    private readonly string _auth;
    private bool _loggedOn;

    public ForesightSession(string baseUrl, string user, string password, bool insecure, int timeoutSeconds)
    {
        _base = baseUrl.TrimEnd('/') + "/restapi/v1";
        _auth = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"));
        var handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
        if (insecure)
        {
            handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        }
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
    }

    public async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, _base + path);
        request.Headers.Add("Accept", "application/json");
        if (!_loggedOn)
        {
            request.Headers.TryAddWithoutValidation("Authorization", _auth);
        }
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        }
        using HttpResponseMessage response = await _http.SendAsync(request);
        string raw = await response.Content.ReadAsStringAsync();
        _loggedOn = true;
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}", null, response.StatusCode);
        }
        using JsonDocument document = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return document.RootElement.Clone();
    }

    public async Task<string> ResolveIdAsync(string path)
    {
        JsonElement obj = (await SendAsync(HttpMethod.Get, $"/objects?path={Uri.EscapeDataString(path)}", null)).GetProperty("object");
        if (obj.TryGetProperty("error", out JsonElement error))
        {
            throw new ApiException($"cannot resolve '{path}': {(error.TryGetProperty("message", out JsonElement m) ? m.ToString() : "")}");
        }
        return obj.GetProperty("id").GetString()!;
    }

    public void Dispose() => _http.Dispose();
}
