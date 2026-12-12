# Explore Operations (.NET) security

`explore_operations.cs` makes one authenticated HTTPS request to `/restapi/yaml`, saves the
specification, and prints the operations it declares. It handles one user account from the
environment.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the environment first, then a local `.env` through `DotNetEnv` with
`clobberExistingVars` false. `.env` is excluded by `.gitignore`. The password is never a
command-line argument.

## The specification is access-controlled

The specification is served only while an administrator has opened the access window with the Grant
specification access command. The window is short, about 3 minutes. The downloaded `restapi.yaml` is
excluded by `.gitignore` and should be kept local. Access to the endpoint list is restricted on
purpose, so do not publish a copy.

## Network Security

Outbound HTTPS only, to the server's HTTPS port at `/restapi/yaml`. TLS certificate validation is on
by default. The `--insecure` option accepts any certificate and is for a first test against a lab
server only.

## Input Validation

The script sends no user-controlled path. The response is written to the file named by `--save` and
is otherwise only scanned for operation names and the version.

## Logging Practices

The script prints the version, the save path, and the operation list only. It never prints the
password or the `Authorization` header.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["explore_operations.cs<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS GET /restapi/yaml (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 YAML, if window open"| S
        S -->|"4 save file + print ops"| OUT["restapi.yaml + stdout"]
    end
```

The specification file leaves a trust boundary only if you move it off the developer machine, which
the access control is designed to discourage.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments | Mitigated (process) |
| **Tampering** | Specification changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Download source disputed | Server-side logging of the access window and request | Accepted |
| **Information Disclosure** | Endpoint list over-shared | Access window is short; the saved file is gitignored and kept local | Mitigated (operator) |
| **Denial of Service** | Server unavailable or slow | `HttpClient.Timeout` and a controlled failure path | Accepted |
| **Elevation of Privilege** | Specification used to probe unknown endpoints | The interface still enforces per-account permissions on every call | Mitigated (server) |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Retrieving the API Specification](../../docs/retrieving-the-api-specification.md) for the control.
