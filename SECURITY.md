# Security Policy

## Reporting a Vulnerability

If you discover or suspect a security vulnerability in the EcoStruxure&trade; Foresight Operation
REST API or in the examples in this repository, report it through the Schneider Electric
vulnerability reporting portal:

> **https://www.se.com/ww/en/work/support/cybersecurity/report-a-vulnerability.jsp**

Do **not** open a public GitHub issue for security vulnerabilities. Use the portal above to
establish secure communication with the Schneider Electric Product Security Incident Response Team
(PSIRT).

## What to Include

When reporting, please provide:

- A description of the vulnerability and its potential impact.
- Steps to reproduce or a proof of concept (if available).
- The affected component (REST API Server, the Foresight Operation server, or one of the examples
  in this repository).
- The Foresight Operation server version and the REST API specification version affected.
- The environment and the approximate time of the observation.

## Response

Schneider Electric PSIRT will acknowledge your report and work with you to understand and address
the issue. For details on Schneider Electric's vulnerability handling process, see:

- [Schneider Electric Cybersecurity Support](https://www.se.com/ww/en/work/support/cybersecurity/overview.jsp)
- [Security Notifications](https://www.se.com/ww/en/work/support/cybersecurity/security-notifications.jsp)

## How the REST API is secured by the server

Three properties of the interface are worth understanding before you build against it, because they
shape what a client can and cannot do. The [Configuration and Hardening](docs/configuration-and-hardening.md)
guide covers them in full, and the [Hardening Checklist](docs/hardening-checklist.md) is the
operator's one-page version.

- **Disabled by default.** A fresh server does not answer on `/restapi/v1` until an administrator
  enables the interface. While it is disabled, every request is answered with HTTP 400 and an empty
  body.
- **The interface cannot be configured through itself.** A client cannot enable or disable the
  interface, or open the specification access window, through the REST API. A write to the REST API
  Server Configuration object is refused, and the refusal is recorded in the event log. Configuration
  is out of band, in WorkStation or WebStation only.
- **The specification is access-controlled.** The endpoint list is not served during normal
  operation. An administrator opens a short retrieval window with a command, and the specification is
  downloaded from the server within it. See [Retrieving the API Specification](docs/retrieving-the-api-specification.md).

## Credentials

A client authenticates with a **Foresight Operation user account**, over HTTP Basic authentication,
on the server's HTTPS port. The server answers with a `CSPCID` session cookie, which the client sends
on every later request. The permissions of the account apply to every request.

The examples in this repository demonstrate the baseline every client should follow, and they are
worth keeping when you copy one:

- **No credential in any file.** The user name, the password, and the base URL all come from
  environment variables. Each example ships a `.env.template` naming the variables it reads, and
  `.gitignore` excludes `.env`.
- **No credential as a command-line argument.** Arguments land in shell history and in process
  listings. The examples read the password from the environment only.
- **Standard library first.** The Python examples use only the standard library. The Node.js examples
  add `dotenv` only. The .NET examples add `DotNetEnv` only.
- **The session cookie is held in memory for the run** and is not written to disk. If you persist a
  cookie jar, exclude it from version control, as `.gitignore` here does.
- **Every script terminates on its own** and returns a meaningful exit code, so it drops into a smoke
  test or a CI step unchanged.
- **Errors say which layer failed**, being credentials, configuration, network, or the request
  itself.

Practices every example follows, and that your own client should:

- **Read credentials from the environment or a secret store, never from a file in the repository.**
- **Keep credentials out of logs.** An error message that echoes an `Authorization` header or a
  `Set-Cookie` value defeats every other control on this list.
- **Enforce TLS.** The REST API is HTTPS only. A request to the plain HTTP port is refused with
  HTTP 400. Many servers present a self-signed certificate, so the right answer is to **trust that
  server's certificate**, not to disable validation. The examples validate the certificate by
  default and offer an explicit, clearly labeled opt-out for a first test against a lab server only.
- **Scope one account per application** so one can be disabled or have its password rotated without
  stopping the other, and so the Events pane attributes each application's writes correctly.
- **Send the newest cookie value.** The server refreshes the `CSPCID` cookie on every response and an
  idle session expires after about three minutes. Sending a stale cookie returns 401.
- **Report a leak rather than rotating quietly.** If a credential reaches a public repository, a
  ticket, or a chat log, tell your Schneider Electric representative. The account identifies a user on
  the server, and the server side needs attention too.

Each example also ships its own `SECURITY.md` describing what that example touches, with a data-flow
diagram and a STRIDE table. Use one as a template for your own.

## Responsibility for Client Code

The examples in this repository are illustrations of the REST API, not a supported product. Code you
derive from one is yours to maintain.

Applications you build against the REST API are not covered by the server's security response
process. As the author you are responsible for:

- Addressing vulnerabilities in your own code.
- Monitoring your dependencies for known CVEs.
- Validating and bounding data received from the server before acting on it, and validating your own
  data before writing it. A write that moves a physical point has real-world effect, so treat a force
  or a setpoint change with the same care you would in WorkStation.

The `.gitignore` in this repository excludes the file patterns credentials usually arrive in (`.env`,
`*.pem`, `*.key`, `*.pfx`, `local.settings.json`) and the cookie jar and downloaded specification.
Keep it in place when you copy an example into your own project.
