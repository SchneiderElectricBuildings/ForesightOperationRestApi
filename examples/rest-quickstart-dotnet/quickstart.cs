#:property TargetFramework=net10.0
#:property PublishAot=false
#:package DotNetEnv@3.2.0

// Log on to a Foresight Operation server and read the object tree root.
//
// This is the smallest end-to-end check for a REST API client. It logs on with HTTP
// Basic authentication over HTTPS, keeps the CSPCID session cookie, reads the server
// object, and lists the children of the server.
//
// Usage:
//     dotnet run --file ./quickstart.cs
//     dotnet run --file ./quickstart.cs -- --path "/Server 1"
//     dotnet run --file ./quickstart.cs -- --insecure   # trust a self-signed lab cert, first test only

using System.Net;
using System.Text;
using System.Text.Json;
using DotNetEnv;

const string BaseUrlEnv = "FORESIGHT_REST_BASE_URL";
const string UserEnv = "FORESIGHT_REST_USER";
const string PasswordEnv = "FORESIGHT_REST_PASSWORD";

string path = "/Server 1";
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
        case "--path": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --path"); return 2; } path = args[i]; break;
        case "--base-url": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --base-url"); return 2; } baseUrlArg = args[i]; break;
        case "--timeout": if (++i >= args.Length || !int.TryParse(args[i], out timeout)) { Console.Error.WriteLine("--timeout must be an integer"); return 2; } break;
        default: Console.Error.WriteLine($"unknown option: {a}"); PrintUsage(); return 2;
    }
}

try { Env.Load(options: new LoadOptions(clobberExistingVars: false)); } catch (FileNotFoundException) { }

string? baseUrl = baseUrlArg ?? Environment.GetEnvironmentVariable(BaseUrlEnv);
string? user = Environment.GetEnvironmentVariable(UserEnv);
string? password = Environment.GetEnvironmentVariable(PasswordEnv);
var missing = new List<string>();
if (string.IsNullOrWhiteSpace(baseUrl)) missing.Add(BaseUrlEnv);
if (string.IsNullOrWhiteSpace(user)) missing.Add(UserEnv);
if (string.IsNullOrWhiteSpace(password)) missing.Add(PasswordEnv);
if (missing.Count > 0)
{
    Console.Error.WriteLine("set these in your environment or a .env file: " + string.Join(", ", missing));
    return 2;
}

using var session = new ForesightSession(baseUrl!, user!, password!, insecure, timeout);

try
{
    JsonElement root = await session.SendAsync(HttpMethod.Get, "/objects", null);
    JsonElement obj = root.GetProperty("object");
    Console.WriteLine($"logged on. server object: {Str(obj, "name")} ({Str(obj, "type")})");

    string encoded = Uri.EscapeDataString(path);
    JsonElement listing = await session.SendAsync(HttpMethod.Get, $"/objects/children?path={encoded}", null);
    JsonElement container = listing.GetProperty("object");
    // The server reports an unknown or forbidden path inside an HTTP 200 body.
    if (container.TryGetProperty("error", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object)
    {
        string failureId = failure.TryGetProperty("id", out JsonElement fid) ? fid.ToString() : "";
        Console.Error.WriteLine($"{path}: {Str(failure, "message")} (id {failureId})");
        return 1;
    }
    int count = 0;
    if (container.TryGetProperty("children", out JsonElement children) && children.ValueKind == JsonValueKind.Array)
    {
        count = children.GetArrayLength();
        Console.WriteLine($"children of {path}: {count}");
        foreach (JsonElement child in children.EnumerateArray())
        {
            string marker = child.TryGetProperty("isContainer", out JsonElement c) && c.ValueKind == JsonValueKind.True ? "/" : " ";
            Console.WriteLine($"  {marker} {Str(child, "name")}  ({Str(child, "type")})");
        }
    }
    else
    {
        Console.WriteLine($"children of {path}: 0");
    }
}
catch (HttpRequestException ex)
{
    int code = (int?)ex.StatusCode ?? 0;
    if (code == 401)
        Console.Error.WriteLine("HTTP 401: credentials rejected, or the session expired. Check the user and password.");
    else if (code == 400)
        Console.Error.WriteLine("HTTP 400: the interface may be disabled, or this is the HTTP port. Use the HTTPS port and confirm the interface is enabled.");
    else
        Console.Error.WriteLine($"network error: {ex.Message}. Check the base URL and the certificate (use --insecure for a self-signed lab server, first test only).");
    return 1;
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("network error: request timed out");
    return 1;
}

return 0;


static string Str(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) ? value.ToString() : "";

void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --file ./quickstart.cs -- [--path \"/Server 1\"] [--insecure] [--timeout 30]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --path <path>      object path to list the children of (default: /Server 1)");
    Console.WriteLine("  --base-url <url>   overrides FORESIGHT_REST_BASE_URL");
    Console.WriteLine("  --insecure         skip TLS certificate validation, lab first test only");
    Console.WriteLine("  --timeout <sec>    request timeout in seconds (default: 30)");
}


/// <summary>A minimal REST API session: Basic logon, then the CSPCID cookie.</summary>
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
        var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
        };
        if (insecure)
        {
            handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        }
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
    }

    /// <summary>Send a request and return the parsed JSON body. Basic is sent on logon only;
    /// later requests ride the CSPCID cookie held in the CookieContainer.</summary>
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
            string json = JsonSerializer.Serialize(body);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using HttpResponseMessage response = await _http.SendAsync(request);
        string raw = await response.Content.ReadAsStringAsync();
        _loggedOn = true;

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}", null, response.StatusCode);
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            using JsonDocument empty = JsonDocument.Parse("{}");
            return empty.RootElement.Clone();
        }
        using JsonDocument document = JsonDocument.Parse(raw);
        return document.RootElement.Clone();
    }

    public void Dispose() => _http.Dispose();
}
