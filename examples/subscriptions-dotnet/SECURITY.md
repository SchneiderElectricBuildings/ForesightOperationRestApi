# Subscriptions (.NET) security

`subscribe.cs` logs on over HTTPS, creates a subscription, polls it, and deletes it on exit. It reads
values and does not change any point.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

Read from the environment first, then a local `.env` through `DotNetEnv` with `clobberExistingVars`
false. `.env` is excluded by `.gitignore`. The password is never a command-line argument.

## Session and lifetime

A subscription belongs to the `CSPCID` session that created it. The script keeps one session, held in
a `CookieContainer`, for the life of the subscription, and deletes the subscription on exit so it does
not linger on the server. The server also removes a subscription after 5 minutes without a poll.

## Network Security

Outbound HTTPS only, under `/restapi/v1`. Each poll holds the connection for up to 10 seconds, so the
request timeout is kept at or above 15 seconds. TLS certificate validation is on by default. The
`--insecure` option is for a first test against a lab server only.

## Input Validation

`--path` is URL encoded. The subscription targets one property that the account is allowed to read; a
forbidden item is refused by the server, not by the client.

## Logging Practices

The script prints each value change and the subscription id. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["subscribe.cs<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon + create (Basic, cookie)"| API["Foresight REST API<br/>(service)"]
        S -->|"3 HTTPS long poll (cookie)"| API
        API -->|"4 changed values"| S
        S -->|"5 HTTPS delete on exit"| API
        S -->|"6 print changes"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed only at the HTTPS calls to the server.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials or session cookie stolen | Keep them out of files and logs; the cookie is held in memory for the run | Mitigated (process) |
| **Tampering** | Delivered values altered in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Not applicable, the script reads | The subscription is bound to the authenticated session | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | Subscriptions left to accumulate | The script deletes on exit; the server removes an idle subscription after 5 minutes | Mitigated |
| **Elevation of Privilege** | Subscribing to a value the account cannot read | The server refuses the forbidden item; permissions apply per account | Mitigated (server) |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Subscriptions](../../docs/subscriptions.md) for the subscription model.
