# Explore Operations (Node.js) security

`explore_operations.js` downloads the REST API specification from your server over HTTPS, saves it to
a local file, and lists the operations. It handles one user account from the environment.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file through the
`dotenv` package. `.env` is excluded by `.gitignore`; keep it local. The password is never a
command-line argument.

## Network Security

Outbound HTTPS only, to `/restapi/yaml` on the server's HTTPS port. TLS certificate validation is on
by default; `--insecure` disables it for a lab first test only.

The specification is served only while the access window is open. A closed window returns HTTP 403,
which the script reports without treating it as a failure of the credentials.

## Input Validation

`--save` names a local file. The response is treated as text and written verbatim; the operation
listing is a read-only scan of the saved text.

## Logging Practices

The script prints the specification version, the saved path, and the operation list only. It never
prints the password or the `Authorization` header.

## Handling the Saved Specification

The downloaded specification lists every endpoint. Keep it out of shared or public repositories.
`.gitignore` in this repository excludes `restapi.yaml` and `*.restapi.yaml` for this reason. Treat
the file as internal material.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["explore_operations.js<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS GET /restapi/yaml (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 specification, or 403"| S
        S -->|"4 write file"| F["restapi.yaml<br/>(local file)"]
        S -->|"5 print operations"| OUT["stdout<br/>(process)"]
    end
```

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments | Mitigated (process) |
| **Tampering** | Specification changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Download source disputed | Server-side access window and event log | Accepted |
| **Information Disclosure** | The endpoint list is exposed | Access is window-controlled server-side; the saved file is gitignored and kept internal | Mitigated (process) |
| **Denial of Service** | Server unavailable or slow | Explicit timeout and a controlled failure path | Accepted |
| **Elevation of Privilege** | Over-broad account used to fetch | Any logged-on account may read the spec when the window is open; scope accounts regardless | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Retrieving the API Specification](../../docs/retrieving-the-api-specification.md) for the access
control.
