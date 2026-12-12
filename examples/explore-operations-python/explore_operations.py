"""Download the REST API specification and list the operations it declares.

The specification is served only while an administrator has opened the access window
with the Grant specification access command in WorkStation. This script logs on,
downloads the YAML from /restapi/yaml, saves it, and prints the operations it finds.
It uses a light line-based scan of the OpenAPI 'paths' section, so it needs no YAML
library. For full parsing, open the saved file in an OpenAPI tool.

Usage:
    python explore_operations.py
    python explore_operations.py --save restapi.yaml
    python explore_operations.py --insecure
"""

from __future__ import annotations

import argparse
import base64
import http.cookiejar
import os
import re
import ssl
import sys
import urllib.error
import urllib.request
from pathlib import Path

BASE_URL_ENV = "FORESIGHT_REST_BASE_URL"
USER_ENV = "FORESIGHT_REST_USER"
PASSWORD_ENV = "FORESIGHT_REST_PASSWORD"
HTTP_METHODS = {"get", "post", "put", "patch", "delete", "head", "options"}


def value_from_dotenv(name: str) -> str | None:
    for candidate in (Path(__file__).with_name(".env"), Path.cwd() / ".env"):
        try:
            with candidate.open(encoding="utf-8") as handle:
                for raw in handle:
                    line = raw.strip()
                    if not line or line.startswith("#") or "=" not in line:
                        continue
                    key, val = line.split("=", 1)
                    if key.strip() != name:
                        continue
                    val = val.strip()
                    if val[:1] in ("'", '"') and val[-1:] == val[:1]:
                        val = val[1:-1]
                    return val or None
        except OSError:
            continue
    return None


def setting(name: str) -> str | None:
    return os.environ.get(name) or value_from_dotenv(name)


def build_opener(insecure: bool) -> urllib.request.OpenerDirector:
    context = ssl.create_default_context()
    if insecure:
        context.check_hostname = False
        context.verify_mode = ssl.CERT_NONE
    jar = http.cookiejar.CookieJar()
    return urllib.request.build_opener(
        urllib.request.HTTPCookieProcessor(jar),
        urllib.request.HTTPSHandler(context=context),
    )


def fetch_text(opener, url: str, auth: str, timeout: int) -> tuple[int, str]:
    request = urllib.request.Request(url, method="GET")
    request.add_header("Authorization", auth)
    with opener.open(request, timeout=timeout) as response:
        return response.status, response.read().decode("utf-8", errors="replace")


def list_operations(yaml_text: str) -> list[tuple[str, str]]:
    """Return (METHOD, path) pairs from the OpenAPI 'paths' block by indentation."""
    lines = yaml_text.splitlines()
    operations: list[tuple[str, str]] = []
    in_paths = False
    paths_indent = None
    current_path = None
    current_indent = None
    for raw in lines:
        if not raw.strip() or raw.lstrip().startswith("#"):
            continue
        indent = len(raw) - len(raw.lstrip())
        stripped = raw.strip()
        if not in_paths:
            if stripped.rstrip() == "paths:":
                in_paths = True
                paths_indent = indent
            continue
        # A new top-level section ends the paths block.
        if indent <= paths_indent and stripped.endswith(":") and ":" in stripped:
            key = stripped[:-1]
            if key and not key.startswith("/"):
                break
        key_match = re.match(r"^(/[^:]*):\s*$", stripped)
        if key_match and (current_indent is None or indent <= current_indent + 2):
            if indent == paths_indent + 2:
                current_path = key_match.group(1)
                current_indent = indent
                continue
        if current_path is not None and indent == current_indent + 2:
            method_match = re.match(r"^([a-z]+):\s*$", stripped)
            if method_match and method_match.group(1) in HTTP_METHODS:
                operations.append((method_match.group(1).upper(), current_path))
    return operations


def version_of(yaml_text: str) -> str | None:
    match = re.search(r"^\s*version:\s*['\"]?([0-9][0-9.]*)['\"]?\s*$",
                      yaml_text, re.MULTILINE)
    return match.group(1) if match else None


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--save", default="restapi.yaml",
                        help="where to save the downloaded specification (default: restapi.yaml)")
    parser.add_argument("--base-url", help=f"overrides {BASE_URL_ENV}")
    parser.add_argument("--insecure", action="store_true",
                        help="skip TLS certificate validation, lab first test only")
    parser.add_argument("--timeout", type=int, default=30)
    args = parser.parse_args(argv)

    base_url = args.base_url or setting(BASE_URL_ENV)
    user = setting(USER_ENV)
    password = setting(PASSWORD_ENV)
    missing = [n for n, v in ((BASE_URL_ENV, base_url), (USER_ENV, user),
                              (PASSWORD_ENV, password)) if not v]
    if missing:
        print("set these in your environment or a .env file: " + ", ".join(missing),
              file=sys.stderr)
        return 2

    auth = "Basic " + base64.b64encode(f"{user}:{password}".encode()).decode()
    opener = build_opener(args.insecure)
    url = base_url.rstrip("/") + "/restapi/yaml"

    try:
        status, body = fetch_text(opener, url, auth, args.timeout)
    except urllib.error.HTTPError as exc:
        if exc.code == 403:
            print("HTTP 403: the specification access window is closed.\n"
                  "Ask an administrator to run Grant specification access on the REST API\n"
                  "Server Configuration object in WorkStation, then run this again within 3 minutes.",
                  file=sys.stderr)
        elif exc.code == 401:
            print("HTTP 401: credentials rejected. Check the user and password.", file=sys.stderr)
        else:
            print(f"HTTP {exc.code}: {exc.reason}", file=sys.stderr)
        return 1
    except urllib.error.URLError as exc:
        print(f"network error: {exc.reason}", file=sys.stderr)
        return 1

    if status != 200 or not body.strip():
        print(f"unexpected response: HTTP {status}, empty or non-YAML body", file=sys.stderr)
        return 1

    Path(args.save).write_text(body, encoding="utf-8")
    version = version_of(body)
    # /any_resource is a placeholder the specification lists first, not an operation of the server.
    operations = [op for op in list_operations(body) if op[1] != "/any_resource"]

    print(f"specification version: {version or 'unknown'}")
    print(f"saved to: {args.save}")
    print(f"operations: {len(operations)}")
    for method, path in operations:
        print(f"  {method:7} {path}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
