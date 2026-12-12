# Examples Overview

Runnable examples for the EcoStruxure&trade; Foresight Operation REST API, in Python, Node.js, and
.NET. Use this page to find the example that matches your goal, then open its folder.

Each example is a small, self-contained script that validates one concrete outcome. It reads
credentials from the environment, logs on, manages its own session cookie, and exits with a
meaningful code.

## What you need on the server

The examples work against **any** Foresight Operation server. They do not depend on a particular demo
database or on specific objects.

- **Quickstart** reads the server root, which every server has.
- **Explore Operations** needs no object at all.
- **Read and Write**, **Force and Unforce**, and **Subscriptions** require a target you supply with
  `--path` or `--id`. Use the quickstart to browse your tree and find a writable point, then pass its
  path.

For a ready-made target, the repository ships a small, generic demo database under
[`demo/`](../demo/README.md). Import it once and the examples and the Postman demo run against its
paths out of the box. It is purpose-built for the starter pack, not a copy of any production demo, and
it is optional.

## Available scenarios

Table – Scenarios by goal

| Scenario | Languages | What it helps you validate |
| --- | --- | --- |
| REST Quickstart | [Python](rest-quickstart-python/) - [Node.js](rest-quickstart-nodejs/) - [.NET](rest-quickstart-dotnet/) | Logon, the session cookie, and your first authenticated read |
| Explore Operations | [Python](explore-operations-python/) - [Node.js](explore-operations-nodejs/) - [.NET](explore-operations-dotnet/) | Downloading the specification inside the access window and listing the operations |
| Read and Write | [Python](read-write-python/) - [Node.js](read-write-nodejs/) - [.NET](read-write-dotnet/) | Reading a value, writing it, restoring it, and the all-or-nothing PATCH |
| Force and Unforce | [Python](force-unforce-python/) - [Node.js](force-unforce-nodejs/) - [.NET](force-unforce-dotnet/) | Forcing a value, forcing it until a time, and releasing it |
| Subscriptions | [Python](subscriptions-python/) - [Node.js](subscriptions-nodejs/) - [.NET](subscriptions-dotnet/) | Creating a subscription and receiving value changes by long poll |

## Credentials

Every example reads the same three environment variables. Set them once for your shell session.

Table – Environment variables

| Variable | Example | Meaning |
| --- | --- | --- |
| `FORESIGHT_REST_BASE_URL` | `https://your-server:444` | The server's HTTPS address, with no `/restapi/v1` suffix |
| `FORESIGHT_REST_USER` | `restclient` | A Foresight Operation user account |
| `FORESIGHT_REST_PASSWORD` | `...` | The account's password |

Each example ships a `.env.template`. Copy it to `.env`, fill in the values, and keep `.env` local.
`.gitignore` excludes it.

```powershell
# PowerShell
$env:FORESIGHT_REST_BASE_URL = "https://your-server:444"
$env:FORESIGHT_REST_USER     = "restclient"
$env:FORESIGHT_REST_PASSWORD = "..."
```

```bash
# bash
export FORESIGHT_REST_BASE_URL="https://your-server:444"
export FORESIGHT_REST_USER="restclient"
export FORESIGHT_REST_PASSWORD="..."
```

> [!IMPORTANT]
> The password comes from the environment, never from a command-line argument. Arguments land in
> shell history and process listings.

## Running each language

Table – How to run

| Language | Prerequisite | Run |
| --- | --- | --- |
| Python | Python 3.9 or later, standard library only | `python <script>.py --help` |
| Node.js | Node.js 18 or later | `npm install` then `node <script>.js --help` |
| .NET | .NET 10 SDK or later | `dotnet run --file ./<script>.cs -- --help` |

The Node.js examples use the `dotenv` package only. The .NET examples use the `DotNetEnv` package
only. The Python examples use the standard library only.

## Certificates

Many servers present a self-signed certificate. Every example validates the server certificate by
default. Each offers an explicit `--insecure` option that disables validation **for a first test
against a lab server only**. Never use it in production. The right answer for a real deployment is to
trust the server's certificate in your client's trust store.

## Conventions across examples

- Credentials come from the environment, never from a file in the repository or a command-line
  argument.
- Each script logs on, holds the session cookie in memory for the run, and sends the newest cookie
  value on each request.
- Scripts terminate on their own and return a meaningful exit code, suitable for a smoke test or a CI
  step.
- Errors identify the failing layer, being credentials, configuration, network, or the request.
- Security notes are documented per scenario in each local `SECURITY.md`, each with a data-flow
  diagram and a STRIDE table.

## Related guidance

- [Getting Started](../docs/getting-started.md)
- [Authentication and Sessions](../docs/authentication-and-sessions.md)
- [Configuration and Hardening](../docs/configuration-and-hardening.md)
- [Repository Security](../SECURITY.md)
