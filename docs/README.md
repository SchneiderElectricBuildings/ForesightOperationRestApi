# Documentation Summary

Use this page as a fast map before you open the full guides. It says what each guide covers, when to
read it, and where to go next.

## Recommended reading order

1. [Getting Started](getting-started.md)
2. [Authentication and Sessions](authentication-and-sessions.md)
3. [Objects, Values, and Writes](objects-values-and-writes.md)
4. The guide for the capability you need, being [Force and Unforce](force-and-unforce.md), [Subscriptions](subscriptions.md), or [Trend Logs and Event Log](trend-logs-and-event-log.md)
5. [Troubleshooting](troubleshooting.md) when a result is unexpected

## Guide-by-guide overview

Table – What each guide gives you

| Guide | What you will find | Best time to read |
| --- | --- | --- |
| [Getting Started](getting-started.md) | Your first authenticated request with curl, in about ten minutes | First |
| [Authentication and Sessions](authentication-and-sessions.md) | Basic logon, the `CSPCID` cookie, session timeout, and re-authentication | Before you write a client |
| [Objects, Values, and Writes](objects-values-and-writes.md) | Addressing by path or id, reading and writing values, data types, and the all-or-nothing PATCH | When your client reads or writes data |
| [Force and Unforce](force-and-unforce.md) | Forcing a value, forcing it until a time, releasing it, permissions, and the audit trail | When your client overrides values |
| [Subscriptions](subscriptions.md) | Creating a subscription and receiving value changes by long poll instead of polling | When you need near-real-time values |
| [Trend Logs and Event Log](trend-logs-and-event-log.md) | Reading history and events by time range, with paging | When your client reads history |
| [Retrieving the API Specification](retrieving-the-api-specification.md) | Opening the access window and downloading the specification from your server | When you need the full endpoint list |
| [Using the Postman Collection](using-the-postman-collection.md) | Importing the collection, its variables, the demo tour, and the visualizations | When you want to explore the API interactively |
| [Visualizer Gallery](visualizer-gallery.md) | An image of every demo visualization, and animations of the key ones | When you want to see what the demo shows before you run it |
| [Configuration and Hardening](configuration-and-hardening.md) | The server-side posture, the control-plane rule, licensing, TLS, and session handling | Before a deployment goes to production |
| [Hardening Checklist](hardening-checklist.md) | A one-page operator checklist, mapped to the Schneider Electric security framing | When you commission or audit a server |
| [Error Reference](error-reference.md) | The error shapes and the numeric ids the API returns | When you handle errors in code |
| [Versions and Compatibility](versions-and-compatibility.md) | The specification history and the move from the EBO 7.1 Web API preview | When you support more than one server version |
| [Troubleshooting](troubleshooting.md) | Common failure patterns and quick checks | When a request succeeds but the output is wrong or empty |

## Start from your goal

Table – Fast path by task

| If you need to... | Start here | Then continue with |
| --- | --- | --- |
| Make a first authenticated call | [Getting Started](getting-started.md) | [Authentication and Sessions](authentication-and-sessions.md) |
| Read and write point values | [Objects, Values, and Writes](objects-values-and-writes.md) | The [Read and Write](../examples/read-write-python/) example |
| Override a value from software | [Force and Unforce](force-and-unforce.md) | The [Force and Unforce](../examples/force-unforce-python/) example |
| Stop polling for changes | [Subscriptions](subscriptions.md) | The [Subscriptions](../examples/subscriptions-python/) example |
| Get the full list of endpoints | [Retrieving the API Specification](retrieving-the-api-specification.md) | The [Explore Operations](../examples/explore-operations-python/) example |
| Move a client off the EBO 7.1 preview | [Versions and Compatibility](versions-and-compatibility.md) | [Objects, Values, and Writes](objects-values-and-writes.md) |
| Commission or audit a server | [Configuration and Hardening](configuration-and-hardening.md) | [Hardening Checklist](hardening-checklist.md) |

## References and examples

Table – Supporting material by purpose

| Need | Go to |
| --- | --- |
| Runnable examples in Python, Node.js, and .NET | [Examples Overview](../examples/README.md) |
| A Postman collection with visualizations | [Postman folder](../postman/README.md) |
| A small, generic demo database to run the examples against | [Demo Database](../demo/README.md) |
| The repository security posture and credential practices | [Repository Security](../SECURITY.md) |
| The safety messages and legal information for writes and forces | [Safety and Legal Information](../SAFETY-AND-LEGAL.md) |
| The specification served by your own server | [Retrieving the API Specification](retrieving-the-api-specification.md) |
