# Subscriptions

A subscription lets a client receive value changes by a long poll, instead of reading every value
again on a timer. The client asks for the values it wants once, then asks for changes only.

## Create a subscription

```bash
POST /subscriptions
Content-Type: application/json

{"subscriptions":[{"objectProperty":{"id":"<object id>","name":"Value"}}]}
```

```json
{"subscriptions": {"subscriptionId": 1540035170,
  "items": [{"objectPropertyItem": {"propertyPath": "/Server 1/.../Value", "name": "Value",
    "id": "<object id>", "subscriptionPropertyId": 1}}]}}
```

The response carries a `subscriptionId` for the whole subscription and a `subscriptionPropertyId` for
each value in it. Keep both.

A subscription can cover single properties, listed under `objectProperty`, or the members of a
collection, under `collection`, filtered by object type and property name:

```json
{"subscriptions":[{"collection":{"id":"<collection id>",
  "types":[{"type":"server.point.AV"}],
  "properties":[{"name":"Value"}]}}]}
```

A single request can carry many items. If one item is for an object the account cannot see, that item
alone returns error 196608, "Authorization error", and the rest of the subscription is created.

An item the server refuses comes back under `subscriptionErrors` in the create response, and it is
never delivered. An object id that does not exist is refused this way with 65562, "Invalid ID":

```json
{"subscriptions": {"subscriptionErrors": [{"id": "<object id>", "name": "Value", "path": "/",
  "error": {"message": "Invalid ID", "info": "", "id": 65562}}]}}
```

> [!WARNING]
> A property name that does not exist is **accepted** without an error, and nothing is ever delivered
> for it. The first poll normally returns the current value of every item, so an item missing from the
> first poll is the sign of a misspelled property name.

## Poll for changes

```bash
GET /subscriptions/<subscriptionId>
```

- The **first** poll returns the current value of every item at once.
- Each **later** poll waits up to **10 seconds** for a change. It returns as soon as any value
  changes, with only the changed items. If nothing changes within 10 seconds it returns an empty
  `items` array.
- Repeat the poll in a loop. Because the server holds each poll for up to 10 seconds, a tight loop
  does not hammer the server.

```json
{"subscriptions": {"subscriptionId": 1540035170,
  "items": [{"subscriptionPropertyId": "1", "propertyPath": "/Server 1/.../Value",
    "propertyValue": {"name": "Value", "datatype": "Double", "unit": "degC", "value": "22.3"}}]}}
```

A subscription delivers the value only. The `isForced`, `isOffline`, `isInvalid` and `isNull` flags of a
plain read are not delivered, so a forced value arrives as an ordinary value. When a force is
released, the subscription delivers the value returning to its normal source. Read the value when the
flags matter.

## Add to or remove from a subscription

- Add more items with `PATCH /subscriptions`, carrying the `subscriptionId` and the new items.
- List your subscriptions with `GET /subscriptions`.
- Remove the whole subscription with `DELETE /subscriptions/<subscriptionId>`.
- Remove single items with
  `DELETE /subscriptions/<subscriptionId>?subscriptionPropertyIds=<comma-separated ids>`.

## The lifetime rules

> [!IMPORTANT]
> A subscription belongs to the **cookie session** that created it, not to the user account. Another
> session, even for the same user, cannot poll or delete it and gets 65544, "Invalid subscription".
> Keep one cookie jar for the life of the subscription.

> [!IMPORTANT]
> The session ends after **180 seconds** without a request, and its subscriptions end with it. The
> specification also removes a subscription after 5 minutes without a poll, but the session ends
> first, so the limit that applies is 180 seconds. Poll at least every 2 minutes to keep a margin.

Because each poll waits up to 10 seconds, a client that polls in a loop keeps both the subscription
and the session alive by the traffic itself.

## A pattern that works

1. Log on and keep the cookie jar.
2. Create the subscription and keep the `subscriptionId`.
3. Check the create response for `subscriptionErrors`, and the first poll for an item missing from it.
4. Poll in a loop, process any changed items, and repeat. Never let more than 2 minutes pass between
   polls.
5. On shutdown, delete the subscription.
6. On a 65544, create the subscription again. On a 401 the session has ended and its subscriptions
   with it, so log on again and create the subscription again.

## Next steps

- [Force and Unforce](force-and-unforce.md), whose changes a subscription will deliver
- [Authentication and Sessions](authentication-and-sessions.md), for the session a subscription belongs to
- The [Subscriptions](../examples/subscriptions-python/) example, which creates, polls, and deletes a subscription
