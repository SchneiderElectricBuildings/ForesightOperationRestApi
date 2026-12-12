# Objects, Values, and Writes

The REST API presents the server as a tree of typed objects. This page covers how to address them,
how to read and write their values, and the write behavior that most surprises a new client.

> [!WARNING]
> A write changes the live system exactly as the same change in WorkStation does. Read the safety
> messages in [Safety and legal information](../SAFETY-AND-LEGAL.md) before you write to an
> operational system.

## Addressing an object, by path or by id

Every object has a stable id and a human-readable path. You can address it either way.

- **By path**, with a query parameter, URL encoded:
  `GET /objects?path=%2FServer%201%2FSystem`
- **By id**, in the URL:
  `GET /objects/<id>`

The path operations are `GET /objects?path=`, `GET /objects/children?path=`,
`GET /objects/properties?path=`, and `GET /objects/values?path=`. The id operations are
`GET /objects/{id}`, `GET /objects/{id}/children`, `GET /objects/{id}/properties`,
`GET /objects/{id}/values`, and `PATCH /objects/{id}`.

> [!NOTE]
> The id form of `PATCH` is the only way to write. There is no `PATCH ...?path=`. Read the object by
> path first, take its id from the response, then write by id.

Paths are case sensitive, the server name included. A path whose first segment does not match the
server name exactly, such as `/server 1`, returns error 327681, "Offline", which is the server telling
you it could not resolve the root of the path rather than that it is down. A later segment in the
wrong case returns 262148, "Object does not exist". See
[Error Reference](error-reference.md).

## Reading values

```bash
GET /objects/values?path=<encoded path>&properties=Value,DESCR
```

```json
{"object": {"path": "/Server 1/Site/AHU1/SupplyTemp", "name": "SupplyTemp", "id": "<id>",
  "type": "server.point.AV", "resourceType": "object", "isContainer": false,
  "values": [{"name": "Value", "datatype": "Double", "unit": "degC", "value": "21.4"},
             {"name": "DESCR", "datatype": "String", "value": "Supply air temperature"}]}}
```

- Every value is a **JSON string**, even a number or a boolean. Convert it using the `datatype`
  field beside it (`Double`, `Integer`, `Int64`, `Boolean`, `String`, `Timestamp`, `ForeignAddress`).
- Without `properties`, the server returns the object's default property, which is `Value` for a
  point.
- A forced value carries `"isForced": true`. See [Force and Unforce](force-and-unforce.md).
- A property that cannot be read returns an inline error for that item, for example 65542, "Object
  property does not exist", for an unknown name. The other items in the same read still return their
  values.

List the properties of an object with `GET /objects/{id}/properties`. Each entry carries
`isReadOnly`. It does not show whether a program or a binding drives the value right now. A write to such a value is refused with 262147, "Read only property",
although `isReadOnly` reads false, so handle that error on every write.

## Writing values

```bash
PATCH /objects/<id>
Content-Type: application/json

{"properties":[{"name":"Value","value":"22"}]}
```

```json
{"object": {"propertyErrors": []}}
```

An empty `propertyErrors` means every property was written. The value is always a JSON string. A
value sent as a JSON number, such as `"value": 22`, is refused with 65567 "Invalid Value". The write is
recorded in the event log as a *Property changed* event with the value before and after.

### A PATCH is all or nothing

This is the behavior to design around. If any property in a PATCH request fails for any reason, the
**entire request is rolled back** and nothing is written.

- The property that actually failed returns its specific error, for example 65536 "Invalid data" for
  a value of the wrong type, or 65580 "The object property does not exist" for an unknown property
  name. A write to a value that a program or a binding drives is refused with 262147 "Read only
  property".
- Every other property in the same request returns error **458758, "Not processed"**, and its value
  is not written.
- Order does not matter. A valid property listed first is still rolled back when a later property
  fails.

Table – A PATCH with one invalid property writes nothing

| Request | Result | Written |
| --- | --- | --- |
| `[Value=22, DESCR="ok"]`, both valid | `propertyErrors: []` | Both |
| `[Value="abc", DESCR="ok"]`, Value invalid | `Value=65536`, `DESCR=458758` | Neither |
| `[Value=22, Unknown=1]`, Unknown does not exist | `Unknown=65580`, `Value=458758` | Neither |

So a client that batches several writes into one request gets a clean atomic write, which is useful,
but it must read the per-property errors and must not assume a valid property succeeded because it was
valid. When you need properties to succeed or fail independently, send them in separate PATCH
requests.

An empty `properties` array is accepted and writes nothing. An empty request body is refused with
458849 "Failed parse parameters".

## Collections

A collection is a saved query over the tree. List them with `GET /collections`, read one with
`GET /collections/{id}`, and read the values of its members with `GET /collections/{id}/values`. The
values call takes the same `types` and `properties` filters as a subscription, so you can read, for
example, the `Value` of every `server.point.AV` in a folder in one request.

```bash
GET /collections/<id>/values?types=server.point.AV&properties=Value
```

## Data types you will meet

Table – Common value data types

| `datatype` | Example value (as a string) | Convert to |
| --- | --- | --- |
| `Double` | `"21.4"` | a floating-point number |
| `Integer`, `Int64` | `"-1"` | an integer |
| `Boolean` | `"1"` or `"0"` | a boolean |
| `String` | `"Supply air temperature"` | text, as is |
| `Timestamp` | `"2026-11-23T16:15:52Z"` | a UTC instant |
| `ForeignAddress` | `"AI-12"` | text, as is |

When you write, send the value in the same string form. A `Double` is `"22"` or `"22.5"`, a
`Boolean` is `"1"` or `"0"`.

## Next steps

- [Force and Unforce](force-and-unforce.md)
- [Trend Logs and Event Log](trend-logs-and-event-log.md)
- The [Read and Write](../examples/read-write-python/) example, which reads, writes, restores, and shows the atomic PATCH
