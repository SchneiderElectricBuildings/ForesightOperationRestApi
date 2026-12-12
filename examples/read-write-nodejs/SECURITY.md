# Read and Write (Node.js) security

`read_write.js` reads a property value, writes a new value, and restores the original. A write
changes server data, so this example touches a trust boundary that the read-only examples do not.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file through the
`dotenv` package. `.env` is excluded by `.gitignore`. The password is never a command-line argument.

## Network Security

Outbound HTTPS only, under `/restapi/v1`. TLS certificate validation is on by default; `--insecure`
disables it for a lab first test only.

## Input Validation

The target is one of `--path` or `--id`, exactly one of which is required. The property name defaults
to `Value`. The value to write is sent as a string, and the server validates its type and returns a
per-property error when it does not match. The script reads every `propertyErrors` entry rather than
assuming success.

## Write Safety

A write changes a point on a live server. This example writes a value you pass, reads it back, then
restores the original, so a run leaves the server as it was. The `--demo-atomic` path writes nothing,
because the invalid property rolls the whole request back. A real client should decide its own write
and restore policy, and should treat a write to a physical point with the same care as in
WorkStation.

## Logging Practices

The script prints the values and the per-property error codes only. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["read_write.js<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon + read (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS PATCH write (cookie)"| API
        API -->|"4 value, write result"| S
        S -->|"5 HTTPS PATCH restore (cookie)"| API
        S -->|"6 print summary"| OUT["stdout<br/>(process)"]
    end
```

The write and the restore cross into the server, which acts on the data. This is the boundary to
treat with care.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and used to write | Keep them out of files, logs, and arguments; least-privilege account | Mitigated (process) |
| **Tampering** | Write altered in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A write is disputed | Server-side event log records Property changed with before and after, attributed to the account | Accepted (server audits) |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Server unavailable or slow | Explicit timeout and a controlled failure path | Accepted |
| **Elevation of Privilege** | A write beyond the account's scope | The server refuses with 196608; grant the account only the write scope it needs | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Objects, Values, and Writes](../../docs/objects-values-and-writes.md) for the write semantics.
