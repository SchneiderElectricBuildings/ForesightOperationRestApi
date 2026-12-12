# Force and Unforce (Node.js) security

`force_unforce.js` forces a value, optionally until a time, then releases it. A force overrides the
control logic, so this is the example with the greatest real-world effect, and it always releases
what it forces.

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

The target is one of `--path` or `--id`. The value is required. The `forceState` the script sends is
always `force` then `unforce`, and the optional `--until-seconds` becomes a future UTC `forceUntil`.
The server validates the force fields and returns a per-property error for an invalid combination,
which the script reports.

## Force Safety

A force persists until it is released. Forcing a point overrides its control logic and has
real-world effect. This example always releases, and with `--until-seconds` it uses a timed force so
the server releases it even if the client stops. A real client should record every force it makes and
release them on shutdown, and should treat a force with the same care as in WorkStation.

## Logging Practices

The script prints the values and whether each is forced, plus any error codes. It never prints the
password, the `Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["force_unforce.js<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon + read (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS PATCH force (cookie)"| API
        API -->|"4 forced value"| S
        S -->|"5 HTTPS PATCH unforce, or timed release"| API
        S -->|"6 print summary"| OUT["stdout<br/>(process)"]
    end
```

The force crosses into the server and changes how the point behaves until it is released. This is the
boundary to treat with the most care.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and used to force | Keep them out of files, logs, and arguments; least-privilege account with the force permission | Mitigated (process) |
| **Tampering** | Force altered in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A force is disputed | Server-side event log records Force value and Unforce value, attributed to the account | Accepted (server audits) |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | A force left on, overriding control | The example always releases, and prefers a timed force so the server releases it | Mitigated (process) |
| **Elevation of Privilege** | Forcing without the force permission | The server refuses with 196608; grant the force permission only where intended | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Force and Unforce](../../docs/force-and-unforce.md) for the force semantics and permissions.
