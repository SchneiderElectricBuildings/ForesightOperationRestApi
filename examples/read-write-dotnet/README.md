# Read and Write (.NET)

![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)

## Goal

Reads a property value, writes a new value, reads it back, and restores the original, so the server
is left as it was found. If a step fails after the write, the script still restores the original, and
it fails when the restore is refused. With `--demo-atomic` it shows that a PATCH with one invalid
property writes nothing, which is the behavior to design a client around.

## Prerequisites

- The .NET 10 SDK or later.
- The REST API Server Interface enabled on the server by an administrator.
- A user account with write permission on the target object. See
  [Authentication and Sessions](../../docs/authentication-and-sessions.md).
- The path or id of a writable property, for example a setpoint of the demo database. A value that a
  program drives refuses a write. See [Objects, Values, and Writes](../../docs/objects-values-and-writes.md).
- **Network:** outbound HTTPS to the server's HTTPS port.

The example runs as a single file with `dotnet run --file` and uses the `DotNetEnv` package only,
restored automatically on first run.

## Steps

### 1. Go to the folder

```bash
cd examples/read-write-dotnet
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

### 3. Read, write, and restore

Target the object by `--path` or by `--id`. The default property is `Value`.

```bash
dotnet run --file ./read_write.cs -- --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16
dotnet run --file ./read_write.cs -- --id <object id> --property Value --value 16
```

### 4. See the all-or-nothing PATCH

```bash
dotnet run --file ./read_write.cs -- --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --demo-atomic
```

For a first test against a server with a self-signed certificate, add `--insecure`. Use it for a
first test only, never in production.

## Expected Outcome

- Exit code `0` when the read, the write and the restore succeed.
- The current value, the written value read back, and the restored value.

Expected output sample of the write, on the demo database:

```text
Value is now: 15
wrote 16, read back: 16
restored to: 15
```

And of `--demo-atomic`, a separate run:

```text
Value is now: 15

all-or-nothing PATCH: Value=16, which is valid, and one unknown property
  NoSuchProperty: 65580 The object property does not exist.
  Value: 458758 Not processed
value after the refused batch: 15 (unchanged, 16 was not written either)
```

## Options and exit codes

Table – Options

| Option | Meaning |
| --- | --- |
| `--path <path>`, `--id <id>` | The object, one of the two is required |
| `--property <name>` | The property, `Value` by default |
| `--value <value>` | The value to write, as a string |
| `--demo-atomic` | Send a different value next to an unknown property, and show that neither is written |
| `--base-url <url>` | The server's HTTPS address, overriding `FORESIGHT_REST_BASE_URL` |
| `--insecure` | Skip certificate validation, for a first test against a lab server only |
| `--timeout <seconds>` | The timeout of each request, 30 by default |

Table – Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | A read or the write failed, or the restore was refused |
| `2` | A setting is missing or an option is wrong |

## Notes

### Values are strings

Every value travels as a JSON string with its data type beside it. Write the value in the same string
form, for example `--value 16` or `--value 16.5`. A value sent as a JSON number is refused with 65567.
Convert a read value using the object's data type.

### The all-or-nothing PATCH

A PATCH is atomic. If any property in the request fails, the whole request is rolled back and nothing
is written. The property that actually failed returns its own error, and every other property returns
error 458758, "Not processed". Order does not matter, so a valid property listed first is still rolled
back when a later property fails. `--demo-atomic` sends a value that differs from the current one, so
an unchanged read-back shows that the valid property was not written either.

### A write under a force

A write to a forced value is accepted and does not show until the force is released, so the read-back
can still show the forced value. Read `isForced` before writing when the result matters. See
[Force and Unforce](../../docs/force-and-unforce.md).

### Common failures

Table – Responses and what they mean

| Response | Meaning |
| --- | --- |
| Property error `196608` "Authorization error" | The account cannot write this object |
| Property error `262147` "Read only property" | A program or a binding drives this value |
| Property error `65580` | An unknown property name |
| Property error `65536` "Invalid data" | A value of the wrong type |

See [Error Reference](../../docs/error-reference.md).

## What's Next

- [Objects, Values, and Writes](../../docs/objects-values-and-writes.md)
- [Force and Unforce (.NET)](../force-unforce-dotnet/README.md)
- [Subscriptions (.NET)](../subscriptions-dotnet/README.md)
