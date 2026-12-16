# Security: Postman Collection

This folder ships a Postman Collection Format v2.1 file and two environment files. The collection
logs on to a Foresight Operation server with HTTPS Basic authentication, then sends every later
request over HTTPS with the session cookie the server returns. The requests that write or force a
value are sent only where the environment sets `writesAllowed` to `true`, which only the TEST
environment does.

## Credential Management

- Each environment references its credentials as Postman Vault secrets, for example
  `{{vault:FORESIGHT_TEST_PASSWORD}}`. No committed file contains a credential.
- The session cookie is kept in a collection variable while the session lives, and is never shown in
  the visualizer or written to the console.
- Do not export the collection or an environment after sending requests, because they then hold a
  session cookie. Export the files from this folder instead.
- Postman Vault references are resolved by the Postman app only. For a headless run, pass the
  credentials as run-time environment variables and never write them into a file.
- Use an account with the least rights the requests need, and in no group that requires multi-factor
  authentication.

## Network Security

The collection connects only to the server in `serverUrl`, over HTTPS. Never send Basic credentials
over HTTP. Certificate validation should remain enabled. For a server with a self-signed certificate,
add its certificate authority under **Settings > Certificates** rather than turning validation off.

## Data Handling

The visualizations are drawn in the Postman response pane from the response alone. They load
nothing from the internet, and every text from the server is escaped before it is drawn. The
collection does not write responses to disk.

## Writes

Forcing a value has real-world effect. The writes act on the demo point that Demo 0 stores in
`demo_point_id`, then restore and release it. Point the demo variables at a demo or test point, never
a live control point, and use the PROD environment against a server that runs a building, so no write
is sent.

See [SECURITY.md](../SECURITY.md) at the repository root for vulnerability reporting.
