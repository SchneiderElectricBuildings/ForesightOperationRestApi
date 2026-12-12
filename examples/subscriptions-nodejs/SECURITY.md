# Subscriptions (Node.js) security

`subscribe.js` creates a subscription on one property, polls it for changes by long poll, and deletes
it on exit. It reads only, and holds the session cookie in memory for the run.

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

The subscription belongs to this session's `CSPCID` cookie. The script keeps one session for the life
of the subscription, so another process cannot poll or delete it.

## Input Validation

The target is one of `--path` or `--id`. The poll count is bounded by `--polls`. The script treats
each polled value as data and prints a summary.

## Resource Hygiene

The subscription is deleted on exit, including on an interrupt, through a `finally` block, so a run
leaves no subscription behind. A client should create only the subscriptions it needs and delete
them when done. See
[Configuration and Hardening](../../docs/configuration-and-hardening.md).

## Logging Practices

The script prints the subscription id, the polled values, and whether each is forced. It never prints
the password, the `Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["subscribe.js<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS create subscription (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS long poll (cookie), repeated"| API
        API -->|"4 changed values"| S
        S -->|"5 HTTPS delete on exit"| API
        S -->|"6 print changes"| OUT["stdout<br/>(process)"]
    end
```

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; least-privilege account | Mitigated (process) |
| **Tampering** | Polled values changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Read activity disputed | Server-side logon record attributes the session | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Subscriptions left to accumulate | The script deletes on exit; the server removes an idle subscription after 5 minutes | Mitigated (process) |
| **Elevation of Privilege** | Subscribing to data out of scope | A forbidden item is refused with 196608 and left out of the subscription | Mitigated (server) |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Subscriptions](../../docs/subscriptions.md) for the subscription lifecycle.
