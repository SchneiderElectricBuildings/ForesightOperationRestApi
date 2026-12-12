"""Subscribe to a value and receive changes by long poll.

This creates a subscription on one property, polls it, and prints each value change.
The first poll returns the current value. Each later poll waits up to 10 seconds and
returns as soon as the value changes. The subscription is deleted on exit.

Usage:
    python subscribe.py --path "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature"
    python subscribe.py --id <object id> --polls 20
    python subscribe.py --path "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature" --insecure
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


class ForesightSession:
    def __init__(self, base_url: str, user: str, password: str,
                 insecure: bool = False, timeout: int = 30) -> None:
        self.base = base_url.rstrip("/") + "/restapi/v1"
        self.timeout = timeout
        self._auth = "Basic " + base64.b64encode(f"{user}:{password}".encode()).decode()
        context = ssl.create_default_context()
        if insecure:
            context.check_hostname = False
            context.verify_mode = ssl.CERT_NONE
        jar = http.cookiejar.CookieJar()
        self._opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(jar),
            urllib.request.HTTPSHandler(context=context),
        )
        self._logged_on = False

    def send(self, method: str, path: str, body: dict | None = None) -> object:
        request = urllib.request.Request(
            self.base + path,
            data=json.dumps(body).encode() if body is not None else None,
            method=method,
        )
        request.add_header("Accept", "application/json")
        if body is not None:
            request.add_header("Content-Type", "application/json")
        if not self._logged_on:
            request.add_header("Authorization", self._auth)
        with self._opener.open(request, timeout=self.timeout) as response:
            raw = response.read().decode("utf-8", errors="replace")
        self._logged_on = True
        return json.loads(raw) if raw else {}

    def resolve_id(self, path: str) -> str:
        encoded = urllib.parse.quote(path, safe="")
        obj = self.send("GET", f"/objects?path={encoded}").get("object", {})
        if "error" in obj:
            raise RuntimeError(f"cannot resolve '{path}': {obj['error'].get('message')}")
        return obj["id"]


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    target = parser.add_mutually_exclusive_group(required=True)
    target.add_argument("--path")
    target.add_argument("--id")
    parser.add_argument("--property", default="Value")
    parser.add_argument("--polls", type=int, default=12,
                        help="how many long polls to make before exiting (default: 12)")
    parser.add_argument("--base-url", help=f"overrides {BASE_URL_ENV}")
    parser.add_argument("--insecure", action="store_true")
    parser.add_argument("--timeout", type=int, default=30)
    args = parser.parse_args(argv)

    base_url = args.base_url or setting(BASE_URL_ENV)
    user = setting(USER_ENV)
    password = setting(PASSWORD_ENV)
    if not all((base_url, user, password)):
        print(f"set {BASE_URL_ENV}, {USER_ENV} and {PASSWORD_ENV} in your environment or a .env file",
              file=sys.stderr)
        return 2

    session = ForesightSession(base_url, user, password,
                               insecure=args.insecure, timeout=max(args.timeout, 15))
    subscription_id = None

    try:
        object_id = args.id or session.resolve_id(args.path)
        created = session.send("POST", "/subscriptions", {
            "subscriptions": [{"objectProperty": {"id": object_id, "name": args.property}}],
        })
        subscription = created.get("subscriptions", {})
        subscription_id = subscription.get("subscriptionId")
        refused = subscription.get("subscriptionErrors", [])
        if refused:
            # A refused item, for example an id that does not exist, comes back here and is never polled.
            for e in refused:
                err = e.get("error", {})
                print(f"subscription refused for {e.get('name')}: {err.get('message')} (id {err.get('id')})",
                      file=sys.stderr)
            return 1
        if not subscription_id:
            print(f"could not create a subscription: {json.dumps(created)}", file=sys.stderr)
            return 1
        print(f"subscription {subscription_id} created on {args.property}")
        print(f"polling up to {args.polls} times, each poll waits up to 10 s for a change")

        for poll in range(1, args.polls + 1):
            result = session.send("GET", f"/subscriptions/{subscription_id}")
            sub = result.get("subscriptions", {})
            if isinstance(sub, dict) and sub.get("error"):
                print(f"poll {poll}: {sub['error'].get('message')} "
                      f"(id {sub['error'].get('id')})", file=sys.stderr)
                return 1
            items = sub.get("items", []) if isinstance(sub, dict) else []
            if items:
                for item in items:
                    pv = item.get("propertyValue", {})
                    print(f"poll {poll}: {pv.get('value')}  at {item.get('propertyPath')}")
            elif poll == 1:
                # The first poll returns the current value of every subscribed property. Nothing back means
                # the server accepted a property it will never deliver, usually a misspelled name.
                print(f"poll 1 returned no value. Check that {args.property} is a property of the object.",
                      file=sys.stderr)
                return 1
            else:
                print(f"poll {poll}: no change")
    except urllib.error.HTTPError as exc:
        print(f"HTTP {exc.code}: {exc.reason}", file=sys.stderr)
        return 1
    except urllib.error.URLError as exc:
        print(f"network error: {exc.reason}", file=sys.stderr)
        return 1
    except (RuntimeError, KeyError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1
    except KeyboardInterrupt:
        print("\ninterrupted", file=sys.stderr)
        return 130
    finally:
        if subscription_id:
            try:
                session.send("DELETE", f"/subscriptions/{subscription_id}")
                print(f"subscription {subscription_id} deleted")
            except OSError:
                pass

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
