# Hardening Checklist

A one-page checklist for commissioning or auditing a server that exposes the REST API. It is grouped
by the seven foundational requirements of IEC 62443, the framing Schneider Electric uses for its
secure development lifecycle, so an assessor can place each item. Full detail is in
[Configuration and Hardening](configuration-and-hardening.md).

Use this as a review gate, not a substitute for the product's own Hardening Guideline and IT and
Cybersecurity System Guide.

## FR1 Identification and authentication

- [ ] A dedicated Foresight Operation account exists for each integration, not a shared one.
- [ ] Each account has a strong password, managed and rotated per your credential policy.
- [ ] Accounts that must not authenticate interactively are used only by their integration.
- [ ] No credential is stored in a client's source, configuration file in version control, or command
      line. Credentials come from an environment variable or a secret store.

## FR2 Use control

- [ ] Each integration account is granted the minimum permissions it needs, scoped to the branch it
      works with.
- [ ] An account that only reads has read-only permissions.
- [ ] Only accounts that must override values have the force permission.
- [ ] The interface is enabled only on the servers that need it, and configuration is changed in
      WorkStation or WebStation only. A write to the configuration object is confirmed to be refused
      (error 262211).

## FR3 System integrity

- [ ] The REST API is reached over HTTPS only. The plain HTTP port is confirmed to refuse requests.
- [ ] The server presents a certificate the clients trust, managed through the product's certificate
      management. Clients validate it and do not disable validation.
- [ ] A current TLS version is used, per the product Hardening Guideline, and legacy TLS is disabled.
- [ ] Clients send the newest session cookie value and re-authenticate on a 401, rather than reusing
      a stale session.

## FR4 Data confidentiality

- [ ] Credentials are never written to logs, by the server operator or the client. Error handling
      does not echo the `Authorization` header or the `Set-Cookie` value.
- [ ] The API specification is not left publicly retrievable. The access window is opened only when a
      developer needs it and is allowed to close on its own.
- [ ] The downloaded specification file is kept out of shared or public repositories.

## FR5 Restrict data flow

- [ ] The server sits behind the customer network boundary. The REST API is not exposed directly to
      the public internet.
- [ ] Network access to the server's HTTPS port is restricted to the hosts that need it.
- [ ] An integration on an Automation Server is confirmed to see only that server's subtree, and an
      estate-wide integration runs on the Enterprise Server by design, not by working around the
      scope.

## FR6 Timely response to events

- [ ] REST API writes, forces, and refused configuration writes are confirmed to appear in the event
      log, and the event log is retained and monitored.
- [ ] A dedicated account per integration is in place so the Events pane attributes each application's
      actions.
- [ ] A licensing violation alarm, if present, is understood and resolved by licensing the feature,
      not ignored.

## FR7 Resource availability

- [ ] The client sets its own request rate and backs off with its own delay on a 429 or a slow
      response.
- [ ] The client creates only the subscriptions it needs and deletes them when done.
- [ ] The request rate is sized for the server tier, an Automation Server having far less capacity
      than an Enterprise Server, and the client prefers a subscription to repeated reads.
- [ ] A force the client makes is released when the client stops, preferably with `forceUntil` so the
      server releases it even if the client does not.

## Sign-off

- [ ] The items above are reviewed for this server, and any that do not apply are recorded with the
      reason.
- [ ] The review is dated and attributed, and re-run when the integration or the server configuration
      changes.

## References

- [Configuration and Hardening](configuration-and-hardening.md)
- The product's Hardening Guideline and IT and Cybersecurity System Guide
- [Repository Security](../SECURITY.md)
