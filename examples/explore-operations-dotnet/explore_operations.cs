#:property TargetFramework=net10.0
#:property PublishAot=false
#:package DotNetEnv@3.2.0

// Download the REST API specification and list the operations it declares.
//
// The specification is served only while an administrator has opened the access window
// with the Grant specification access command in WorkStation. This script logs on,
// downloads the YAML from /restapi/yaml, saves it, and prints the operations it finds.
// It uses a light line-based scan of the OpenAPI 'paths' section, so it needs no YAML
// library. For full parsing, open the saved file in an OpenAPI tool.
//
// Usage:
//     dotnet run --file ./explore_operations.cs
//     dotnet run --file ./explore_operations.cs -- --save restapi.yaml
//     dotnet run --file ./explore_operations.cs -- --insecure

using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using DotNetEnv;

const string BaseUrlEnv = "FORESIGHT_REST_BASE_URL";
const string UserEnv = "FORESIGHT_REST_USER";
const string PasswordEnv = "FORESIGHT_REST_PASSWORD";
var httpMethods = new HashSet<string> { "get", "post", "put", "patch", "delete", "head", "options" };

string save = "restapi.yaml";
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
        case "--save": if (++i >= args.Length) { Console.Error.WriteLine("missing value for --save"); return 2; } save = args[i]; break;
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

string auth = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"));
string url = baseUrl!.TrimEnd('/') + "/restapi/yaml";

var handler = new HttpClientHandler();
if (insecure)
{
    handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
}
using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeout) };

string body;
try
{
    using var request = new HttpRequestMessage(HttpMethod.Get, url);
    request.Headers.TryAddWithoutValidation("Authorization", auth);
    using HttpResponseMessage response = await http.SendAsync(request);
    body = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        int code = (int)response.StatusCode;
        if (code == 403)
            Console.Error.WriteLine(
                "HTTP 403: the specification access window is closed.\n" +
                "Ask an administrator to run Grant specification access on the REST API\n" +
                "Server Configuration object in WorkStation, then run this again within 3 minutes.");
        else if (code == 401)
            Console.Error.WriteLine("HTTP 401: credentials rejected. Check the user and password.");
        else
            Console.Error.WriteLine($"HTTP {code}: {response.ReasonPhrase}");
        return 1;
    }
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("network error: request timed out");
    return 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"network error: {ex.Message}");
    return 1;
}

if (string.IsNullOrWhiteSpace(body))
{
    Console.Error.WriteLine("unexpected response: empty or non-YAML body");
    return 1;
}

File.WriteAllText(save, body, new UTF8Encoding(false));
string? version = VersionOf(body);
// /any_resource is a placeholder the specification lists first, not an operation of the server.
List<(string Method, string Path)> operations = ListOperations(body, httpMethods).Where(op => op.Path != "/any_resource").ToList();

Console.WriteLine($"specification version: {version ?? "unknown"}");
Console.WriteLine($"saved to: {save}");
Console.WriteLine($"operations: {operations.Count}");
foreach (var (method, path) in operations)
{
    Console.WriteLine($"  {method,-7} {path}");
}

return 0;


static string? VersionOf(string yaml)
{
    Match match = Regex.Match(yaml, @"^\s*version:\s*['""]?([0-9][0-9.]*)['""]?\s*$", RegexOptions.Multiline);
    return match.Success ? match.Groups[1].Value : null;
}

static List<(string Method, string Path)> ListOperations(string yaml, HashSet<string> methods)
{
    var operations = new List<(string, string)>();
    bool inPaths = false;
    int pathsIndent = 0;
    string? currentPath = null;
    int currentIndent = 0;

    foreach (string rawLine in yaml.Replace("\r\n", "\n").Split('\n'))
    {
        if (rawLine.Trim().Length == 0 || rawLine.TrimStart().StartsWith("#"))
        {
            continue;
        }
        int indent = rawLine.Length - rawLine.TrimStart().Length;
        string stripped = rawLine.Trim();

        if (!inPaths)
        {
            if (stripped == "paths:")
            {
                inPaths = true;
                pathsIndent = indent;
            }
            continue;
        }

        // A new top-level section ends the paths block.
        if (indent <= pathsIndent && stripped.EndsWith(":"))
        {
            string key = stripped[..^1];
            if (key.Length > 0 && !key.StartsWith("/"))
            {
                break;
            }
        }

        Match pathMatch = Regex.Match(stripped, @"^(/[^:]*):\s*$");
        if (pathMatch.Success && indent == pathsIndent + 2)
        {
            currentPath = pathMatch.Groups[1].Value;
            currentIndent = indent;
            continue;
        }

        if (currentPath is not null && indent == currentIndent + 2)
        {
            Match methodMatch = Regex.Match(stripped, @"^([a-z]+):\s*$");
            if (methodMatch.Success && methods.Contains(methodMatch.Groups[1].Value))
            {
                operations.Add((methodMatch.Groups[1].Value.ToUpperInvariant(), currentPath));
            }
        }
    }

    return operations;
}

void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --file ./explore_operations.cs -- [--save restapi.yaml] [--insecure]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --save <file>      where to save the downloaded specification (default: restapi.yaml)");
    Console.WriteLine("  --base-url <url>   overrides FORESIGHT_REST_BASE_URL");
    Console.WriteLine("  --insecure         skip TLS certificate validation, lab first test only");
    Console.WriteLine("  --timeout <sec>    request timeout in seconds (default: 30)");
}
