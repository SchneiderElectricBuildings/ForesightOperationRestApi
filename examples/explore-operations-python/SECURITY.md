# Explore Operations (Python) security

`explore_operations.py` logs on to a Foresight Operation server over HTTPS, downloads the API
specification from `/restapi/yaml` while the access window is open, saves it locally, and lists the
operations. It handles one user account from the environment.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file when present.
`.env` is excluded by `.gitignore`; keep it local. The script does not accept the password as a
command-line argument, so it does not land in shell history or process lists.

## Access Window Control

The server does not serve the specification during normal operation. Access is separate from enabling
the interface, so the endpoint list is not exposed by default. An administrator opens a short window
with the Grant specification access command, the window is 3 minutes, and it closes on its own. When it is closed the server answers HTTP 403 with an empty body.

Do not commit the downloaded specification. The repository `.gitignore` excludes `restapi.yaml`,
because the server controls access to it deliberately. Treat the saved file as internal material.

## Network Security

Outbound HTTPS only, to the server's HTTPS port. TLS certificate validation is on by default. The
`--insecure` option disables it and exists for a first test against a lab server with a self-signed
certificate only. For a real deployment, trust the server's certificate in your environment rather
than disabling validation.

## Input Validation

The script sends no object paths. It reads one well-known endpoint, treats the response as data, and
writes it to the file named by `--save`. It parses the response for display only and does not act on
its contents.

## Logging Practices

The script prints the version, the save location, and the operation list only. It never prints the
password, the `Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["explore_operations.py<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS GET /restapi/yaml (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 YAML specification"| S
        S -->|"4 write restapi.yaml"| F["restapi.yaml<br/>(local file, gitignored)"]
        S -->|"5 print operations"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed at the HTTPS call and at the local file write.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments | Mitigated (process) |
| **Tampering** | Specification changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Download source disputed | Server-side event log attributes the account | Accepted |
| **Information Disclosure** | The endpoint list leaks to a public place | Access is window-controlled; the saved file is gitignored and kept internal | Mitigated (operator plus repository) |
| **Denial of Service** | Server unavailable or slow | Explicit timeout and a controlled failure path | Accepted |
| **Elevation of Privilege** | Unauthorized access to the specification | The server gates it behind the access window and credentials | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Configuration and Hardening](../../docs/configuration-and-hardening.md) for the server-side posture.
