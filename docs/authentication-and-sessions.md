# Authentication and Sessions

The REST API uses a user account of the server and a cookie session. This page covers how a client
logs on, how the session behaves, and the one timing rule that catches most clients.

## Logon

A client authenticates with HTTP Basic authentication over HTTPS, using a Foresight Operation user
account.

```bash
curl -sk -u "user:password" -c cookies.txt "https://<server>/restapi/v1/objects"
```

The server validates the credentials and answers with the requested object and a session cookie named
`CSPCID`:

```text
Set-Cookie: CSPCID=<value>; Path=/; Secure; HttpOnly; Max-Age=300
```

The permissions of the account apply to every request. Object browsing, reads, writes, force, and
subscriptions all follow the account's permissions. A request for an object the account cannot see is
refused with error 196608, "Authorization error".

> [!IMPORTANT]
> Scope one account per application. Two applications get two accounts, so one can be disabled or
> have its password rotated without stopping the other, and so the Events pane attributes each
> application's writes correctly.

### Accounts that require multi-factor authentication

The REST API has no way to present a second factor. An account in a user account group that requires
multi-factor authentication gets **404 with an empty body** and a `CSPCID` cookie on logon, and every
request with that cookie gets 401. Use an account outside any group that requires multi-factor
authentication for an integration.

## The session cookie

After logon, send the cookie on every request and save the refreshed value the server returns:

```bash
curl -sk -b cookies.txt -c cookies.txt "https://<server>/restapi/v1/objects/children?path=%2FServer%201"
```

The server refreshes the `CSPCID` value on every response. A client that keeps a cookie jar and
sends the newest value stays logged on. A client that caches an old value and re-sends it will be
refused with 401.

You can authenticate with Basic on every request instead of using the cookie, but each Basic logon
starts a new session, and the server writes a *User logged on* event for every new session. A client
that logs on for every request fills the event log with logons, so keep the cookie.

## Session timeout

> [!IMPORTANT]
> An idle session expires after 3 minutes (180 seconds) without a request. The `Max-Age` on the cookie is 300
> seconds, which is longer than the idle timeout, so do not rely on the cookie `Max-Age` to decide
> when to re-authenticate.

When a session expires, the next request returns 401 with the Basic challenge. Drop the expired
cookie, re-authenticate with the credentials, and continue with the new cookie. A request that still
carries the expired cookie is refused with 401 even when it also carries valid Basic credentials. A
robust client keeps the credentials available for the life of the client and re-authenticates
transparently on a 401.

A busy client never idles long enough to time out. A client that polls or subscribes every few
seconds keeps its session alive by the traffic itself.

## Subscriptions are bound to the session

A subscription belongs to the cookie session that created it, not to the user account. Another
session, even for the same user, cannot poll or delete it and receives error 65544, "Invalid
subscription". Keep one cookie jar for the life of a subscription. See [Subscriptions](subscriptions.md).

## Transport and certificates

- The REST API is **HTTPS only**. A request to the plain HTTP port is refused with HTTP 400 and an
  empty body.
- Many servers present a **self-signed certificate**. The right answer is to trust that server's
  certificate, by adding it to your client's trust store, not to disable certificate validation.
- The examples validate the certificate by default. Each offers an explicit, clearly labeled
  `--insecure` option for a first test against a lab server only. Never carry that option into
  production.
- Responses carry `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, a restrictive
  `Content-Security-Policy`, and `X-Frame-Options: DENY`.

## What good session handling looks like

- Hold the credentials for the life of the client, in memory from the environment or a secret store.
- Keep one cookie jar per logical session, and send the newest cookie value every time.
- Re-authenticate transparently on a 401, then retry the request once.
- Do not log the `Authorization` header or the `Set-Cookie` value.
- Scope one account per application.

## Next steps

- [Objects, Values, and Writes](objects-values-and-writes.md)
- [Configuration and Hardening](configuration-and-hardening.md), for the server-side view
- The [REST Quickstart](../examples/rest-quickstart-python/) example, which implements logon and the cookie
