# Subscriptions (.NET)

![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)

## Goal

Creates a subscription on one property and receives value changes by long poll, instead of reading
the value again on a timer. The first poll returns the current value, each later poll waits up to 10
seconds for a change, and the subscription is deleted on exit, also after Ctrl+C.

## Prerequisites

- The .NET 10 SDK or later.
- The REST API Server Interface enabled on the server by an administrator.
- A user account with read permission on the target object. See
  [Authentication and Sessions](../../docs/authentication-and-sessions.md).
- The path or id of a property to watch, for example a setpoint of the demo database.
- **Network:** outbound HTTPS to the server's HTTPS port.

The example runs as a single file with `dotnet run --file` and uses the `DotNetEnv` package only,
restored automatically on first run.

## Steps

### 1. Go to the folder

```bash
cd examples/subscriptions-dotnet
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

### 3. Subscribe and poll

Target the object by `--path` or by `--id`. The default property is `Value`, and the script polls
12 times by default.

```bash
dotnet run --file ./subscribe.cs -- --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --polls 4
dotnet run --file ./subscribe.cs -- --id <object id> --polls 20
```

To see a change arrive, write to the same value from another client while this one polls, for example
with [Read and Write](../read-write-dotnet/README.md) in a second terminal.

For a first test against a server with a self-signed certificate, add `--insecure`. Use it for a
first test only, never in production.

## Expected Outcome

- Exit code `0` after the configured number of polls.
- The subscription id, then one line per poll, then the deletion.

Expected output sample, with a write of 18 and its restore made from a second terminal while it polled:

```text
subscription 899317117 created on Value
polling up to 4 times, each poll waits up to 10 s for a change
poll 1: 15  at /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint/Value
poll 2: 18  at /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint/Value
poll 3: 15  at /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint/Value
poll 4: no change
subscription 899317117 deleted
```

A subscription delivers the value only, so a forced value arrives without a forced marker. Read the
value when the forced flag matters.

## Options and exit codes

Table – Options

| Option | Meaning |
| --- | --- |
| `--path <path>`, `--id <id>` | The object, one of the two is required |
| `--property <name>` | The property, `Value` by default |
| `--polls <n>` | How many polls to make before exiting, 12 by default |
| `--base-url <url>` | The server's HTTPS address, overriding `FORESIGHT_REST_BASE_URL` |
| `--insecure` | Skip certificate validation, for a first test against a lab server only |
| `--timeout <seconds>` | The timeout of each request, 30 by default |

Table – Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | The subscription was refused, the first poll returned nothing, which means the property name does not exist, or a poll failed |
| `2` | A setting is missing or an option is wrong |
| `130` | Interrupted with Ctrl+C. The current poll finishes, at most 10 seconds, and the subscription is deleted |

## Notes

### The long poll

The first poll returns the current value at once. Each later poll waits up to 10 seconds and returns
as soon as the value changes, with only the changed items, or an empty result if nothing changed.
Because the server holds each poll, a tight loop does not hammer the server.

### Lifetime rules

Table – Subscription lifetime

| Rule | Detail |
| --- | --- |
| Session | A subscription belongs to the cookie session that created it, not to the account |
| Idle limit | The session ends after 180 seconds without a request, and its subscriptions with it |
| Error 65544 | "Invalid subscription" means the subscription belongs to another session, or is gone |
| A wrong property name | Accepted without an error and never delivered, so the script checks the first poll |

Keep one session for the life of the subscription, and poll at least every 2 minutes. See
[Subscriptions](../../docs/subscriptions.md).

## What's Next

- [Subscriptions](../../docs/subscriptions.md)
- [Force and Unforce (.NET)](../force-unforce-dotnet/README.md), whose changes a subscription delivers
- [Objects, Values, and Writes](../../docs/objects-values-and-writes.md)
