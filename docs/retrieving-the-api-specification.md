# Retrieving the API Specification

The REST API has a full OpenAPI specification that lists every operation, parameter, and response
shape. For security, the specification is not served during normal operation, and it is not published
in this repository. You download it from your own server inside a short access window that an
administrator opens.

## Why it works this way

Serving the full endpoint list to any client all the time exposes more of the attack surface than an
integration needs. Access to the specification is therefore separate from enabling the REST API. The
interface can be enabled and in use while the specification stays unavailable, and an administrator
opens a brief window only when a developer needs to read it.

## The procedure

### 1. Open the access window

An administrator, in Foresight WorkStation or WebStation:

1. Opens the **REST API Server Configuration** object, under System, EcoStruxure Web Services.
2. Runs the **Grant specification access** command on it (right-click, then Grant specification
   access).

The command sets the **API specification access window** property on the object to a time a few
minutes ahead. The property is read-only and is set only by this command. It cannot be edited
directly, and it cannot be opened through the REST API.

> [!IMPORTANT]
> The window is short, **3 minutes** from when the command runs. Download the
> specification promptly after the window is opened.

### 2. Download the specification

While the window is open, download the specification from `/restapi/yaml` with a logged-on session:

```bash
curl -sk -b cookies.txt -c cookies.txt "https://<server>/restapi/yaml" -o restapi.yaml
```

The server sends the file as an attachment named `restapi.yaml`. Save the body as it is.

The file is the OpenAPI specification the server implements, for example version 1.113. Save it
locally. Do not commit it to a shared repository.

### 3. After the window closes

Once the window passes, `/restapi/yaml` is refused again with HTTP 403 and an empty body. The access
window property keeps the past time it was set to, which a client can read to confirm the window is
closed.

## Behavior, exactly

Table – Specification retrieval

| Condition | Result |
| --- | --- |
| Window open, logged-on account | `200 OK`, the YAML specification |
| Window open, no credentials | `401 Unauthorized` |
| Window closed | `403 Forbidden`, empty body |
| Reading the access window property | A UTC timestamp, the time the window closes or last closed |

## Using the specification

Once you have the file, you can:

- Read it in any OpenAPI viewer to browse the operations and schemas.
- Generate a client from it with your preferred OpenAPI tool.
- Import it into Postman or a similar tool to explore the API interactively.

The [Explore Operations](../examples/explore-operations-python/) example downloads the specification
within the window and prints the list of operations, so you can confirm what your server offers.

## Next steps

- [Objects, Values, and Writes](objects-values-and-writes.md)
- [Configuration and Hardening](configuration-and-hardening.md), for the administrator's view of the control
- The [Explore Operations](../examples/explore-operations-python/) example
