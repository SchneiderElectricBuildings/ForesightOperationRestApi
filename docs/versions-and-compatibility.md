# Versions and Compatibility

The REST API shipped as a supported interface in EcoStruxure Foresight Operation 8.0. Before that, a
preview of the same interface, called the Web API, answered on EBO 7.x. This page lists the versions
and the changes a client needs to know when it moves between them.

## Version history

Table – Interface by product version

| Product | Interface | Specification | Base path |
| --- | --- | --- | --- |
| Foresight Operation 8.0, build 8.0.1.20 and later | REST API | 1.113 | `/restapi/v1` |
| Foresight Operation 8.0, build 8.0.8060.1 | REST API | 1.112 | `/restapi/v1` |
| EBO 7.1.2 | Web API preview | 0.108 | `/webapi/v1` |
| EBO 7.1.1 | Web API preview | 0.107 | `/webapi/v1` |
| EBO 7.0.3 | Web API preview | 0.104 | `/webapi/v1` |

The guides, the examples and the Postman collection in this repository were validated against
Foresight Operation build 8.0.1.110 with specification 1.113.

The preview on EBO 7.x is not a supported integration target. Build for Foresight Operation 8.0 and
the REST API.

## Moving a client from the Web API preview

If you built a client against the EBO 7.1 Web API preview, these are the changes to make. The
operations themselves are unchanged, so the move is mostly about the path, the configuration object,
and the specification.

Table – Changes from the Web API preview to the REST API

| Area | Web API preview (EBO 7.1) | REST API (Foresight Operation 8.0) |
| --- | --- | --- |
| Base path | `/webapi/v1` | `/restapi/v1`. The earlier path is no longer served |
| Configuration object | WebApi Server Configuration | REST API Server Configuration, a new object type |
| Specification file | Served while the interface was enabled | Retrieved only inside the access window, with the Grant specification access command, from build 8.0.1.20 |
| Configuration writes | Not applicable | Refused through the API, out of band only |
| License | Not applicable | A Foresight Operation license in the Advanced or Advanced Plus tier |

The 15 operations of the preview are present in the REST API with the same requests and responses, so
a client that moves to the new base path keeps working. The REST API adds the subscription operations.

## What the REST API adds over the preview

- **Subscriptions.** Receive value changes by long poll instead of polling. See [Subscriptions](subscriptions.md).
- **Specification access control.** The endpoint list is served only inside a short window. See
  [Retrieving the API Specification](retrieving-the-api-specification.md).

## Where the REST API is available

The REST API Server Configuration object exists on the Enterprise Server, Enterprise Central, and
Automation Server types. A client built for one server type works against another, within the
permissions of its account and the objects that server hosts.

## Checking the version your server implements

Download the specification from your own server and read the `info.version` field. See
[Retrieving the API Specification](retrieving-the-api-specification.md). The
[Explore Operations](../examples/explore-operations-python/) example prints it for you.

## Next steps

- [Objects, Values, and Writes](objects-values-and-writes.md)
- [Retrieving the API Specification](retrieving-the-api-specification.md)
- [Configuration and Hardening](configuration-and-hardening.md)
