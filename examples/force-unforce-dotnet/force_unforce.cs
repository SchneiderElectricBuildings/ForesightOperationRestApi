#:property TargetFramework=net10.0
#:property PublishAot=false
#:package DotNetEnv@3.2.0

// Force a value, optionally until a time, then release it.
//
// This shows the force lifecycle. It reads the current value, forces a new value,
// confirms the forced flag, optionally forces until a time a few seconds ahead, then
// releases the force and confirms the value returned to its normal source.
//
// A force has real-world effect. This example releases what it forces, also when a step
// fails after the force, and confirms the release by reading the forced flag again.
//
// Usage:
//     dotnet run --file ./force_unforce.cs -- --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90
//     dotnet run --file ./force_unforce.cs -- --id <object id> --value 90 --until-seconds 30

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
string? value = null;
int? untilSeconds = null;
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
        case "--value": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --value"); return 2; } value = args[i]; break;
        case "--until-seconds": if (++i >= args.Length || !int.TryParse(args[i], out int us)) { Console.Error.WriteLine("--until-seconds must be an integer"); return 2; } untilSeconds = us; break;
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
if (value is null)
{
    Console.Error.WriteLine("--value is required");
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

using var session = new ForesightSession(baseUrl!, user!, password!, insecure, timeout);
string id = "";
bool forced = false;

// Unforces the value and confirms the forced flag is gone.
async Task<bool> Release()
{
    var refused = await session.WriteAsync(id, new Dictionary<string, string> { ["name"] = property, ["forceState"] = "unforce" });
    if (refused.Count > 0)
    {
        Console.Error.WriteLine("unforce refused: " + string.Join(", ", refused.Select(e => $"{e.Name}={e.Id}")));
        return false;
    }
    JsonElement? after = await session.ReadAsync(id, property);
    Console.WriteLine($"{property} released: {Describe(after)}");
    return !IsForced(after);
}

try
{
    id = objectId ?? await session.ResolveIdAsync(objectPath!);
    Console.WriteLine($"{property} before: {Describe(await session.ReadAsync(id, property))}");

    var prop = new Dictionary<string, string> { ["name"] = property, ["value"] = value!, ["forceState"] = "force" };
    if (untilSeconds is { } seconds)
    {
        string until = DateTime.UtcNow.AddSeconds(seconds).ToString("yyyy-MM-ddTHH:mm:ssZ");
        prop["forceUntil"] = until;
        Console.WriteLine($"forcing {value} until {until}");
    }
    else
    {
        Console.WriteLine($"forcing {value}");
    }

    var errors = await session.WriteAsync(id, prop);
    if (errors.Count > 0)
    {
        Console.Error.WriteLine("force refused: " + string.Join(", ", errors.Select(e => $"{e.Name}={e.Id} ({e.Message})")));
        return 1;
    }
    forced = true;
    Console.WriteLine($"{property} forced: {Describe(await session.ReadAsync(id, property))}");

    if (untilSeconds is { } s)
    {
        int wait = s + 5;
        Console.WriteLine($"waiting {wait} s for the server to release the timed force...");
        await Task.Delay(TimeSpan.FromSeconds(wait));
        JsonElement? after = await session.ReadAsync(id, property);
        Console.WriteLine($"{property} after the window: {Describe(after)}");
        if (IsForced(after))
        {
            Console.Error.WriteLine("the server did not release the timed force, releasing it now");
            return 1;
        }
        forced = false;
    }
    else
    {
        if (!await Release())
        {
            return 1;
        }
        forced = false;
    }
}
catch (ApiException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine(ex.StatusCode is { } code ? $"HTTP {(int)code}: {ex.Message}" : $"network error: {ex.Message}");
    return 1;
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("network error: request timed out");
    return 1;
}
finally
{
    // Whatever happened after the force, do not leave it in place.
    if (forced)
    {
        try
        {
            if (!await Release())
            {
                Console.Error.WriteLine($"the force is still in place. Release {property} in WorkStation.");
            }
        }
        catch (Exception ex) when (ex is ApiException or HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"could not release the force ({ex.Message}). Release {property} in WorkStation.");
        }
    }
}

