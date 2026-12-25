"""Run from the repository root after dotnet build. Only uses a temporary data directory."""
import json
import os
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

config = sys.argv[1] if len(sys.argv) > 1 else "Debug"
api = Path("SpaceBattle.Api").resolve()
dll = api / "bin" / config / "net8.0" / "SpaceBattle.Api.dll"
with socket.socket() as sock:
    sock.bind(("127.0.0.1", 0))
    url = f"http://127.0.0.1:{sock.getsockname()[1]}"


def request(path, **body):
    data = json.dumps(body).encode() if body else None
    with urlopen(Request(url + path, data, {"Content-Type": "application/json"}), timeout=5) as reply:
        return json.load(reply)


def ready(process):
    for _ in range(150):
        assert process.poll() is None, "Server stopped during startup"
        try:
            request("/")
            return
        except (URLError, ConnectionError):
            time.sleep(.1)
    raise TimeoutError("Server did not start")


with tempfile.TemporaryDirectory() as folder:
    processes = []

    def start():
        process = subprocess.Popen(
            ["dotnet", str(dll), "--urls", url, "--standbyRetryMs", "50"], cwd=api,
            env=dict(os.environ, Battle__DataDirectory=folder, Battle__TickMilliseconds="300",
                     Battle__ReconnectSeconds="2", Logging__LogLevel__Default="Warning"))
        processes.append(process)
        return process

    try:
        primary = start()
        ready(primary)
        standby = start()
        subprocess.run(["pwsh", "-NoProfile", "-File", str(Path(__file__).with_name("GatewayChecks.ps1")), url],
                       check=True, timeout=40)
        assert standby.poll() is None
        with urlopen(url + "/play.html", timeout=5) as page:
            assert b"play.js" in page.read()
        seat = request("/games", turbo=False)
        path = "/games/" + seat["gameId"]
        request(path + "/join", token="")
        route = path + "/commands"
        order = dict(token=seat["token"], action="Move", commandId=1)
        saved = request(route, **order)
        saved = request(route, token=seat["token"], action="Fire", commandId=2)
        assert saved["shots"] and saved["first"]["ammo"] == 7
        primary.kill()
        primary.wait()
        ready(standby)
        state = request(route, token=seat["token"], action="State")
        assert state["tick"] >= saved["tick"] and state["first"] == saved["first"]
        try:
            request(route, **order)
            raise AssertionError("Replayed command was accepted")
        except HTTPError as error:
            assert error.code == 409
        order["commandId"] = 3
        after = request(route, **order)
        assert after["tick"] > state["tick"] and after["first"]["x"] == 2
        for _ in range(20):
            if after["second"]["health"] == 2:
                break
            time.sleep(.1)
            after = request(route, token=seat["token"], action="State")
        assert after["second"]["health"] == 2
        print("PASS automatic takeover, replay protection and next tick")
    finally:
        for process in processes:
            if process.poll() is None:
                process.kill()
            process.wait()
