# Explore Operations (.NET)

![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)

## Goal

Downloads the REST API specification from the server, saves it, and lists the operations it declares.
Use it to confirm which operations your server offers and which specification version it implements.

The specification is not served during normal operation. An administrator opens a short access window
with the Grant specification access command, and this script downloads the file within it.

## Prerequisites

- The .NET 10 SDK or later.
- The REST API Server Interface enabled on the server by an administrator.
- A user account on the server. See [Authentication and Sessions](../../docs/authentication-and-sessions.md).
- The specification access window open. See [Retrieving the API Specification](../../docs/retrieving-the-api-specification.md).
- **Network:** outbound HTTPS to the server's HTTPS port.

The example runs as a single file with `dotnet run --file` and uses the `DotNetEnv` package only,
restored automatically on first run.

## Steps

### 1. Go to the folder

```bash
cd examples/explore-operations-dotnet
```

### 2. Set your credentials

Copy `.env.template` to `.env` and fill in the three values, or set them as environment variables:

```powershell
# PowerShell
$env:FORESIGHT_REST_BASE_URL = "https://your-server:444"
$env:FORESIGHT_REST_USER     = "restclient"
$env:FORESIGHT_REST_PASSWORD = "..."
```

A variable set in the environment wins over the same variable in `.env`.

### 3. Ask an administrator to open the access window

In Foresight WorkStation, the administrator right-clicks the REST API Server Configuration object
under System, EcoStruxure Web Services, and clicks **Grant specification access**. WebStation does not
offer the command. The window is open for 3 minutes, so have the next step ready.

### 4. Run it within the window

```bash
dotnet run --file ./explore_operations.cs
dotnet run --file ./explore_operations.cs -- --save restapi.yaml
```

For a first test against a server with a self-signed certificate, add `--insecure`. Use it for a
first test only, never in production.

## Expected Outcome

- Exit code `0` when the specification downloads.
- The specification version, where it was saved, and the operations it declares.

Expected output sample, from specification 1.113:

```text
specification version: 1.113
saved to: restapi.yaml
operations: 20
  GET     /objects
  GET     /objects/{id}
  PATCH   /objects/{id}
  GET     /objects/{id}/children
  GET     /objects/{id}/properties
  GET     /objects/{id}/values
  GET     /objects/children
  GET     /objects/properties
  GET     /objects/values
  GET     /collections
  GET     /collections/{id}
  GET     /collections/{id}/values
  GET     /trendlogs
  GET     /trendlogs/{id}
  GET     /eventlog
  POST    /subscriptions
  PATCH   /subscriptions
  GET     /subscriptions
  GET     /subscriptions/{subscriptionId}
  DELETE  /subscriptions/{subscriptionId}
```

The specification lists `/any_resource` first, a placeholder rather than an operation of the server,
so the script leaves it out.

## Options and exit codes

Table – Options

| Option | Meaning |
| --- | --- |
| `--save <file>` | Where to save the specification, `restapi.yaml` by default |
| `--base-url <url>` | The server's HTTPS address, overriding `FORESIGHT_REST_BASE_URL` |
| `--insecure` | Skip certificate validation, for a first test against a lab server only |
| `--timeout <seconds>` | The timeout of each request, 30 by default |

Table – Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | The download failed, for example with HTTP 403 because the access window is closed |
| `2` | A setting is missing or an option is wrong |

## Notes

### When the window is closed

If the access window is closed, the server answers HTTP 403 with an empty body. The script tells you to
have an administrator run Grant specification access, then run it again within 3 minutes, and exits
with code `1`.

### The parser

The script scans the OpenAPI `paths` section line by line to list the operations, so it needs no YAML
library. For full parsing, open the saved file in an OpenAPI tool or generate a client from it.

### The saved file

Keep the downloaded specification local. The repository `.gitignore` excludes `restapi.yaml` and
`*.restapi.yaml`, because the server controls access to the specification on purpose. A copy saved
under another name is not excluded.

## What's Next

- [Retrieving the API Specification](../../docs/retrieving-the-api-specification.md)
- [Objects, Values, and Writes](../../docs/objects-values-and-writes.md)
- [REST Quickstart (.NET)](../rest-quickstart-dotnet/README.md)
