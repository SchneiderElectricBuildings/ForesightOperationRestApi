# Configuration and Hardening

This guide is for the administrator who enables and secures the REST API on a Foresight Operation
server, and for the integrator who needs to understand the server-side posture their client depends
on. The [Hardening Checklist](hardening-checklist.md) is the one-page version.

## The control-plane rule

The REST API is a data-plane interface. It reads and writes the server's data. It is deliberately not
able to configure itself.

- A client **cannot** enable or disable the interface through the REST API.
- A client **cannot** open the specification access window through the REST API.
- A write to the REST API Server Configuration object is refused with error 262211, "Interface
  settings cannot be changed within the interface itself", and the refusal is recorded in the event
  log as a *Property change failed - restricted operation* event.

All configuration of the interface happens out of band, in Foresight WorkStation or WebStation. This
separation is by design. It prevents a client that is connected over the REST API from disabling its
own access, and it prevents a client authenticated to a parent server from enabling the interface on
a child server to reach it with different credentials.

## Enabling the interface

The REST API is **disabled by default**. On a fresh server, every request to `/restapi/v1` is
answered with HTTP 400 and an empty body until an administrator enables the interface.

To enable it, in WorkStation or WebStation:

1. Open the **REST API Server Configuration** object, under System, EcoStruxure Web Services.
2. Set **REST API Server Interface** to enabled.

After an upgrade, check this setting rather than assuming it carried over.

The REST API answers on the server's own HTTPS port, under `/restapi/v1`. It does not have a port of
its own.

## Accounts and least privilege

A client authenticates with a Foresight Operation user account, and the permissions of that account
apply to every request. Object browsing, reads, writes, and force all follow the account's
permissions, and a request outside the account's scope is refused with error 196608.

- **Create a dedicated account per integration.** One account per application lets you disable or
  rotate one without affecting another, and it attributes each application's writes correctly in the
  event log.
- **Grant the minimum.** If the integration only reads, give it read access only. If it writes to one
  branch, scope it to that branch.
- **Forcing needs the force permission.** An account that should not override values should not have
  the permission to force them.

## Licensing

The REST API feature requires a Foresight Operation license in the **Advanced** or **Advanced Plus**
tier. Without it, the server raises a licensing violation, visible as a system alarm and as a yellow
*License Violation* banner in WorkStation and WebStation. The licenses the server holds are listed
under System, LicenseManager, License Information, on the Licenses tab.

## Transport security

- The REST API is **HTTPS only**. A request to the plain HTTP port is refused with HTTP 400 and an
  empty body.
- Present a certificate the client can trust. A self-signed certificate works, but then the client
  must trust that certificate explicitly. Follow the product's certificate management for the server.
- The product Hardening Guideline directs that HTTP is disabled and a current TLS version is used.
  Apply it to the server that hosts the REST API.
- Responses carry `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, a restrictive
  `Content-Security-Policy`, and `X-Frame-Options: DENY`.

## The specification access window

The API specification is not served during normal operation. An administrator opens a short retrieval
window with the **Grant specification access** command on the configuration object, and the
specification is downloaded from `/restapi/yaml` within it. The window is 3 minutes, and the access
window property is read-only and cannot be opened through the API.
Open the window only when a developer needs the specification, and let it close on its own. See
[Retrieving the API Specification](retrieving-the-api-specification.md).

## Sessions

- The server issues a `CSPCID` session cookie, marked `Secure` and `HttpOnly`, and refreshes it on
  every response.
- An idle session expires after about three minutes.

## Availability

- Set the request rate of the client yourself, and back off with a delay of your own on a 429 or a
  slow response.
- An Automation Server has far less capacity than an Enterprise Server. Size the request rate for the
  server tier the integration runs against, and prefer a subscription to repeated reads.
- Create only the subscriptions the client needs and delete them when done, so the client does not
  hold server resources it does not use.

## Network placement

- Place the server behind the customer network boundary, and reach the REST API from inside that
  boundary or over a controlled, authenticated path. The REST API is not intended to be exposed
  directly to the public internet.
- Restrict which hosts can reach the server's HTTPS port to those that need it.

## Next steps

- [Hardening Checklist](hardening-checklist.md), the one-page operator version
- [Authentication and Sessions](authentication-and-sessions.md), the client view of sessions
- [Retrieving the API Specification](retrieving-the-api-specification.md)
