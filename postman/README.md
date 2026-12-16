# Postman Collection

![Postman](https://img.shields.io/badge/Postman-FF6C37?logo=postman&logoColor=white)

> This folder holds one API collection in the Postman Collection Format v2.1, with one environment
> file per kind of server. The visualizations use the Postman visualizer, so they draw in Postman.
> The requests and their tests also run in other clients and headless.

## Goal

Gives you every operation of the EcoStruxure&trade; Foresight Operation REST API in one collection,
without writing code, and shows what the API gives an application. The requests in the tour draw their
answer in the **Visualize** tab of the response pane, as live value tiles, an air handling unit with its
values, a subscription watching a change, an event log and a trend chart. It covers specification 1.113.

The collection contains six folders.

- `0 Start here` logs on, checks that the server answers, and resets the session.
- `1 Tour` holds the visual demo, from Demo 0 to Demo 7. Send Demo 0 first.
- `2 History` reads trend log records and the event log, by time range, type and source, with paging.
- `3 REST reference` holds every read of the API, by resource, and the subscription requests.
- `4 Writes (test servers only)` holds the requests that write or force a value. They are sent only
  in the TEST environment.
- `5 Errors you will meet` provokes each kind of error answer on purpose and explains it, being a
  `401` with an empty body, a `400` with error 589863, a `404` with an empty body, an `error` object in
  a `200`, and the `propertyErrors` of a refused write.

## Prerequisites

- Postman, desktop app or web
- A Foresight Operation server with the REST API enabled, and an account on it that is in no group
  requiring multi-factor authentication (see [Getting Started](../docs/getting-started.md))
- Network, outbound HTTPS to your server

## Files

| File | Purpose |
| --- | --- |
| `EcoStruxure_Foresight_Operation_REST_API.postman_collection.json` | The collection, with its six folders |
| `Foresight_Operation_TEST.postman_environment.json` | The environment "Foresight Operation - TEST", for a test server, with references to the TEST vault secrets. Writes are allowed |
| `Foresight_Operation_PROD.postman_environment.json` | The environment "Foresight Operation - PROD", for a server that runs a building, with references to the PROD vault secrets. Writes are not sent |
| `SECURITY.md` | How the collection handles credentials, the network and data |

## Steps

### 1. Import the Collection and Both Environments

Follow [Using the Postman Collection](../docs/using-the-postman-collection.md) and import the three
files. The environments are separate files, so switching between a test server and a server that runs
a building is a choice in the environment list, and nothing in the collection changes.

### 2. Add Your Credentials to the Vault

Each environment reads two credentials from your Postman Vault. Add the secrets of every environment
you use.

| Environment | Vault secrets |
| --- | --- |
| Foresight Operation - TEST | `FORESIGHT_TEST_USERNAME`, `FORESIGHT_TEST_PASSWORD` |
| Foresight Operation - PROD | `FORESIGHT_PROD_USERNAME`, `FORESIGHT_PROD_PASSWORD` |

No file in this folder contains a credential. Set `serverUrl` in each environment to your server's
HTTPS address. `baseUrl` is derived as `{{serverUrl}}/restapi/v1`.

### 3. Start Here

Select an environment, then send `Cookie authentication flow` in `0 Start here`. It logs on with the
Basic credentials of the environment, and the server returns a `CSPCID` session cookie that the
collection sends on every later request.

### 4. Take the Tour

Send the requests in `1 Tour` from Demo 0, with the **Visualize** tab open. For the subscription demo,
open Demo 3b and Demo 3c in two tabs, send 3b, then 3c, then look at 3b.

Demo 7 needs the specification access window. Before you send it, an operator runs **Grant
specification access** on REST API Server Configuration in WorkStation. The window stays open for 3
minutes, and outside it the server answers 403, by design.

### 5. Use the References

Send the requests in `2 History` and `3 REST reference` from the top of each folder. A list request
stores the id of an item it returned, such as `trendlog_id` or `collection_id`, so the requests after it
have an id, and a paged read stores `page_ref` when more pages follow.

### 6. Write on a Test Server Only

The requests in `4 Writes (test servers only)`, Demo 3c, Demo 3e and Demo 6a in `1 Tour`, and the two
force errors in `5 Errors you will meet` change a value on the server. They are sent only when the
selected environment sets `writesAllowed` to `true`, which the TEST environment does. In the PROD
environment they are not sent, and their tests are skipped. They act on the demo point that Demo 0
stores in `demo_point_id`, then restore and release it. Forcing a value has real-world effect, so point
the demo variables at a demo or test point, never a live control point.

### 7. Meet the Errors

Send the requests in `5 Errors you will meet`. Each one provokes one kind of error answer, and the
**Visualize** tab names it and says what to do. Most errors arrive as HTTP 200 with an `error` object
or a `propertyErrors` list, so a client reads the body as well as the status. See
[Error Reference](../docs/error-reference.md).

## Expected Outcome

- Every request's tests pass in the test results panel, and in the PROD environment the writes are
  skipped.
- `Demo 2b - The air handling unit` draws the unit as a cutaway with its live values, its fans turning
  when the values say they run. A component the unit has no point for is drawn as an empty dashed
  frame.
- `Demo 3b` receives the change that `Demo 3c` writes.
- Each request in `5 Errors you will meet` explains the error it provokes.

### What the Pages Look Like

These pages were drawn from real answers of a server running the [demo database](../demo/README.md).
Every page is in the [Visualizer Gallery](../docs/visualizer-gallery.md).

![Demo 2b, the air handling unit with its fans turning](../images/visualizers/demo2b-air-handler.gif)

## Notes

### Authentication, How It Works Here

The collection uses collection-level **Basic** authentication with `{{username}}` and `{{password}}`,
which the environment reads from the vault. The first request logs on and the server returns a
`CSPCID` session cookie. A collection script keeps that cookie and sends it on every later request, so
the Postman cookie allowlist is not needed. An idle session ends after 180 seconds, so after 170
seconds without a request the script drops the cookie and the next request logs on again. The
**Reset session** request drops the cookie on purpose, to start a fresh session.

### Running Headless

The vault references are resolved by the Postman app only. To run the collection with Newman or the
Postman CLI, pass `username` and `password` as environment variables at run time, for example with
`--env-var`, and never write them into the environment file.

## What's Next

- [Using the Postman Collection](../docs/using-the-postman-collection.md)
- [Visualizer Gallery](../docs/visualizer-gallery.md)
- [Getting Started](../docs/getting-started.md)
- [Authentication and Sessions](../docs/authentication-and-sessions.md)
- [Retrieving the API Specification](../docs/retrieving-the-api-specification.md), for the specification
  the collection is built from
