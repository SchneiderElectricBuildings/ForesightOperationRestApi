# Force and Unforce (.NET)

![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)

## Goal

Forces a value, confirms the forced flag, and releases it. With `--until-seconds` it forces until a
time ahead and lets the server release the force on its own. If a step fails after the force, the
script still releases it, and every release is confirmed by reading the forced flag again.

> A force has real-world effect. It overrides the control logic until it is released. Run this against
> a value you are permitted and intended to override, not a live control point.

## Prerequisites

- The .NET 10 SDK or later.
- The REST API Server Interface enabled on the server by an administrator.
- A user account with the force permission on the target object. See
  [Force and Unforce](../../docs/force-and-unforce.md).
- The path or id of a forcible property, for example a command of the demo database.
- **Network:** outbound HTTPS to the server's HTTPS port.

The example runs as a single file with `dotnet run --file` and uses the `DotNetEnv` package only,
restored automatically on first run.

## Steps

### 1. Go to the folder

```bash
cd examples/force-unforce-dotnet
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

### 3. Force and release

Target the object by `--path` or by `--id`. The default property is `Value`.

```bash
dotnet run --file ./force_unforce.cs -- --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90
```

### 4. Force until a time

The script sets `forceUntil` that many seconds ahead, waits for the server to release the force,
and confirms the value is no longer forced.

```bash
dotnet run --file ./force_unforce.cs -- --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 80 --until-seconds 30
```

For a first test against a server with a self-signed certificate, add `--insecure`. Use it for a
first test only, never in production.

## Expected Outcome

- Exit code `0` when the force and the release succeed.
- The value before, the forced value with a forced marker, and the value after the release.

Expected output sample, on the demo database:

```text
Value before: 75
forcing 90
Value forced: 90 (forced)
Value released: 75
```

With `--until-seconds 30`, a separate run:

```text
Value before: 75
forcing 80 until 2026-12-11T23:01:16Z
Value forced: 80 (forced)
waiting 35 s for the server to release the timed force...
Value after the window: 75
```

## Options and exit codes

Table – Options

| Option | Meaning |
| --- | --- |
| `--path <path>`, `--id <id>` | The object, one of the two is required |
| `--property <name>` | The property, `Value` by default |
| `--value <value>` | The value to force, as a string, required |
| `--until-seconds <n>` | Force until this many seconds ahead, and let the server release it |
| `--base-url <url>` | The server's HTTPS address, overriding `FORESIGHT_REST_BASE_URL` |
| `--insecure` | Skip certificate validation, for a first test against a lab server only |
| `--timeout <seconds>` | The timeout of each request, 30 by default |

Table – Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | The force or the release was refused, a step failed, or the value was still forced after the window |
| `2` | A setting is missing or an option is wrong |

## Notes

### The force rules

Table – Force request results

| Request | Result |
| --- | --- |
| `--value` only | Forces the value, then releases it |
| `--value` with `--until-seconds` | Forces until that time, the server releases it |
| A point whose value refuses a write | Forced all the same, which is how an operator substitutes a failed sensor |
| An account without the force permission | Refused, error 196608 "Authorization error" |

A plain write to a forced value does not take effect until the value is unforced. To change a forced
value, force it again with the new value.

### Releasing what you force

A force persists until it is released. The script releases its force when a step fails after the
force. In your own client, prefer a timed force for a time-bounded override, because the server
releases it even if the client stops. A wait longer than the 180-second session idle limit is
handled by logging on again. See [Force and Unforce](../../docs/force-and-unforce.md).

## What's Next

- [Force and Unforce](../../docs/force-and-unforce.md)
- [Subscriptions (.NET)](../subscriptions-dotnet/README.md), to watch a timed force release itself
- [Read and Write (.NET)](../read-write-dotnet/README.md)
