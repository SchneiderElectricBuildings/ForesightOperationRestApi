#:property TargetFramework=net10.0
#:property PublishAot=false
#:package DotNetEnv@3.2.0

// Read a property value, write a new value, and restore the original.
//
// This shows the read and write cycle and the all-or-nothing PATCH. It reads the
// current value of a property, writes a new value, reads it back, then restores the
// original so the server is left as it was found, also when a step fails after the
// write. With --demo-atomic it also shows that a PATCH with one invalid property
// writes nothing, by sending a different value next to an unknown property.
//
// Usage:
//     dotnet run --file ./read_write.cs -- --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16
//     dotnet run --file ./read_write.cs -- --id <object id> --property Value --value 16
//     dotnet run --file ./read_write.cs -- --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --demo-atomic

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
bool demoAtomic = false;
string? baseUrlArg = null;
bool insecure = false;
int timeout = 30;

for (int i = 0; i < args.Length; i++)
{
    string a = args[i];
    switch (a)
    {
        case "--demo-atomic": demoAtomic = true; break;
        case "--insecure": insecure = true; break;
        case "--help": PrintUsage(); return 0;
        case "--path": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --path"); return 2; } objectPath = args[i]; break;
        case "--id": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --id"); return 2; } objectId = args[i]; break;
        case "--property": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --property"); return 2; } property = args[i]; break;
        case "--value": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --value"); return 2; } value = args[i]; break;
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
if (value is null && !demoAtomic)
{
    Console.Error.WriteLine("give --value to write, or --demo-atomic to show the all-or-nothing PATCH");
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
string? original = null;
bool written = false;

// Writes the original value back and confirms it.
async Task<bool> Restore()
{
    var refused = await session.WriteAsync(id, new[] { new Dictionary<string, string> { ["name"] = property, ["value"] = original! } });
    string? now = await session.ReadValueAsync(id, property);
    Console.WriteLine($"restored to: {now ?? "none"}");
    if (refused.Count > 0 || now != original)
    {
        Console.Error.WriteLine("restore refused: " + (refused.Count > 0
            ? string.Join(", ", refused.Select(e => $"{e.Name}={e.Id} ({e.Message})"))
            : $"the value reads {now}, not {original}"));
        return false;
    }
    return true;
}

try
{
    id = objectId ?? await session.ResolveIdAsync(objectPath!);
    original = await session.ReadValueAsync(id, property);
    Console.WriteLine($"{property} is now: {original ?? "none"}");

    if (value is not null)
    {
        var errors = await session.WriteAsync(id, new[] { new Dictionary<string, string> { ["name"] = property, ["value"] = value } });
        if (errors.Count > 0)
        {
            Console.Error.WriteLine("write refused: " + string.Join(", ", errors.Select(e => $"{e.Name}={e.Id} ({e.Message})")));
            return 1;
        }
        written = original is not null;
        string? after = await session.ReadValueAsync(id, property);
        Console.WriteLine($"wrote {value}, read back: {after ?? "none"}");
        if (written)
        {
            written = false;
            if (!await Restore())
            {
                return 1;
            }
        }
    }

    if (demoAtomic)
    {
        // A value that differs from the current one, so an unchanged read-back shows it was not written.
        string candidate = double.TryParse(original, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double number)
            ? (number + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : (original != "1" ? "1" : "0");
        Console.WriteLine($"\nall-or-nothing PATCH: {property}={candidate}, which is valid, and one unknown property");
        var errors = await session.WriteAsync(id, new[]
        {
            new Dictionary<string, string> { ["name"] = property, ["value"] = candidate },
            new Dictionary<string, string> { ["name"] = "NoSuchProperty", ["value"] = "1" },
        });
        foreach (var e in errors)
        {
            Console.WriteLine($"  {e.Name}: {e.Id} {e.Message}");
        }
        string? now = await session.ReadValueAsync(id, property);
        if (now == original)
        {
            Console.WriteLine($"value after the refused batch: {now ?? "none"} (unchanged, {candidate} was not written either)");
        }
        else
        {
            Console.Error.WriteLine($"value after the refused batch: {now ?? "none"}, the batch was partly written");
            if (original is not null)
            {
                await Restore();
            }
            return 1;
        }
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
    // A step failed between the write and the restore. Put the original back.
    if (written)
    {
        try
        {
            await Restore();
        }
        catch (Exception ex) when (ex is ApiException or HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"could not restore {property} to {original} ({ex.Message})");
        }
    }
}

return 0;


void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --file ./read_write.cs -- (--path <path> | --id <id>) [--property Value] [--value <v>] [--demo-atomic]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --path <path>      object path, for example /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint");
    Console.WriteLine("  --id <id>          object id, as returned by a listing");
    Console.WriteLine("  --property <name>  property name (default: Value)");
    Console.WriteLine("  --value <v>        new value to write, as a string");
    Console.WriteLine("  --demo-atomic      show that one invalid property in a PATCH writes nothing");
    Console.WriteLine("  --base-url <url>   overrides FORESIGHT_REST_BASE_URL");
    Console.WriteLine("  --insecure         skip TLS certificate validation, lab first test only");
    Console.WriteLine("  --timeout <sec>    request timeout in seconds (default: 30)");
}


sealed record PropertyError(string Name, string Id, string Message);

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
        JsonElement payload = await SendAsync(HttpMethod.Get, $"/objects?path={Uri.EscapeDataString(path)}", null);
        JsonElement obj = payload.GetProperty("object");
        if (obj.TryGetProperty("error", out JsonElement error))
        {
            throw new ApiException($"cannot resolve '{path}': {Str(error, "message")}");
        }
        return obj.GetProperty("id").GetString()!;
    }

    public async Task<string?> ReadValueAsync(string id, string prop)
    {
        JsonElement payload = await SendAsync(HttpMethod.Get, $"/objects/{id}/values?properties={prop}", null);
        JsonElement obj = payload.GetProperty("object");
        if (obj.TryGetProperty("error", out JsonElement error))
        {
            throw new ApiException(Str(error, "message"));
        }
        if (obj.TryGetProperty("values", out JsonElement values) && values.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in values.EnumerateArray())
            {
                if (item.TryGetProperty("name", out JsonElement n) && n.GetString() == prop
                    && item.TryGetProperty("value", out JsonElement v))
                {
                    return v.GetString();
                }
            }
        }
        return null;
    }

    public async Task<List<PropertyError>> WriteAsync(string id, IEnumerable<Dictionary<string, string>> properties)
    {
        var body = new Dictionary<string, object> { ["properties"] = properties };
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
