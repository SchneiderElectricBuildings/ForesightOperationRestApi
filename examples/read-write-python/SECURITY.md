# Read and Write (Python) security

`read_write.py` logs on to a Foresight Operation server over HTTPS, reads a property value, writes a
new value, and restores the original. It handles one user account from the environment and changes a
value on the server.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file when present.
`.env` is excluded by `.gitignore`; keep it local. The script does not accept the password as a
command-line argument, so it does not land in shell history or process lists.

## Network Security

Outbound HTTPS only, to the server's HTTPS port under `/restapi/v1`. TLS certificate validation is on
by default. The `--insecure` option disables it and exists for a first test against a lab server with
a self-signed certificate only. For a real deployment, trust the server's certificate in your
environment rather than disabling validation.

## Write Safety

This example writes a value and then restores the original, so the server is left as it was found. A
write has real-world effect, so run it against a value you are permitted and intended to change, for
example a demo analog value, not a live control point.

The write is atomic. A PATCH with one invalid property writes nothing and reports error 458758, "Not
processed", on the rolled-back properties. The script reads every property error rather than assuming
a valid property succeeded.

## Input Validation

The object is selected by `--path` or `--id`, and the property name and value are explicit arguments.
Paths are sent URL encoded. The value is written as the string the user supplies.

## Logging Practices

The script prints the values and the property errors only. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["read_write.py<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 CSPCID cookie"| S
        S -->|"4 GET value, PATCH value, PATCH restore (cookie)"| API
        API -->|"5 values and property errors"| S
        S -->|"6 print summary"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed at the HTTPS calls to the server, and a write changes server state until
it is restored.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Write changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A write is disputed | The server records each write in the event log, with the value before and after | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Server unavailable or slow | Explicit timeout and a controlled failure path | Accepted |
| **Elevation of Privilege** | Writing a value the account should not change | The account's permissions gate every write; use a least-privilege account scoped to the intended objects | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Configuration and Hardening](../../docs/configuration-and-hardening.md) for the server-side posture.
