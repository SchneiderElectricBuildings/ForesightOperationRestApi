# Read and Write (.NET) security

`read_write.cs` logs on over HTTPS, reads a value, writes a value, and restores the original. It
changes server state, so it is written to leave the server as it found it.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

Read from the environment first, then a local `.env` through `DotNetEnv` with `clobberExistingVars`
false. `.env` is excluded by `.gitignore`. The password is never a command-line argument.

## Writes change server state

This example writes a value to a real point and then restores it. Use an account scoped to the point
you target, and a test point rather than a live control point. A write moves a physical value and has
real-world effect.

The PATCH is atomic. One invalid property rolls back the whole request, so the script reads every
`propertyErrors` entry rather than assuming a valid property was written.

## Network Security

Outbound HTTPS only, under `/restapi/v1`. TLS certificate validation is on by default. The
`--insecure` option is for a first test against a lab server only.

## Input Validation

`--path` is URL encoded with `Uri.EscapeDataString`. `--value` is sent as a JSON string and the server
validates it against the property type, returning 65536 "Invalid data" for a wrong type.

## Logging Practices

The script prints the value before, after, and restored, and the per-property errors. It never prints
the password, the `Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["read_write.cs<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon + read (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS PATCH write"| API
        S -->|"4 HTTPS PATCH restore"| API
        API -->|"values + propertyErrors"| S
        S -->|"5 print summary"| OUT["stdout<br/>(process)"]
    end
```

The write and the restore both cross the trust boundary at the HTTPS calls, and both are recorded in
the server event log.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Write altered in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A write is disputed | The server event log records each Property changed with value before and after | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Server unavailable or slow | `HttpClient.Timeout` and a controlled failure path | Accepted |
| **Elevation of Privilege** | Writing a point the account should not change | Use a least-privilege account scoped to the target; the server enforces permissions | Mitigated (server) |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Objects, Values, and Writes](../../docs/objects-values-and-writes.md) for the write behavior.
