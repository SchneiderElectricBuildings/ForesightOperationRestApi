# EcoStruxure&trade; Foresight Operation REST API - Developer Starter Pack

![Python](https://img.shields.io/badge/Python-3776AB?logo=python&logoColor=white)
![Node.js](https://img.shields.io/badge/Node.js-339933?logo=node.js&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)
![Postman](https://img.shields.io/badge/Postman-FF6C37?logo=postman&logoColor=white)

This starter pack gives integrators and independent software vendors a practical path to build on the **EcoStruxure&trade; Foresight Operation REST API**, the RESTful integration interface of a Foresight Operation server.

The REST API reads and writes the objects, properties, and values of a Foresight Operation server over HTTPS with JSON. A client can browse the object tree, read and write values, force and release values, read collections, read trend log history by time range, read the event log, and subscribe to value changes. REST operations are under the base path `/restapi/v1` on the server's own HTTPS port.

- **Read**: object tree &middot; property values &middot; collections &middot; trend log history &middot; event log
- **Write**: property values &middot; force and release of values
- **Stream**: value-change subscriptions by long poll
- **Authenticate**: a Foresight Operation user account, HTTP Basic logon, then a `CSPCID` session cookie

![The Postman demo drawing an air handling unit from live REST API values](images/visualizers/demo2b-air-handler.gif)

---

## Documentation

Use this page as the home page, then use the documentation summary for the full map of guides.

- **Start here:** [Getting Started](docs/getting-started.md)
- **Then secure the connection:** [Authentication and Sessions](docs/authentication-and-sessions.md)
- Explore the full set by starting with the [Documentation Summary](docs/README.md)

---

## Examples

The starter pack includes runnable examples in Python, Node.js, and .NET. Each example is self-contained, reads credentials from environment variables, manages its own session cookie, and exits with a meaningful code.

For the full catalog and conventions, see [Examples Overview](examples/README.md).

> [!NOTE]
> **Time to first request: ~10 minutes**, assuming an administrator has enabled the interface and given you a user account.

Table – Example scenarios

| Scenario | Languages | What it helps you validate |
| --- | --- | --- |
| REST Quickstart | [Python](examples/rest-quickstart-python/) - [Node.js](examples/rest-quickstart-nodejs/) - [.NET](examples/rest-quickstart-dotnet/) | Logon, the session cookie, and your first authenticated read |
| Explore Operations | [Python](examples/explore-operations-python/) - [Node.js](examples/explore-operations-nodejs/) - [.NET](examples/explore-operations-dotnet/) | Opening the specification access window and listing the operations the server offers |
| Read and Write | [Python](examples/read-write-python/) - [Node.js](examples/read-write-nodejs/) - [.NET](examples/read-write-dotnet/) | Reading a value, writing it, restoring it, and the all-or-nothing PATCH |
| Force and Unforce | [Python](examples/force-unforce-python/) - [Node.js](examples/force-unforce-nodejs/) - [.NET](examples/force-unforce-dotnet/) | Forcing a value, forcing it until a time, and releasing it |
| Subscriptions | [Python](examples/subscriptions-python/) - [Node.js](examples/subscriptions-nodejs/) - [.NET](examples/subscriptions-dotnet/) | Creating a subscription and receiving value changes by long poll |

The examples work against any Foresight Operation server, and you supply the target object. For a
ready-made target, import the small, generic [demo database](demo/README.md) and the examples and the
Postman demo run against its paths out of the box. It is optional and is not a copy of any production
demo.

---

## Postman collection

The repository also ships a Postman collection that exercises every operation and renders several
responses as styled visualizations, with a guided tour, the writes in a folder of their own, and one
request per kind of error. Two environments, TEST and PROD, read your credentials from the Postman
Vault, and the requests that write run only in TEST. See
[`postman/`](postman/README.md) and the [Using the Postman Collection](docs/using-the-postman-collection.md)
guide, and see every visualization in the [Visualizer Gallery](docs/visualizer-gallery.md).

| Trend log history | Value-change subscriptions |
| --- | --- |
| ![The trend chart with its crosshair](images/visualizers/demo5-trend-crosshair.gif) | ![Subscribe, write and receive the change](images/visualizers/demo3-subscription.gif) |

---

## The API specification

The specification is not published in this repository. Access to it is controlled by the server, so that the full list of endpoints is not exposed during normal operation. An administrator runs the **Grant specification access** command on the REST API Server Configuration object, which opens a short retrieval window, and the specification is then downloaded from `/restapi/yaml` on your own server.

See [Retrieving the API Specification](docs/retrieving-the-api-specification.md) for the full procedure, and the [Explore Operations](examples/explore-operations-python/) example for a script that does it.

---

## Server-side prerequisites

The REST API is disabled by default. Before a client can connect, an administrator:

1. Enables **REST API Server Interface** on the REST API Server Configuration object, found under System, EcoStruxure Web Services, in Foresight WorkStation or WebStation.
2. Creates or assigns a user account with the permissions the client needs. The permissions of that account apply to every request.
3. Confirms the server holds a Foresight Operation license in the Advanced or Advanced Plus tier for the REST API feature.

See [Configuration and Hardening](docs/configuration-and-hardening.md) for the full server-side checklist.

---

## Support

**For access, licensing, or server configuration:**
Contact your Schneider Electric representative. Include the server version, the interface state, the account used, the request you made, and the response you got. The answer often depends on configuration that only the server administrator can see.

**For issues with examples or documentation:**
Please [open a GitHub issue](https://github.com/SchneiderElectricBuildings/ForesightOperationRestApi/issues) with a clear description, including any error messages or examples of what is unclear.

## Security

See [SECURITY.md](SECURITY.md) for vulnerability reporting and the credential-handling practices every example follows, and [Configuration and Hardening](docs/configuration-and-hardening.md) for the server-side posture.

## Safety and legal information

The REST API writes values and forces points on a live building management system. Read [Safety and legal information](SAFETY-AND-LEGAL.md) before you connect an application to an operational system.

## License

Copyright &copy; 2026 Schneider Electric. All rights reserved.

The examples and documentation in this starter pack are released under the [MIT License](LICENSE), so you are free to use, copy, and modify them in your own projects, including commercial ones.

The MIT License applies solely to the materials contained in this repository, being the documentation, the examples, the Postman collection, and the demo database. It does not apply to, and grants no rights in or to, EcoStruxure&trade; Foresight Operation, its REST API, or any other Schneider Electric software, service, or documentation obtained outside this repository. Use of the API and related developer tools is governed by the [Schneider Electric API & Developer Terms of Use](TERMS-OF-USE.md), and production use of EcoStruxure&trade; Foresight Operation requires a license that includes the REST API, or another agreement, granted by Schneider Electric or its authorized distributor. Applications built from the examples may be used in production under that license or agreement.
