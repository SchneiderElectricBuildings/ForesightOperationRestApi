# Troubleshooting

Common failure patterns, with the quick check for each. When a request fails outright, start with
[Error Reference](error-reference.md). This page covers the cases where a request succeeds but the
result is wrong, empty, or surprising.

## The connection

Table – Transport and logon

| Symptom | Likely cause | Check |
| --- | --- | --- |
| Connection refused, or an HTML page comes back | Wrong host or port, or a WebStation address instead of `/restapi/v1` | Use the server's HTTPS port and the `/restapi/v1` base path |
| `400 Bad Request` with an empty body on every request | The request is on the HTTP port, or the interface is disabled | Use `https://`. Confirm **REST API Server Interface** is enabled on the configuration object |
| Certificate error from your client | The server uses a self-signed certificate | Trust that server's certificate in your client. Use the examples' `--insecure` option for a first test only |
| `401` on the first call | Wrong credentials, or the account is disabled | Confirm the user name and password, and that the account is enabled on the server |
| `404` with an empty body on logon, then `401` on every request | The account is in a group that requires multi-factor authentication, which the REST API cannot present | Use an account outside any group that requires multi-factor authentication |

## The session

Table – Session problems

| Symptom | Likely cause | Check |
| --- | --- | --- |
| `401` after a period of inactivity | The session timed out, after about three minutes idle | Re-authenticate and continue with the new cookie |
| `401` even though the session was active moments ago | A stale cookie value was sent | Always send the newest `CSPCID` value the server returned |
| A subscription returns `65544` "Invalid subscription" | The subscription belongs to another session, or its session ended after 180 seconds without a request | Poll at least every 2 minutes, keep one cookie jar for the subscription, and create it again after a new logon |

## Empty or wrong results

Table – Data problems

| Symptom | Likely cause | Check |
| --- | --- | --- |
| A read returns `196608` "Authorization error" | The account cannot see the object | Give the account permission to the branch, or use an account that has it |
| A path returns `262148` "Object does not exist" | A case mismatch below the server name | Child paths are case sensitive. Copy the exact path from a `children` listing |
| A path returns `327681` "Offline" | The first path segment is not the server name | Start the path with the server name, for example `/Server 1` |
| A value looks like text when you expected a number | Every value is a JSON string | Convert it using the `datatype` field beside the value |
| A write returned `458758` "Not processed" on a property that looked valid | Another property in the same PATCH failed, so the whole request rolled back | Read every `propertyErrors` entry. Send independent writes in separate requests |
| A forced value does not change when you write it | A plain write to a forced value does not take effect until you unforce | Unforce first, or force again with the new value |

## The specification

Table – Specification retrieval

| Symptom | Likely cause | Check |
| --- | --- | --- |
| `/restapi/yaml` returns `403` with an empty body | The access window is closed | Ask an administrator to run Grant specification access, then download within the window |
| The window closed before you downloaded the file | The window is short, about 3 minutes | Have the download ready, then ask for the window, then run the download at once |

## License and alarms

Table – Licensing

| Symptom | Likely cause | Check |
| --- | --- | --- |
| The server shows a "Licensing violation" alarm | The REST API feature is not licensed on the server | Add a Foresight Operation license in the Advanced or Advanced Plus tier |

## When to involve the administrator

The REST API depends on configuration only the server administrator can see, being the interface
state, the account permissions, the license, and the specification access window. When a request
behaves in a way the account and the data cannot explain, gather the request you made, the full
response including the status and the body, and the time, and ask the administrator to check the
server side. See [Configuration and Hardening](configuration-and-hardening.md) for what they will
look at.

## Next steps

- [Error Reference](error-reference.md)
- [Authentication and Sessions](authentication-and-sessions.md)
- [Configuration and Hardening](configuration-and-hardening.md)
