# Using the Postman Collection

The repository ships a Postman collection that exercises every operation of the REST API and renders
several responses as styled visualizations. This guide covers importing it, the variables it uses,
and the demo tour. The files are in [`postman/`](../postman/README.md).

## Import

1. In Postman, select **Import** and choose both files in `postman/`:
   - `EcoStruxure_Foresight_Operation_REST_API.postman_collection.json`
   - `Foresight_Operation_Local.postman_environment.json`
2. Select the **Foresight Operation REST API - Local** environment in the top right.

## Set the variables

The environment holds four variables. Set the credentials, and change the defaults if your server
differs.

Table – Variables in the environment

| Variable | Default | Meaning |
| --- | --- | --- |
| `serverUrl` | `https://localhost:443` | Your server's HTTPS address. `baseUrl` is derived as `{{serverUrl}}/restapi/v1` |
| `username` | empty | A Foresight Operation account |
| `password` | empty | The account's password. The environment marks it as a secret |
| `object_path` | `/Server 1/REST API Examples` | The folder the Objects (by path) requests read |

The requests set every other variable as they run. *Demo 0* stores the demo point in
`demo_point_id`, which the Objects write requests and the Force folder act on, and *Get object by
path* stores `object_id` for the Objects reads. *Demo 2b* draws the air handling unit at
`demo_unit_path`, a collection variable with the default `/Server 1/REST API Examples/AHU-1`.

## The session cookie

The REST API uses a `CSPCID` session cookie. A collection script keeps it and sends it on every
request, so the Postman cookie allowlist is not needed. An idle session ends after 180 seconds, so
after 170 seconds without a request the script drops the cookie and the next request logs on again
with the Basic credentials.

## The demo tour

The **Demo (Visualizer)** folder is a guided sequence. Run it top to bottom with the **Visualize** tab
open.

> [!IMPORTANT]
> Demo 7 needs the specification access window. Before you send it, an operator right-clicks
> **REST API Server Configuration** under System, EcoStruxure Web Services, in WorkStation and clicks
> **Grant specification access**. The window is open for 3 minutes. Outside it the server answers 403,
> by design, and the visualizer shows these steps.

Table – The demo sequence

| Step | What it shows |
| --- | --- |
| Demo 0, 0b | Discover the demo folder, its demo point and a trend log, and remember their ids |
| Demo 1 | Browse the object tree, with folders, points and programs told apart |
| Demo 2 | Live values of a folder as tiles, with a sparkline and the change since the last send |
| Demo 2b | The air handling unit drawn with its live values. The fan turns when its status says it runs, the coils show their valve positions and the damper its opening |
| Demo 3a to 3e | Subscribe, wait for a change by long poll, write a value to trigger it, unsubscribe, and restore the point |
| Demo 4 | The event log of the last 24 hours, with totals, events per hour by type, facts derived from the events, and the busiest sources |
| Demo 5 | A trend log of the last 24 hours as a chart, with latest, minimum, maximum, time-weighted average and facts derived from the values |
| Demo 6a, 6b | Try to disable the REST API through the REST API, see the refusal, then find it in the event log |
| Demo 7 | Download the API specification inside the access window, and list its operations |

See [Retrieving the API Specification](retrieving-the-api-specification.md) for the access window.

## The Force and unforce folder

This folder forces a value, forces it until a time, writes while forced to show the force holds,
releases the force, and shows the two common error cases. It acts on `demo_point_id`, so send
*Demo 0* first. **Force a value** forces the current value plus 10 and renders the result as a
banner. **Write while forced** writes the value from before the force, so after **Unforce** the point
is back where it started.

> [!WARNING]
> Forcing a value has real-world effect. Read [Force and Unforce](force-and-unforce.md) before using
> this folder against a real server.

## The visualizations

Several requests call `pm.visualizer.set` in their test script, so the **Visualize** tab renders
dashboards, value tiles, charts and status banners. This is the same data as the raw JSON, presented
so you can read it at a glance. The charts are drawn in the response pane itself and load nothing
from the internet, so they also work on a site network without internet access. The
[Visualizer Gallery](visualizer-gallery.md) shows every one of them.

![Demo 2b, the 3D cutaway of the air handling unit](../images/visualizers/demo2b-air-handler-3d.png)

## See also

- [Postman folder README](../postman/README.md)
- [Visualizer Gallery](visualizer-gallery.md)
- [Getting Started](getting-started.md)
- [Authentication and Sessions](authentication-and-sessions.md)
