# Force and Unforce (.NET) security

`force_unforce.cs` logs on over HTTPS, forces a value, and releases it. Forcing overrides control
logic, so this example is written to always release what it forces.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

Read from the environment first, then a local `.env` through `DotNetEnv` with `clobberExistingVars`
false. `.env` is excluded by `.gitignore`. The password is never a command-line argument.

## Forcing has real-world effect

A force overrides the point's normal source until it is released. This is a privileged action and the
server requires the force permission, the same one WorkStation requires. Target a test point, use an
account scoped to it, and prefer `--until-seconds` so the server releases the value even if the client
stops. The script releases every force it makes.

## Network Security

Outbound HTTPS only, under `/restapi/v1`. TLS certificate validation is on by default. The
`--insecure` option is for a first test against a lab server only.

## Input Validation

`--path` is URL encoded. `--value` is sent as a JSON string. `forceState` is a fixed literal `force`
or `unforce`, and the server rejects an invalid state, a past `forceUntil`, and the other illegal
combinations. See the rules table in [Force and Unforce](../../docs/force-and-unforce.md).

## Logging Practices

The script prints the value before, forced, and released. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["force_unforce.cs<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon + read (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS PATCH force"| API
        S -->|"4 HTTPS PATCH unforce, or timed release"| API
        API -->|"values + propertyErrors"| S
        S -->|"5 print summary"| OUT["stdout<br/>(process)"]
    end
```

Both the force and the release cross the trust boundary at the HTTPS calls, and both are recorded in
the server event log as Force value and Unforce value events.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Force altered in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | A force is disputed | The event log records Force value and Unforce value with the forced value | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | A force left in place overrides control | The example always releases; a timed force releases even if the client stops | Mitigated |
| **Elevation of Privilege** | Forcing a point the account should not override | Forcing needs the force permission; the server enforces it per account | Mitigated (server) |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Force and Unforce](../../docs/force-and-unforce.md) for the force model.
