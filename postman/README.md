# Postman Collection

A Postman collection for the EcoStruxure&trade; Foresight Operation REST API, with a visualizer-driven
demo and a request for every operation. It covers specification 1.113.

Table – Files in this folder

| File | What it is |
| --- | --- |
| `EcoStruxure_Foresight_Operation_REST_API.postman_collection.json` | The collection, 69 requests in 10 folders, with HTML visualizations |
| `Foresight_Operation_Local.postman_environment.json` | A matching environment with empty credentials, ready to fill in |

## Import and run, in five minutes

1. In Postman, select **Import** and choose both files in this folder.
2. Select the **Foresight Operation REST API - Local** environment, top right.
3. Set the environment values:
   - `serverUrl`, your server's HTTPS address. The default is `https://localhost:443`. `baseUrl` is
     derived as `{{serverUrl}}/restapi/v1`.
   - `username` and `password`, a Foresight Operation account.
   - `object_path`, the folder the Objects (by path) requests read. The default is
     `/Server 1/REST API Examples`.
4. Open **Demo (Visualizer)** and run the requests in order from **Demo 0**. Each one renders a styled
   view in the **Visualize** tab.

## What is inside

Table – Folders

| Folder | Covers |
| --- | --- |
| **Authentication** | The cookie logon handshake, and a reset-session request |
| **Demo (Visualizer)** | A guided tour with HTML visualizations that browse the tree, read live values, draw the air handling unit, subscribe and watch a change, read the event log, chart a trend log, see the control-plane refusal, and download the specification |
| **Objects** | Read and write objects by id, including children, properties, and values |
| **Objects (by path)** | The same reads addressed by path |
| **Force and unforce** | Force a value, force until a time, release it, and the error cases, with a visualizer |
| **Collections** | Read collections and their values |
| **Trend logs** | Read trend log history by time range, with paging |
| **Event log** | Read events by type, source, and time, with paging |
| **Subscriptions** | Create, add to, poll, and delete subscriptions |
| **Testing and utilities** | Helpers for ids, paths, and session state |

## The visualizations

Several requests set a visualization with `pm.visualizer.set`, so the **Visualize** tab shows a
dashboard, value tiles with sparklines, a trend chart, or a status banner instead of raw JSON. The
demo folder is built around them, and the **Force a value** request shows the forced result as a
banner. The charts are drawn in the response pane and load nothing from the internet.

Demo 7 needs the specification access window. Before you send it, an operator runs **Grant
specification access** on REST API Server Configuration in WorkStation. The window stays open for 3
minutes, and outside it the server answers 403, by design.

## Authentication, how it works here

The collection uses collection-level **Basic** authentication with `{{username}}` and `{{password}}`.
The first request logs on and the server returns a `CSPCID` session cookie. A collection script keeps
that cookie and sends it on every later request, so the Postman cookie allowlist is not needed. An
idle session ends after 180 seconds, so after 170 seconds without a request the script drops the
cookie and the next request logs on again with the Basic credentials. The **Reset session** request
drops the cookie on purpose, to start a fresh session.

## Safety

The demo, the Objects write requests and the Force folder write to and force one demo point, the one
*Demo 0* stores in `demo_point_id`, then restore and release it. Point the demo variables at
a demo or test point, not a live control point, and read the request descriptions before running one
against a production server. Forcing a value has real-world effect.

## See also

- [Getting Started](../docs/getting-started.md)
- [Authentication and Sessions](../docs/authentication-and-sessions.md)
- [Using the Postman Collection](../docs/using-the-postman-collection.md)
- [Retrieving the API Specification](../docs/retrieving-the-api-specification.md), for the spec the
  collection is built from
