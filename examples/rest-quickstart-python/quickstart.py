"""Log on to a Foresight Operation server and read the object tree root.

This is the smallest end-to-end check for a REST API client. It logs on with HTTP
Basic authentication over HTTPS, keeps the CSPCID session cookie, reads the server
object, and lists the children of the server.

Usage:
    python quickstart.py
    python quickstart.py --path "/Server 1"
    python quickstart.py --insecure        # trust a self-signed lab certificate, first test only
"""

from __future__ import annotations

import argparse
import base64
import http.cookiejar
import json
import os
import ssl
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

BASE_URL_ENV = "FORESIGHT_REST_BASE_URL"
USER_ENV = "FORESIGHT_REST_USER"
PASSWORD_ENV = "FORESIGHT_REST_PASSWORD"


def value_from_dotenv(name: str) -> str | None:
    """Return a variable from a local .env file, or None when absent."""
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
    """Read a setting from the environment first, then a local .env file."""
    return os.environ.get(name) or value_from_dotenv(name)


class ForesightSession:
    """A minimal REST API session: Basic logon, then the CSPCID cookie."""

    def __init__(self, base_url: str, user: str, password: str,
                 insecure: bool = False, timeout: int = 30) -> None:
        self.base = base_url.rstrip("/") + "/restapi/v1"
        self.timeout = timeout
        token = base64.b64encode(f"{user}:{password}".encode()).decode()
        self._auth = f"Basic {token}"
        context = ssl.create_default_context()
        if insecure:
            context.check_hostname = False
            context.verify_mode = ssl.CERT_NONE
        self._jar = http.cookiejar.CookieJar()
        self._opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self._jar),
            urllib.request.HTTPSHandler(context=context),
        )
        self._logged_on = False

    def _send(self, method: str, path: str, body: dict | None,
              with_auth: bool) -> tuple[int, object]:
        url = self.base + path
        data = json.dumps(body).encode() if body is not None else None
        request = urllib.request.Request(url, data=data, method=method)
        request.add_header("Accept", "application/json")
        if body is not None:
            request.add_header("Content-Type", "application/json")
        if with_auth:
            # Basic only on logon; later requests ride the CSPCID cookie.
            request.add_header("Authorization", self._auth)
        with self._opener.open(request, timeout=self.timeout) as response:
            raw = response.read().decode("utf-8", errors="replace")
            status = response.status
        try:
            payload = json.loads(raw) if raw else {}
        except json.JSONDecodeError:
            payload = {"raw": raw}
        return status, payload

    def logon(self) -> None:
        """Authenticate and capture the session cookie by reading the root object."""
        status, _ = self._send("GET", "/objects", None, with_auth=True)
        if status != 200:
            raise RuntimeError(f"logon returned HTTP {status}")
        self._logged_on = True

    def get(self, path: str) -> object:
        status, payload = self._send("GET", path, None, with_auth=not self._logged_on)
        if status != 200:
            raise RuntimeError(f"GET {path} returned HTTP {status}")
        return payload


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--path", default="/Server 1",
                        help="object path to list the children of (default: /Server 1)")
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

    session = ForesightSession(base_url, user, password,
                               insecure=args.insecure, timeout=args.timeout)

    try:
        session.logon()
        root = session.get("/objects")
        obj = root.get("object", {})
        print(f"logged on. server object: {obj.get('name')} ({obj.get('type')})")

        encoded = urllib.parse.quote(args.path, safe="")
        listing = session.get(f"/objects/children?path={encoded}")
        # The server reports an unknown or forbidden path inside an HTTP 200 body.
        failure = listing.get("object", {}).get("error")
        if failure:
            print(f"{args.path}: {failure.get('message')} (id {failure.get('id')})", file=sys.stderr)
            return 1
        children = listing.get("object", {}).get("children", [])
        print(f"children of {args.path}: {len(children)}")
        for child in children:
            marker = "/" if child.get("isContainer") else " "
            print(f"  {marker} {child.get('name')}  ({child.get('type')})")
    except urllib.error.HTTPError as exc:
        code = exc.code
        if code == 401:
            print("HTTP 401: credentials rejected, or the session expired. "
                  "Check the user and password.", file=sys.stderr)
        elif code == 400:
            print("HTTP 400: the interface may be disabled, or this is the HTTP port. "
                  "Use the HTTPS port and confirm the interface is enabled.", file=sys.stderr)
        else:
            print(f"HTTP {code}: {exc.reason}", file=sys.stderr)
        return 1
    except urllib.error.URLError as exc:
        print(f"network error: {exc.reason}. Check the base URL and the certificate "
              "(use --insecure for a self-signed lab server, first test only).", file=sys.stderr)
        return 1
    except RuntimeError as exc:
        print(str(exc), file=sys.stderr)
        return 1

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
