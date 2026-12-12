# Getting Started

Your first request against an EcoStruxure&trade; Foresight Operation server, in about ten minutes,
with curl.

## What you need

- A Foresight Operation server with the **REST API Server Interface** enabled by an administrator. It
  is disabled on a fresh server. See [Configuration and Hardening](configuration-and-hardening.md).
- The HTTPS address of the server. The REST API answers on the same port as WebStation. If the
  server uses the default port the base URL is `https://<server>/restapi/v1`; on another port it is
  `https://<server>:<port>/restapi/v1`.
- A user name and password of an account on that server. The permissions of that account apply to
  every request.
- curl, or any HTTP client that keeps cookies.

> [!NOTE]
> The examples in this repository do the same steps in Python, Node.js, and .NET, and read the
> credentials from environment variables. This page uses curl so you can see the raw exchange.

## 1. Authenticate and read the server object

```bash
curl -sk -u "user:password" -c cookies.txt "https://<server>/restapi/v1/objects"
```

```json
{"object": {"path": "/Server 1", "name": "Server 1", "id": "<server id>", "description": "",
            "type": "server.ES", "resourceType": "object", "isContainer": true}}
```

Two things happened. The server accepted the Basic credentials over HTTPS and answered with the root
object, and it set a cookie named `CSPCID` that curl saved to `cookies.txt`. The cookie is your
session.

`-k` skips certificate validation and belongs in a first test only. Many servers present a
self-signed certificate. For anything beyond a first test, trust the server's certificate rather than
skipping validation. See [Authentication and Sessions](authentication-and-sessions.md).

## 2. Send the cookie on every later request

```bash
curl -sk -b cookies.txt -c cookies.txt "https://<server>/restapi/v1/objects/children?path=%2FServer%201"
```

`-b` sends the saved cookie and `-c` saves the refreshed one. Paths are URL encoded, so the space in
`Server 1` becomes `%20` and the slash `%2F`.

```json
{"object": {"path": "/Server 1", "name": "Server 1", "id": "<server id>", "type": "server.ES",
  "resourceType": "object", "isContainer": true,
  "children": [
    {"path": "/Server 1/System", "name": "System", "id": "<id>", "type": "server.SystemFolder",
     "resourceType": "object,collection", "isContainer": true},
    {"path": "/Server 1/REST API Examples", "name": "REST API Examples", "id": "<id>",
     "type": "system.base.Folder", "resourceType": "object,collection", "isContainer": true}]}}
```

Walk down the tree by repeating the call with a child path, or by id with
`GET /objects/{id}/children`. `isContainer` false means there is nothing below.

## 3. Read a value

```bash
curl -sk -b cookies.txt -c cookies.txt \
  "https://<server>/restapi/v1/objects/values?path=<url-encoded path of a point>&properties=Value,DESCR"
```

```json
{"object": {"path": "/Server 1/Site/AHU1/SupplyTemp", "name": "SupplyTemp", "id": "<id>",
  "type": "server.point.AV", "resourceType": "object", "isContainer": false,
  "values": [{"name": "Value", "datatype": "Double", "unit": "degC", "value": "21.4"},
             {"name": "DESCR", "datatype": "String", "value": "Supply air temperature"}]}}
```

Every value is a JSON string. Convert it using `datatype`. Without the `properties` parameter you get
the default property of the object, which is `Value` for a point.

## 4. Write a value

```bash
curl -sk -b cookies.txt -c cookies.txt -X PATCH -H "Content-Type: application/json" \
  -d '{"properties":[{"name":"Value","value":"22"}]}' \
  "https://<server>/restapi/v1/objects/<object id>"
```

```json
{"object": {"propertyErrors": []}}
```

An empty `propertyErrors` means the write succeeded. The value is a string even when it is a number.
A PATCH is **all or nothing**, so if one property in the request is refused, none is written and the
others come back with error 458758, "Not processed". The write is recorded in the event log of the
server as a *Property changed* event with the value before and after. See
[Objects, Values, and Writes](objects-values-and-writes.md).

## 5. Force and release a value

```bash
curl -sk -b cookies.txt -c cookies.txt -X PATCH -H "Content-Type: application/json" \
  -d '{"properties":[{"name":"Value","value":"30","forceState":"force"}]}' \
  "https://<server>/restapi/v1/objects/<object id>"
```

A read then shows `"isForced": true`. Release it with `forceState` set to `unforce` and no value. A
force needs the same permission as forcing in WorkStation. See [Force and Unforce](force-and-unforce.md).

## 6. Read a day of a trend log

```bash
curl -sk -b cookies.txt -c cookies.txt \
  "https://<server>/restapi/v1/trendlogs/<trend log id>?fromTime=2026-11-20T00:00:00Z&toTime=2026-11-21T00:00:00Z"
```

A page holds up to 5000 records. When `responseStatus.morePages` is true, repeat with
`?pageRef=<responseStatus.pageRef>` until it is false. See [Trend Logs and Event Log](trend-logs-and-event-log.md).

## 7. Stop polling, subscribe

```bash
curl -sk -b cookies.txt -c cookies.txt -X POST -H "Content-Type: application/json" \
  -d '{"subscriptions":[{"objectProperty":{"id":"<object id>","name":"Value"}}]}' \
  "https://<server>/restapi/v1/subscriptions"
curl -sk -b cookies.txt -c cookies.txt "https://<server>/restapi/v1/subscriptions/<subscriptionId>"
```

The first poll returns the current value at once. After that it waits up to 10 seconds and returns as
soon as the value changes. Repeat it in a loop. See [Subscriptions](subscriptions.md).

## When it does not work

Table – First-request problems

| Symptom | Cause | Fix |
| --- | --- | --- |
| Connection refused, or an HTML page | Wrong host or port, or a WebStation address instead of `/restapi/v1` | Use the HTTPS port of the server and the `/restapi/v1` base path |
| `400 Bad Request`, empty body | Request on the HTTP port, or the interface is disabled | Use `https://`, confirm the interface is enabled |
| `401 Unauthorized`, header `WWW-Authenticate: Basic realm=ews@SxWBM` | No credentials, wrong credentials, or an expired cookie | Send `-u user:password`, or delete the cookie file and authenticate again |
| `401` although the credentials are right and the session was active a moment ago | A stale cookie value was sent | Always send the newest cookie value |
| `200 OK` with `"error":{"message":"Invalid ID"...,"id":65562}` | Unknown object, trend log, or collection id | Read the id again from a listing |
| `200 OK` with `"error":{"message":"Object does not exist"...,"id":262148}` | Unknown path below the server | Check the spelling and the case, child paths are case sensitive |
| `200 OK` with `"error":{"message":"Offline"...,"id":327681}` | A path whose first segment is not the server name | Start the path with `/Server 1`, or whatever the server is called |

The full list is in [Error Reference](error-reference.md).

## Next steps

- [Authentication and Sessions](authentication-and-sessions.md), the cookie and the session timeout
- [Objects, Values, and Writes](objects-values-and-writes.md), before the integration goes to production
- Copy a runnable client from the [examples](../examples/README.md)