return 0;

static bool IsForced(JsonElement? item) =>
    item is { } element && element.TryGetProperty("isForced", out JsonElement f) && f.ValueKind == JsonValueKind.True;


static string Describe(JsonElement? item)
{
    if (item is not { } element)
    {
        return "none";
    }
    string value = element.TryGetProperty("value", out JsonElement v) ? v.ToString() : "none";
    bool forced = element.TryGetProperty("isForced", out JsonElement f) && f.ValueKind == JsonValueKind.True;
    return forced ? $"{value} (forced)" : value;
}

void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --file ./force_unforce.cs -- (--path <path> | --id <id>) --value <v> [--until-seconds <n>]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --path <path>         object path, for example /Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command");
    Console.WriteLine("  --id <id>             object id, as returned by a listing");
    Console.WriteLine("  --property <name>     property name (default: Value)");
    Console.WriteLine("  --value <v>           value to force, as a string (required)");
    Console.WriteLine("  --until-seconds <n>   force until this many seconds ahead, then let the server release it");
    Console.WriteLine("  --base-url <url>      overrides FORESIGHT_REST_BASE_URL");
    Console.WriteLine("  --insecure            skip TLS certificate validation, lab first test only");
    Console.WriteLine("  --timeout <sec>       request timeout in seconds (default: 30)");
}


sealed record PropertyError(string Name, string Id, string Message);

sealed class ApiException(string message) : Exception(message);

sealed class ForesightSession : IDisposable
{
    private readonly HttpClient _http;
    private readonly HttpClientHandler _handler;
    private readonly string _base;
    private readonly string _auth;
    private bool _loggedOn;

    public ForesightSession(string baseUrl, string user, string password, bool insecure, int timeoutSeconds)
    {
        _base = baseUrl.TrimEnd('/') + "/restapi/v1";
        _auth = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"));
        _handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
        if (insecure)
        {
            _handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        }
        _http = new HttpClient(_handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
    }

    public async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body)
    {
        try
        {
            return await SendOnceAsync(method, path, body);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized && _loggedOn)
        {
            // An idle session ends after 180 seconds, and the server refuses a request that still
            // carries its cookie. Drop the cookie and log on again, once.
            foreach (Cookie cookie in _handler.CookieContainer.GetCookies(new Uri(_base)))
            {
                cookie.Expired = true;
            }
            _loggedOn = false;
            return await SendOnceAsync(method, path, body);
        }
    }

    private async Task<JsonElement> SendOnceAsync(HttpMethod method, string path, object? body)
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
            throw new ApiException($"cannot resolve '{path}': {Str(error, "message")}");
        }
        return obj.GetProperty("id").GetString()!;
    }

    public async Task<JsonElement?> ReadAsync(string id, string prop)
    {
        JsonElement obj = (await SendAsync(HttpMethod.Get, $"/objects/{id}/values?properties={prop}", null)).GetProperty("object");
        if (obj.TryGetProperty("error", out JsonElement error))
        {
            throw new ApiException(Str(error, "message"));
        }
        if (obj.TryGetProperty("values", out JsonElement values) && values.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in values.EnumerateArray())
            {
                if (item.TryGetProperty("name", out JsonElement n) && n.GetString() == prop)
                {
                    return item;
                }
            }
        }
        return null;
    }

    public async Task<List<PropertyError>> WriteAsync(string id, Dictionary<string, string> prop)
    {
        var body = new Dictionary<string, object> { ["properties"] = new[] { prop } };
        JsonElement payload = await SendAsync(HttpMethod.Patch, $"/objects/{id}", body);
        var result = new List<PropertyError>();
        if (payload.TryGetProperty("object", out JsonElement obj)
            && obj.TryGetProperty("propertyErrors", out JsonElement errors)
            && errors.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement entry in errors.EnumerateArray())
            {
                JsonElement err = entry.GetProperty("error");
                result.Add(new PropertyError(Str(entry, "name"), Str(err, "id"), Str(err, "message")));
            }
        }
        return result;
    }

    private static string Str(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) ? value.ToString() : "";

    public void Dispose() => _http.Dispose();
}
