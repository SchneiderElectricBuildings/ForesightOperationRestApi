"""Read a property value, write a new value, and restore the original.

This shows the read and write cycle and the all-or-nothing PATCH. It reads the
current value of a property, writes a new value, reads it back, then restores the
original so the server is left as it was found, also when a step fails after the
write. With --demo-atomic it also shows that a PATCH with one invalid property
writes nothing, by sending a different value next to an unknown property.

Usage:
    python read_write.py --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16
    python read_write.py --id <object id> --property Value --value 16
    python read_write.py --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --demo-atomic
    python read_write.py --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16 --insecure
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

    def _send(self, method: str, path: str, body: dict | None) -> object:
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
        payload = self._send("GET", f"/objects?path={encoded}", None)
        obj = payload.get("object", {})
        if "error" in obj:
            raise RuntimeError(f"cannot resolve '{path}': {obj['error'].get('message')}")
        return obj["id"]

    def read_value(self, object_id: str, prop: str) -> str | None:
        payload = self._send("GET", f"/objects/{object_id}/values?properties={prop}", None)
        obj = payload.get("object", {})
        if "error" in obj:
            raise RuntimeError(obj["error"].get("message", "read failed"))
        for item in obj.get("values", []):
            if item.get("name") == prop:
                return item.get("value")
        return None

    def write(self, object_id: str, properties: list[dict]) -> list[dict]:
        payload = self._send("PATCH", f"/objects/{object_id}", {"properties": properties})
        return payload.get("object", {}).get("propertyErrors", [])


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    target = parser.add_mutually_exclusive_group(required=True)
    target.add_argument("--path", help="object path, for example /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint")
    target.add_argument("--id", help="object id, as returned by a listing")
    parser.add_argument("--property", default="Value", help="property name (default: Value)")
    parser.add_argument("--value", help="new value to write, as a string")
    parser.add_argument("--demo-atomic", action="store_true",
                        help="also show that one invalid property in a PATCH writes nothing")
    parser.add_argument("--base-url", help=f"overrides {BASE_URL_ENV}")
    parser.add_argument("--insecure", action="store_true")
    parser.add_argument("--timeout", type=int, default=30)
    args = parser.parse_args(argv)

    if not args.value and not args.demo_atomic:
        print("give --value to write, or --demo-atomic to show the all-or-nothing PATCH",
              file=sys.stderr)
        return 2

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
    original = None
    written = False

    def restore() -> bool:
        """Writes the original value back and confirms it."""
        errors = session.write(object_id, [{"name": args.property, "value": original}])
        now = session.read_value(object_id, args.property)
        print(f"restored to: {now}")
        if errors or now != original:
            print("restore refused: " + (", ".join(
                f"{e['name']}={e['error']['id']} ({e['error']['message']})" for e in errors)
                or f"the value reads {now}, not {original}"), file=sys.stderr)
            return False
        return True

    try:
        object_id = args.id or session.resolve_id(args.path)
        original = session.read_value(object_id, args.property)
        print(f"{args.property} is now: {original}")

        if args.value:
            errors = session.write(object_id, [{"name": args.property, "value": args.value}])
            if errors:
                print("write refused: " + ", ".join(
                    f"{e['name']}={e['error']['id']} ({e['error']['message']})" for e in errors),
                    file=sys.stderr)
                return 1
            written = original is not None
            after = session.read_value(object_id, args.property)
            print(f"wrote {args.value}, read back: {after}")
            if written:
                written = False
                if not restore():
                    return 1

        if args.demo_atomic:
            # A value that differs from the current one, so an unchanged read-back shows it was not written.
            try:
                candidate = f"{float(original) + 1:g}"
            except (TypeError, ValueError):
                candidate = "1" if original != "1" else "0"
            print(f"\nall-or-nothing PATCH: {args.property}={candidate}, which is valid, and one unknown property")
            errors = session.write(object_id, [
                {"name": args.property, "value": candidate},
                {"name": "NoSuchProperty", "value": "1"},
            ])
            for e in errors:
                print(f"  {e['name']}: {e['error']['id']} {e['error']['message']}")
            now = session.read_value(object_id, args.property)
            if now == original:
                print(f"value after the refused batch: {now} (unchanged, {candidate} was not written either)")
            else:
                print(f"value after the refused batch: {now}, the batch was partly written", file=sys.stderr)
                if original is not None:
                    restore()
                return 1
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
        # A step failed between the write and the restore. Put the original back.
        if written:
            try:
                restore()
            except (urllib.error.URLError, RuntimeError, KeyError) as exc:
                print(f"could not restore {args.property} to {original} ({exc})", file=sys.stderr)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
