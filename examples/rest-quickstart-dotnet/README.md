# REST Quickstart (.NET)

![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)

## Goal

Logs on to a Foresight Operation server, keeps the session cookie, reads the server object, and lists
the children of a path. This is the smallest end-to-end check that your credentials, the interface,
and the transport all work.

## Prerequisites

- The .NET 10 SDK or later.
- The REST API Server Interface enabled on the server by an administrator.
- A user account on the server. See [Authentication and Sessions](../../docs/authentication-and-sessions.md).
- **Network:** outbound HTTPS to the server's HTTPS port.

The example runs as a single file with `dotnet run --file` and uses the `DotNetEnv` package only,
restored automatically on first run.

## Steps

### 1. Go to the folder

```bash
cd examples/rest-quickstart-dotnet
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

### 3. Run it

The default path is the server root, `/Server 1`.

```bash
dotnet run --file ./quickstart.cs
dotnet run --file ./quickstart.cs -- --path "/Server 1/REST API Examples"
```

For a first test against a server with a self-signed certificate, add `--insecure`. Use it for a
first test only, never in production.

## Expected Outcome

- Exit code `0` when logon and the reads succeed.
- A line confirming the server object, then the children of the path.

Expected output sample, with `--path "/Server 1/REST API Examples"` on the demo database:

```text
logged on. server object: Server 1 (server.ES)
children of /Server 1/REST API Examples: 5
  / AHU-1  (system.base.Folder)
    Simulation  (script.Program)
  / Energy Meters  (system.base.Folder)
  / IoT Sensors  (system.base.Folder)
  / Site Summary  (system.base.Folder)
```

A leading `/` marks a container you can descend into.

## Options and exit codes

Table – Options

| Option | Meaning |
| --- | --- |
| `--path <path>` | The object to list, `/Server 1` by default |
| `--base-url <url>` | The server's HTTPS address, overriding `FORESIGHT_REST_BASE_URL` |
| `--insecure` | Skip certificate validation, for a first test against a lab server only |
| `--timeout <seconds>` | The timeout of each request, 30 by default |

Table – Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | The logon or a read failed. The message names the layer, being the credentials, the certificate, the network or the request |
| `2` | A setting is missing or an option is wrong |

## Notes

### The call itself

The logon is one request. The server validates the Basic credentials over HTTPS and returns the root
object and a `CSPCID` cookie. An `HttpClientHandler` with a `CookieContainer` keeps the cookie, so each later request rides the session without sending Basic again.

### Common failures

Table – Responses and what they mean

| Response | Meaning |
| --- | --- |
| **HTTP 401** | Wrong credentials, or the session expired |
| **HTTP 400**, empty body | The interface is disabled, or this is the HTTP port |
| **HTTP 404**, empty body, on logon | The account is in a group that requires multi-factor authentication |
| Certificate error | The server uses a self-signed certificate. Trust it, or use `--insecure` for a first test |
| *Object does not exist* | The path is wrong. Paths are case sensitive |

See [Troubleshooting](../../docs/troubleshooting.md).

## What's Next

- [Authentication and Sessions](../../docs/authentication-and-sessions.md)
- [Objects, Values, and Writes](../../docs/objects-values-and-writes.md)
- [Read and Write (.NET)](../read-write-dotnet/README.md)
