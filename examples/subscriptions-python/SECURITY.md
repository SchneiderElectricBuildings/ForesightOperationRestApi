# Subscriptions (Python) security

`subscribe.py` logs on to a Foresight Operation server over HTTPS, creates a subscription on one
property, polls it for changes, and deletes it on exit. It handles one user account from the
environment.

## Credential Management

Credentials used:

- `FORESIGHT_REST_BASE_URL`
- `FORESIGHT_REST_USER`
- `FORESIGHT_REST_PASSWORD`

The script reads them from the process environment first, then from a local `.env` file when present.
`.env` is excluded by `.gitignore`; keep it local. The script does not accept the password as a
command-line argument, so it does not land in shell history or process lists.

## Session Handling

A subscription belongs to the cookie session that created it. This example keeps one session for the
life of the subscription and deletes the subscription on exit, so it does not leave server resources
behind. A subscription left without a poll is removed by the server after 5 minutes. The script
creates only the one subscription it needs.

## Network Security

Outbound HTTPS only, to the server's HTTPS port under `/restapi/v1`. TLS certificate validation is on
by default. The `--insecure` option disables it and exists for a first test against a lab server with
a self-signed certificate only. For a real deployment, trust the server's certificate in your
environment rather than disabling validation.

## Input Validation

The object is selected by `--path` or `--id`, and `--polls` is an integer. Paths are sent URL encoded.
The script treats each delivered value as data and prints a summary only.

## Logging Practices

The script prints the subscription id and each delivered value only. It never prints the password, the
`Authorization` header, or the `CSPCID` cookie value.

## Threat Model

### Data Flow Diagram

```mermaid
flowchart LR
    subgraph local["Developer machine (trusted)"]
        E["Credentials in env/.env<br/>(secret store)"]
        S["subscribe.py<br/>(process)"]
        E -->|"1 read"| S
        S -->|"2 HTTPS logon (Basic)"| API["Foresight REST API<br/>(service)"]
        API -->|"3 CSPCID cookie"| S
        S -->|"4 POST subscription, long-poll, DELETE (cookie)"| API
        API -->|"5 value changes"| S
        S -->|"6 print each change"| OUT["stdout<br/>(process)"]
    end
```

Trust boundaries are crossed at the HTTPS calls to the server.

### STRIDE Analysis

Table – STRIDE

| Category | Threat | Mitigation | Status |
| --- | --- | --- | --- |
| **Spoofing** | Credentials stolen and reused | Keep them out of files, logs, and arguments; one account per application | Mitigated (process) |
| **Tampering** | Delivered value changed in transit | HTTPS/TLS, certificate validated by default | Mitigated |
| **Repudiation** | Subscription activity disputed | Server-side logging attributes the session and account | Accepted |
| **Information Disclosure** | Password or cookie printed | The script never echoes credentials or the cookie | Mitigated |
| **Denial of Service** | A client leaving many subscriptions open | This example creates one subscription and deletes it on exit; the server also removes an unpolled subscription after 5 minutes | Mitigated (design) |
| **Elevation of Privilege** | Subscribing to a value the account cannot see | A forbidden item is refused with error 196608; the account's read permissions gate what it can subscribe to | Operator responsibility |

## Compliance

See [SECURITY.md](../../SECURITY.md) at the repository root for vulnerability reporting, and
[Configuration and Hardening](../../docs/configuration-and-hardening.md) for the server-side posture.
