# Error Reference

The REST API reports errors in two ways. Transport problems use HTTP status codes. Everything else
arrives inside an HTTP 200 response, in an `error` object with a numeric `id`, or in a
`propertyErrors` array for a write. This page lists the codes a client should handle.

## HTTP status codes

Table – Transport-level responses

| Status | When | Notes |
| --- | --- | --- |
| `200 OK` | Normal, including most errors | Read the body for an `error` object or `propertyErrors` |
| `400 Bad Request`, empty body | Request on the HTTP port, or the interface is disabled | Use HTTPS, confirm the interface is enabled |
| `400 Bad Request`, with a body | An unknown resource path, answered with 589863 | Check the path |
| `401 Unauthorized` | No credentials, wrong credentials, or an expired session | Authenticate, or re-send the newest cookie |
| `403 Forbidden`, empty body | The specification access window is closed | Have an administrator run Grant specification access |
| `404 Not Found`, empty body | A method no resource supports, such as `PUT` | Use `PATCH` to write |
| `404 Not Found`, empty body, with a `CSPCID` cookie, on logon | The account is in a group that requires multi-factor authentication, which the REST API cannot present | Use an account outside any group that requires multi-factor authentication |
| `429 Too Many Requests` | The server asks the client to slow down | Back off with a delay of your own, then retry |

A method that an existing resource does not support, such as `DELETE /objects`, is not a 400. It
answers 200 with error 589863 in the body.

## Error objects inside a 200

An error returns inside the body as:

```json
{"object": {"error": {"message": "Invalid ID", "info": "999999999", "id": 65562}}}
```

or, for a request that is not scoped to one object:

```json
{"error": {"message": "Bad request", "info": "/restapi/v1/...", "id": 589863}}
```

Table – Common error ids

| id | message | Cause |
| --- | --- | --- |
| 65536 | Invalid data | A value of the wrong type or an invalid `forceState` |
| 65537 | Invalid path | A malformed path, for example a trailing or double slash, or a `..` segment |
| 65542 | Object property does not exist | An unknown property name on a read |
| 65543 | Missing property | A `force` with no `value`, or a property entry with no `name` |
| 65544 | Invalid subscription | The subscription is gone, or belongs to another session |
| 65562 | Invalid ID | An unknown object, trend log, or collection id |
| 65565 | Invalid Time parameter | A `forceUntil` in the past or not a valid time |
| 65567 | Invalid Value | A write value sent as a JSON number rather than a string, or a subscription id that is not a number, for example a poll sent before the create call returned an id |
| 65580 | The object property does not exist | A write to an unknown property name |
| 196608 | Authorization error | The account cannot see or change this object |
| 262147 | Read only property | A write to a value that a program or a binding drives, even when `/properties` lists it with `isReadOnly` false |
| 262148 | Object does not exist | An unknown path below the server, often a case mismatch |
| 262211 | Interface settings cannot be changed within the interface itself | A write to the REST API Server Configuration object |
| 327681 | Offline | A path whose first segment is not the server name |
| 393217 | Service not supported | A values read of an object that is listed but cannot be read, such as the MQTT statistics object |
| 458758 | Not processed | A valid property rolled back because another property in the same PATCH failed |
| 458849 | Failed parse parameters | An empty request body on a `PATCH`, or a subscription request body that is not a JSON object, for example a bare array |
| 589847 | Illegal attribute usage | A `forceUntil` without `forceState`, or an `unforce` with a value |
| 589863 | Bad request | An unknown resource path, answered with HTTP 400, or a method an existing resource does not support, answered with HTTP 200 |
| 655424 | Reject missing required parameter | A required parameter that is absent or has the wrong shape. The `info` field names it, for example `subscriptions` sent as an object instead of an array |

## Write errors, per property

A `PATCH` returns a `propertyErrors` array, with one entry per property that failed. An empty array
means every property was written.

```json
{"object": {"propertyErrors": [
  {"name": "Value", "error": {"message": "Invalid data", "info": "abc", "id": 65536}},
  {"name": "DESCR", "error": {"message": "Not processed", "info": "", "id": 458758}}]}}
```

Because a PATCH is all or nothing, when one property fails the others come back with 458758, "Not
processed". See [Objects, Values, and Writes](objects-values-and-writes.md).

## A client's error strategy

- **Check the HTTP status first.** A 401 means re-authenticate. A 400 with an empty body means the
  transport is wrong. A 429 means back off.
- **Then read the body.** A 200 can still carry an `error` or `propertyErrors`.
- **Treat 196608 as a permission problem**, not a missing object. The object may exist and simply be
  out of this account's scope.
- **Do not confuse 327681 "Offline" with a server outage.** It means the first path segment is not
  the server name.
- **On a write, read every `propertyErrors` entry.** Do not assume a valid property succeeded.

## Next steps

- [Troubleshooting](troubleshooting.md)
- [Objects, Values, and Writes](objects-values-and-writes.md)
- [Authentication and Sessions](authentication-and-sessions.md)
