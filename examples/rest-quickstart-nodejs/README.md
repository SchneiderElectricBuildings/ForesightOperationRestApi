# REST Quickstart (Node.js)

![Node.js](https://img.shields.io/badge/Node.js-339933?logo=node.js&logoColor=white)

## Goal

Logs on to a Foresight Operation server, keeps the session cookie, reads the server object, and lists
the children of a path. This is the smallest end-to-end check that your credentials, the interface,
and the transport all work.

## Prerequisites

- Node.js 18 or later. The only dependency is `dotenv`.
- The REST API Server Interface enabled on the server by an administrator.
- A user account on the server. See [Authentication and Sessions](../../docs/authentication-and-sessions.md).
- **Network:** outbound HTTPS to the server's HTTPS port.

## Steps

### 1. Go to the folder and install

```bash
cd examples/rest-quickstart-nodejs
npm install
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
node quickstart.js
node quickstart.js --path "/Server 1/REST API Examples"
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
object and a `CSPCID` cookie. The script captures that cookie and sends it on each later request, updating it when the server refreshes it.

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
- [Read and Write (Node.js)](../read-write-nodejs/README.md)
