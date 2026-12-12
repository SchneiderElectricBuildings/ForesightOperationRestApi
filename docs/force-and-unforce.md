# Force and Unforce

A client can override a value, override it until a given time, and release it again. Forcing from the
REST API is recorded in the event log as *Force value* and *Unforce value* events.

> [!WARNING]
> A forced value has real-world effect. Forcing a point overrides the control logic until you release
> it. Treat a force from software with the same care you would in WorkStation, and make sure your
> client releases what it forces. Read the safety messages in
> [Safety and legal information](../SAFETY-AND-LEGAL.md) before you force a point on an operational system.

## Force a value

Add `forceState` set to `force` to a normal write:

```bash
PATCH /objects/<id>
Content-Type: application/json

{"properties":[{"name":"Value","value":"30","forceState":"force"}]}
```

```json
{"object": {"propertyErrors": []}}
```

A read then shows the forced value with a flag:

```json
{"values": [{"name": "Value", "datatype": "Double", "unit": "degC", "value": "30", "isForced": true}]}
```

The force is recorded in the event log as a *Force value* event, carrying the property, the value
before, and the forced value.

## Force until a time

Add `forceUntil`, a UTC timestamp in the future, to release the force automatically at that time:

```bash
PATCH /objects/<id>
Content-Type: application/json

{"properties":[{"name":"Value","value":"30","forceState":"force","forceUntil":"2026-11-23T18:15:52Z"}]}
```

At the given time the server releases the force on its own, the value returns to its normal source,
and an *Unforce value* event is written. A subscription on the value delivers the change when it
happens.

## Release a value

Set `forceState` to `unforce` and send no value:

```bash
PATCH /objects/<id>
Content-Type: application/json

{"properties":[{"name":"Value","forceState":"unforce"}]}
```

The value returns to its normal source and an *Unforce value* event is written. Unforcing a value
that is not forced is accepted and simply writes an *Unforce value* event.

## The rules, exactly

The field is **case sensitive** and the valid states are `force` and `unforce` only.

Table – Force request rules

| Request | Result |
| --- | --- |
| `value` plus `forceState: force` | Forces the value |
| `value` plus `forceState: force` plus a future `forceUntil` | Forces until that time, then releases |
| `forceState: unforce`, no value | Releases the force |
| `forceState: force` with no value | Refused, 65543 "Missing property" |
| `forceState: unforce` with a value | Refused, 589847 "Illegal attribute usage" |
| `forceUntil` with no `forceState` | Refused, 589847 "Illegal attribute usage" |
| `forceUntil` in the past, or not a valid time | Refused, 65565 "Invalid Time parameter" |
| `forceState` with any value other than `force` or `unforce` | Refused, 65536 "Invalid data" |

A force on a property that cannot be forced is ignored and the request is applied as a plain write.

A point whose value refuses a plain write can still be forced. A measured input such as a temperature
sensor answers a write with 262147 "Read only property", yet accepts a force, shows the forced value
with `isForced` true, and returns to the live measurement when it is released. Forcing an input is
how an operator substitutes a value for a failed sensor, and the control logic that reads the input
then acts on the forced value until it is released.

## Writing while forced

A plain write to a forced value is accepted but does not change the displayed value, which stays at
the forced value. The written value takes effect only after you unforce. To change a forced value,
force it again with the new value.

The write returns no error and no warning, so it is easy to miss. In this sequence, the value that
comes back after the release is the hidden write, not the value from before the force.

Table – A write hidden under a force

| Step | Request | Value read |
| --- | --- | --- |
| 1 | The value is 75 | 75 |
| 2 | Force 100 | 100, forced |
| 3 | Plain write 60, accepted with no error | 100, forced |
| 4 | Unforce | 60 |

Read `isForced` before a plain write when the result matters, and read the value back after any
unforce.

## More than one client

A force belongs to the value, not to the session or the user that made it. Any client whose account
has the permission can see it, replace it, or release it.

- A second client reads the first client's force with `isForced` true.
- A second client that forces the same value replaces the first force with its own value.
- A second client that unforces the value releases the first client's force.

A client that needs a value to stay forced cannot assume it still is. Subscribe to the value, or read
`isForced` again before acting on it.

## Permissions

A force needs permission to force the value. An account without that permission is refused with
error 196608, "Authorization error", and nothing is forced.

## Releasing what you force

Because a force persists until it is released, a robust client:

- Records every force it makes, so it can release them on shutdown.
- Prefers `forceUntil` for a time-bounded override, so the server releases it even if the client
  stops.
- Treats a failure to release as an operational event worth surfacing, not a silent condition.

## Next steps

- [Subscriptions](subscriptions.md), to observe a timed force releasing itself
- [Objects, Values, and Writes](objects-values-and-writes.md)
- The [Force and Unforce](../examples/force-unforce-python/) example, which forces, times a force, and restores
