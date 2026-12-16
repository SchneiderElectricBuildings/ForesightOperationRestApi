# Using the Postman Collection

## Goal

Import the EcoStruxure™ Foresight Operation REST API collection and its two environments into Postman,
so you can send every operation of the REST API without writing any code and see several responses
drawn as styled visualizations.

The files are in [`postman/`](../postman/README.md), the gallery of what the visualizations draw is in
[Visualizer Gallery](visualizer-gallery.md), and the images and animations are in
[`images/visualizers/`](../images/visualizers/README.md).

## Prerequisites

- Postman. The requests and their tests run in any client that reads the Postman Collection Format
  v2.1, and the visualizations draw in Postman.
- The three files in the `postman/` folder, being
  `EcoStruxure_Foresight_Operation_REST_API.postman_collection.json`,
  `Foresight_Operation_TEST.postman_environment.json` and
  `Foresight_Operation_PROD.postman_environment.json`.
- A Foresight Operation server with the REST API enabled, and an account on it (see
  [Getting Started](getting-started.md)).

## Steps

1. In Postman, select **Import** to open the **Use Resources** window, and select its **Import** tab.

   ![The Import tab of the Use Resources window](assets/import-collection-open-dialog.png)

2. Select **files**, then select the three files in `postman/`.

3. Check that the collection and both environments are listed and selected.

   ![The collection and the two environments, ready to import](assets/import-collection-confirm.png)

4. Select **Import**.

5. Select an environment in the top right. **Foresight Operation - TEST** is for a test server, and
   **Foresight Operation - PROD** for a server that runs a building.

   ![The environment selector](assets/environment-selector.png)

6. Open the environment, and set `serverUrl` to your server's HTTPS address if it differs from the
   default.

   ![The variables of the environment](assets/environment-variables.png)

7. Add the account to your Postman Vault. The environment reads `username` and `password` from the
   vault, so no file holds a credential. Open **Vault** in the footer of Postman and add the two
   secrets of the environment you use.

   Table – Vault secrets of each environment

   | Environment | Vault secrets |
   | --- | --- |
   | Foresight Operation - TEST | `FORESIGHT_TEST_USERNAME`, `FORESIGHT_TEST_PASSWORD` |
   | Foresight Operation - PROD | `FORESIGHT_PROD_USERNAME`, `FORESIGHT_PROD_PASSWORD` |

8. Open the collection in the sidebar, send **Cookie authentication flow** in **0 Start here**, then
   send the requests of **1 Tour** from the top, with the **Visualize** tab of the response pane open.

   ![The folders of the collection](assets/collection-folders.png)

## Expected Outcome

- The collection appears in the sidebar with its six numbered folders, and both environments in the
  environment selector.
- *Cookie authentication flow* answers `200` and issues a session cookie.
- *Demo 0* answers `200` and stores the demo point in `demo_point_id`.
- Each request of **1 Tour** draws a page like the ones in the
  [Visualizer Gallery](visualizer-gallery.md).

## Notes

### The folders of the collection

Table – Folders of the collection

| Folder | Holds |
| --- | --- |
| 0 Start here | Log on, check that the server answers, and reset the session |
| 1 Tour | The visual demo, from Demo 0 to Demo 7 |
| 2 History | Trend log records and the event log, by time range, type and source, with paging |
| 3 REST reference | Every read, by resource (objects by id and by path, collections), and subscriptions |
| 4 Writes (test servers only) | Value writes, and force and unforce, on the demo point |
| 5 Errors you will meet | One request per kind of error answer, provoked on purpose and explained in the **Visualize** tab |

### The variables of the environment

Each environment holds six variables. Add the credentials to the vault, and change the defaults if
your server differs.

Table – Variables in each environment

