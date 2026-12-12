# Force and Unforce (Python) security

`force_unforce.py` logs on to a Foresight Operation server over HTTPS, forces a property value,
confirms it, and releases it. It handles one user account from the environment and overrides a value
on the server until it releases it.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file when present.
`.env` is excluded by `.gitignore`; keep it local. The script does not accept the password as a
command-line argument, so it does not land in shell history or process lists.

## Safety and Effect

A force has real-world effect. It overrides the control logic for the property until the force is
released, so a forced setpoint or output stays forced and can affect the building. This example
always releases what it forces, either with an explicit unforce or by setting `forceUntil` so the
server releases it on its own. Run it against a value you are permitted and intended to override, not
a live control point.

Forcing needs the same permission as forcing in WorkStation. An account without it is refused with
error 196608, "Authorization error", and nothing is forced.

## Network Security

Outbound HTTPS only, to the server's HTTPS port under `/restapi/v1`. TLS certificate validation is on
by default. The `--insecure` option disables it and exists for a first test against a lab server with
a self-signed certificate only. For a real deployment, trust the server's certificate in your
environment rather than disabling validation.

## Input Validation

The object is selected by `--path` or `--id`, the value is an explicit argument, and `--until-seconds`
is an integer the script turns into a UTC `forceUntil` timestamp. Paths are sent URL encoded.

## Logging Practices

The script prints the values, the forced marker, and any error only. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["force_unforce.py<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 CSPCID cookie"| S
        S -->|"4 PATCH force, read, PATCH unforce (cookie)"| API
        API -->|"5 values and errors"| S
        S -->|"6 print summary"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed at the HTTPS calls, and a force overrides control logic until it is
released.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and used to force a value | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Force request changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A force is disputed | The server records each force and release in the event log | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Server unavailable or slow | Explicit timeout and a controlled failure path | Accepted |
| **Elevation of Privilege** | Overriding a value the account should not control, or leaving a force in place | The force permission gates every force; this example always releases its force, and `forceUntil` bounds a timed force even if the client stops | Mitigated (design) plus operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Configuration and Hardening](../../docs/configuration-and-hardening.md) for the server-side posture.
