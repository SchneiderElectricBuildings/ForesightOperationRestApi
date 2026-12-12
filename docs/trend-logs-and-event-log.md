# Trend Logs and Event Log

The REST API reads recorded history, both trend log values and system and user events, by time range,
with the same paging model for each.

## Trend logs

List the trend logs on the server with `GET /trendlogs`, then read one by id over a time range:

```bash
GET /trendlogs/<trend log id>?fromTime=2026-11-20T00:00:00Z&toTime=2026-11-21T00:00:00Z
```

```json
{"trendlog": {"path": "/Server 1/Site/AHU1/SupplyTemp Log", "name": "SupplyTemp Log", "id": "<id>",
  "type": "trend.TLogChangeOfValue", "datatype": "Double", "unit": "degC",
  "records": [{"seqNr": 1476, "value": "21.4", "timestamp": "2026-11-20T04:33:23Z"}],
  "responseStatus": {"morePages": false, "fromTime": "...", "toTime": "...", "pageRef": "<token>"}}}
```

- Times are UTC, in ISO 8601.
- Each record carries a sequence number, a value as a string, and a timestamp. Convert the value with
  the `datatype` on the trend log.

## The event log

```bash
GET /eventlog?types=alarm,user&fromTime=2026-11-20T00:00:00Z
```

- `types` filters by `alarm`, `system`, and `user`, comma separated.
- `fromTime` and `toTime` bound the range, in UTC.
- Each event carries a `type`, a `message`, a `timestamp`, and a `source` object path. A user value
  change also carries `property`, `valueBefore`, and `valueAfter`. A *Force value* event carries the
  forced value.
- To see which account caused an event, use the Events pane in WorkStation.

```json
{"eventlog": {"responseStatus": {"morePages": false, "fromTime": "...", "toTime": "...", "pageRef": "<token>"},
  "events": [
    {"type": "user", "message": "Property changed", "timestamp": "2026-11-23T16:16:24Z",
     "source": "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature", "property": "Value", "valueBefore": "22", "valueAfter": "21"},
    {"type": "alarm", "message": "Alarm state changed", "timestamp": "...",
     "source": "/Server 1/REST API Examples/AHU-1/Alarms/High Supply Air Temperature", "alarmState": "Alarm"}]}}
```

> [!IMPORTANT]
> Scope a REST API account to the data it needs. See
> [Configuration and Hardening](configuration-and-hardening.md).

## Paging, the same for both

Both endpoints return at most **5000 records** per page. When `responseStatus.morePages` is true,
repeat the request with the `pageRef` token from the response to get the next page, until `morePages`
is false:

```bash
GET /trendlogs/<id>?pageRef=<responseStatus.pageRef>
GET /eventlog?pageRef=<responseStatus.pageRef>
```

A robust client follows `pageRef` in a loop and stops when `morePages` is false, rather than assuming
a single page holds everything.

## Reading a window efficiently

- Ask for the smallest time range you need. A wide range over a fast-changing point can be many
  pages.
- Trend log records come **newest first**, and the next page holds older records. For a backfill, read the
  range, follow `pageRef` until `morePages` is false, persist the newest timestamp you saw, and start
  the next run's `fromTime` there.
- For a live feed of changes, prefer a [subscription](subscriptions.md) over polling a trend log.

## Next steps

- [Subscriptions](subscriptions.md), for live changes rather than history
- [Objects, Values, and Writes](objects-values-and-writes.md)
- [Error Reference](error-reference.md)
