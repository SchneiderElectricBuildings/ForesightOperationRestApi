"""Force a value, optionally until a time, then release it.

This shows the force lifecycle. It reads the current value, forces a new value,
confirms the forced flag, optionally forces until a time a few seconds ahead, then
releases the force and confirms the value returned to its normal source.

A force has real-world effect. This example releases what it forces, also when a step
fails after the force, and confirms the release by reading the forced flag again.

Usage:
    python force_unforce.py --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90
    python force_unforce.py --id <object id> --value 90 --until-seconds 30
    python force_unforce.py --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90 --insecure
"""

from __future__ import annotations

import argparse
import base64
import datetime
import http.cookiejar
import json
import os
import ssl
import sys
import time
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
        self._jar = http.cookiejar.CookieJar()
        self._opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self._jar),
            urllib.request.HTTPSHandler(context=context),
        )
        self._logged_on = False

    def _send(self, method: str, path: str, body: dict | None) -> object:
        try:
            return self._send_once(method, path, body)
        except urllib.error.HTTPError as exc:
            # An idle session ends after 180 seconds, and the server refuses a request that still
            # carries its cookie. Drop the cookie and log on again, once.
            if exc.code != 401 or not self._logged_on:
                raise
            self._jar.clear()
            self._logged_on = False
            return self._send_once(method, path, body)

    def _send_once(self, method: str, path: str, body: dict | None) -> object:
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
        obj = self._send("GET", f"/objects?path={encoded}", None).get("object", {})
        if "error" in obj:
            raise RuntimeError(f"cannot resolve '{path}': {obj['error'].get('message')}")
        return obj["id"]

    def read(self, object_id: str, prop: str) -> dict | None:
        obj = self._send("GET", f"/objects/{object_id}/values?properties={prop}", None).get("object", {})
        if "error" in obj:
            raise RuntimeError(obj["error"].get("message", "read failed"))
        for item in obj.get("values", []):
            if item.get("name") == prop:
                return item
        return None

    def write(self, object_id: str, prop: dict) -> list[dict]:
        payload = self._send("PATCH", f"/objects/{object_id}", {"properties": [prop]})
        return payload.get("object", {}).get("propertyErrors", [])


def describe(item: dict | None) -> str:
    if not item:
        return "none"
    forced = " (forced)" if item.get("isForced") else ""
    return f"{item.get('value')}{forced}"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    target = parser.add_mutually_exclusive_group(required=True)
    target.add_argument("--path")
    target.add_argument("--id")
    parser.add_argument("--property", default="Value")
    parser.add_argument("--value", required=True, help="value to force, as a string")
    parser.add_argument("--until-seconds", type=int,
                        help="force until this many seconds ahead, then let the server release it")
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
                               insecure=args.insecure, timeout=args.timeout)

    object_id = None
    forced = False

    def release() -> bool:
        """Unforces the value and confirms the forced flag is gone."""
        errors = session.write(object_id, {"name": args.property, "forceState": "unforce"})
        if errors:
            print("unforce refused: " + ", ".join(
                f"{e['name']}={e['error']['id']}" for e in errors), file=sys.stderr)
            return False
        after = session.read(object_id, args.property)
        print(f"{args.property} released: {describe(after)}")
        return not (after or {}).get("isForced")

    try:
        object_id = args.id or session.resolve_id(args.path)
        before = session.read(object_id, args.property)
        print(f"{args.property} before: {describe(before)}")

        prop = {"name": args.property, "value": args.value, "forceState": "force"}
        if args.until_seconds:
            until = datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(
                seconds=args.until_seconds)
            prop["forceUntil"] = until.strftime("%Y-%m-%dT%H:%M:%SZ")
            print(f"forcing {args.value} until {prop['forceUntil']}")
        else:
            print(f"forcing {args.value}")

        errors = session.write(object_id, prop)
        if errors:
            print("force refused: " + ", ".join(
                f"{e['name']}={e['error']['id']} ({e['error']['message']})" for e in errors),
                file=sys.stderr)
            return 1
        forced = True
        print(f"{args.property} forced: {describe(session.read(object_id, args.property))}")

        if args.until_seconds:
            wait = args.until_seconds + 5
            print(f"waiting {wait} s for the server to release the timed force...")
            time.sleep(wait)
            after = session.read(object_id, args.property)
            print(f"{args.property} after the window: {describe(after)}")
            if (after or {}).get("isForced"):
                print("the server did not release the timed force, releasing it now", file=sys.stderr)
                return 1
            forced = False
        else:
            if not release():
                return 1
            forced = False
    except urllib.error.HTTPError as exc:
        print(f"HTTP {exc.code}: {exc.reason}", file=sys.stderr)
        return 1
    except urllib.error.URLError as exc:
        print(f"network error: {exc.reason}", file=sys.stderr)
        return 1
    except (RuntimeError, KeyError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1
    finally:
        # Whatever happened after the force, do not leave it in place.
        if forced:
            try:
                if not release():
                    print(f"the force is still in place. Release {args.property} in WorkStation.", file=sys.stderr)
            except (urllib.error.URLError, RuntimeError, KeyError) as exc:
                print(f"could not release the force ({exc}). Release {args.property} in WorkStation.",
                      file=sys.stderr)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
