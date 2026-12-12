# REST Quickstart (.NET) security

`quickstart.cs` logs on to a Foresight Operation server over HTTPS, holds the session cookie in a
`CookieContainer` for the run, and reads the object tree. It handles one user account from the
environment.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file through
`DotNetEnv` with `clobberExistingVars` false, so a real environment variable is never overwritten.
`.env` is excluded by `.gitignore`; keep it local. The script does not accept the password as a
command-line argument, so it does not land in shell history or process lists.

## Network Security

Outbound HTTPS only, to the server's HTTPS port under `/restapi/v1`. The REST API refuses the plain
HTTP port.

TLS certificate validation is on by default. The `--insecure` option sets
`ServerCertificateCustomValidationCallback` to accept any certificate and exists for a first test
against a lab server with a self-signed certificate only. For a real deployment, trust the server's
certificate in your environment rather than disabling validation.

## Input Validation

`--path` is sent URL encoded with `Uri.EscapeDataString`. The script treats the response as data and
does not act on it beyond printing a summary.

## Logging Practices

The script prints the server object and the child names only. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["quickstart.cs<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 object + CSPCID cookie"| S
        S -->|"4 HTTPS reads (cookie)"| API
        S -->|"5 print summary"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed only at the HTTPS calls to the server.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Request changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Request source disputed | Server-side event log attributes the account | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Server unavailable or slow | `HttpClient.Timeout` and a controlled failure path | Accepted |
| **Elevation of Privilege** | Account over-permissioned | Use a least-privilege account scoped to what the client needs | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Configuration and Hardening](../../docs/configuration-and-hardening.md) for the server-side posture.