| Variable | Default | Meaning |
| --- | --- | --- |
| `env` | `TEST` or `PROD` | The environment name, shown when a write is not sent |
| `serverUrl` | `https://localhost:443` in TEST | Your server's HTTPS address. `baseUrl` is derived as `{{serverUrl}}/restapi/v1` |
| `username` | `{{vault:FORESIGHT_TEST_USERNAME}}` in TEST | A Foresight Operation account, read from the vault |
| `password` | `{{vault:FORESIGHT_TEST_PASSWORD}}` in TEST | The account's password, read from the vault. The environment marks it as a secret |
| `object_path` | `/Server 1/REST API Examples` | The folder the Objects (by path) requests read |
| `writesAllowed` | `true` in TEST, `false` in PROD | Whether the requests that write or force a value are sent |

The requests set every other variable as they run. *Demo 0* stores the demo point in
`demo_point_id`, which the writes act on, and *Get object by path* stores `object_id` for the Objects
reads. *Demo 2b* draws the air handling unit at `demo_unit_path`, a collection variable with the
default `/Server 1/REST API Examples/AHU-1`.

### Writes run only where the environment allows them

Demo 3c, Demo 3e and Demo 6a in **1 Tour**, every request in **4 Writes (test servers only)**, and the
two force errors in **5 Errors you will meet** change a value on the server. They are sent only where
the selected environment sets `writesAllowed` to `true`, which the TEST environment does. In the PROD
environment they are not sent, their tests are skipped, and the console says why. Every other request
reads only, and runs in both.

### The session cookie

The REST API uses a `CSPCID` session cookie. A collection script keeps it and sends it on every
request, so the Postman cookie allowlist is not needed. An idle session ends after 180 seconds, so
after 170 seconds without a request the script drops the cookie and the next request logs on again
with the Basic credentials.

### The demo tour

The **1 Tour** folder is a guided sequence. Run it top to bottom with the **Visualize** tab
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
| Demo 2b | The air handling unit drawn with its live values. The fans turn when the values say they run, the coils show their valve positions and the damper its opening |
| Demo 3a to 3e | Subscribe, wait for a change by long poll, write a value to trigger it, unsubscribe, and restore the point |
| Demo 4 | The event log of the last 24 hours, with totals, events per hour by type, facts derived from the events, and the busiest sources |
| Demo 5 | A trend log of the last 24 hours as a chart, with latest, minimum, maximum, time-weighted average and facts derived from the values |
| Demo 6a, 6b | Try to disable the REST API through the REST API, see the refusal, then find it in the event log |
| Demo 7 | Download the API specification inside the access window, and list its operations |

See [Retrieving the API Specification](retrieving-the-api-specification.md) for the access window.

### Force and unforce

The **Force and unforce** folder in **4 Writes (test servers only)** forces a value, forces it until a
time, writes while forced to show the force holds, and releases the force. The two common error cases
are in **5 Errors you will meet**. It acts on `demo_point_id`, so send *Demo 0* first. **Force a value** forces the current value plus 10 and renders the result as a
banner. **Write while forced** writes the value from before the force, so after **Unforce** the point
is back where it started.

> [!WARNING]
> Forcing a value has real-world effect. Read [Force and Unforce](force-and-unforce.md) before using
> this folder against a real server.

### The visualizations

Several requests call `pm.visualizer.set` in their test script, so the **Visualize** tab renders
dashboards, value tiles, charts and status banners. This is the same data as the raw JSON, presented
so you can read it at a glance. The charts are drawn in the response pane itself and load nothing
from the internet, so they also work on a site network without internet access. The
[Visualizer Gallery](visualizer-gallery.md) shows every one of them.

![Demo 2b, the 3D cutaway of the air handling unit](../images/visualizers/demo2b-air-handler-3d.png)

### Running headless

The vault references are resolved by the Postman app only. To run the collection with Newman or the
Postman CLI, pass `username` and `password` as environment variables at run time, for example with
`--env-var`, and never write them into the environment file. Pass `--insecure` only for a server with a
self-signed certificate.

### Keeping the files in the repository unchanged

Treat the imported collection as read-only reference material. If you need different defaults, fork
it into your own workspace rather than editing the committed files, so the collection stays a reliable
starting point for the next person.

## What's Next

- [Postman folder README](../postman/README.md)
- [Visualizer Gallery](visualizer-gallery.md)
- [Getting Started](getting-started.md)
- [Authentication and Sessions](authentication-and-sessions.md)
