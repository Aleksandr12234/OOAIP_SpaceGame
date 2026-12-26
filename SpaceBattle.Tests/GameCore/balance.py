"""Check the real Nginx routes against two active nodes and their standbys."""
import json
import os
import sys
import time
from urllib.error import HTTPError
import tempfile
from http.cookiejar import CookieJar
from pathlib import Path
from uuid import uuid4
from urllib.request import HTTPCookieProcessor, Request, build_opener

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "SpaceBattle.Server/Hosting"))
from cluster import cluster, ready

client = build_opener(HTTPCookieProcessor(CookieJar()))


def call(path, body=None, token=None, method=None, port=5080, admin=None):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    if admin:
        headers["X-Admin-Key"] = admin
    data = json.dumps(body).encode() if body is not None else None
    req = Request(f"http://127.0.0.1:{port}" + path, data, headers, method=method)
    with client.open(req, timeout=8) as response:
        return response.headers["X-Battle-Upstream"], json.loads(response.read() or "null")


def move(path, **order):
    # A tick already being committed rejects new orders with 409. Never change the ID on retry.
    for attempt in range(5):
        try:
            return call(path, dict(action="Move", **order))
        except HTTPError as error:
            if error.code != 409 or attempt == 4:
                raise
            time.sleep(.05)


def expect_status(status, path, **options):
    try:
        call(path, **options)
    except HTTPError as error:
        assert error.code == status, error.code
        return
    raise AssertionError(f"Expected HTTP {status} from {path}")


def transfer(seat, port, key):
    route = f"/admin/games/{seat['gameId']}/transfer"
    for attempt in range(10):
        try:
            return call(route, {}, port=port, admin=key)[1]
        except HTTPError as error:
            if error.code != 409 or attempt == 9:
                raise
            time.sleep(.035)


key = uuid4().hex
os.environ["Battle__AdminKey"] = key
with tempfile.TemporaryDirectory() as folder:
    with cluster(Path(folder), build=sys.argv[1] if len(sys.argv) > 1 else "Release", tick=200, reconnect=1) as (nodes, proxy):
        credentials = dict(name="test-player", password="test-player-password")
        call("/api/accounts", credentials)
        call("/api/login", credentials)
        games = [call("/games", {"turbo": False}) for _ in range(4)]
        assert [addr[-1] for addr, seat in games] == list("1212")
        assert [seat["gameId"][0] for _, seat in games] == list("abab")
        call("/api/logout", {})
        for addr, seat in games[:2]:
            path = "/games/" + seat["gameId"]
            server, guest = call(path + "/join", {})
            assert addr == server
            server, state = move(path + "/commands", token=guest["token"], commandId=1)
            assert addr == server and state["second"]["x"] == 7
        call("/api/login", credentials)
        for addr, seat in games[:2]:
            game = seat["gameId"]
            server, state = move("/api/gateway", gameId=game, commandId=1)
            assert server.endswith(addr) and state["first"]["x"] == 1 and state["sequence"] == 2
            assert call(f"/games/{game}/history")[0] == addr
        if (Path("SpaceBattle.Api/wwwroot/play.html")).is_file():
            with client.open("http://127.0.0.1:5080/play.html", timeout=5) as page:
                assert b"play.js" in page.read()
            for addr, seat in games[:2]:
                server, view = call("/games/" + seat["gameId"] + "/view", token=seat["token"])
                assert addr == server and view["lastCommand"] == 1
            print("PASS web client and both players' state routes")
        print("PASS A/B/A/B, join, both command routes, shared cookies and history")
        nodes["a", False].kill()
        nodes["a", False].wait()
        ready(5081, nodes["a", True])
        for addr, seat in games[:2]:
            server, state = move("/games/" + seat["gameId"] + "/commands",
                                 token=seat["token"], commandId=2)
            assert server == addr and state["first"]["x"] == 2 and state["sequence"] == 3
            if addr.endswith(":5081"):
                call("/games/" + seat["gameId"], token=seat["token"], method="DELETE")
        print("PASS A recovered, B continued, both host tokens still work")

        seat = games[1][1]
        path = "/games/" + seat["gameId"]
        order = path + "/commands"
        route = f"/admin/games/{seat['gameId']}/transfer"
        expect_status(401, route, body={}, port=5082)
        expect_status(404, route, body={}, admin=key)
        transferred = transfer(seat, 5082, key)
        upstream, state = call(order, dict(token=seat["token"], action="State"))
        assert upstream.endswith(":5081")
        assert transferred["tick"] <= state["tick"] and state["first"]["x"] == 2 and state["sequence"] == 3
        expect_status(409, order, body=dict(token=seat["token"], action="Move", commandId=2))
        upstream, state = move("/api/gateway", gameId=seat["gameId"], commandId=3)
        assert upstream.endswith(":5081") and state["first"]["x"] == 3
        transfer(seat, 5081, key)
        nodes["b", False].kill()
        nodes["b", False].wait()
        ready(5082, nodes["b", True])
        upstream, state = move(order, token=seat["token"], commandId=4)
        assert upstream.endswith(":5082") and state["first"]["x"] == 4 and state["sequence"] == 5
        call(path, token=seat["token"], method="DELETE")
        print("PASS live transfers both ways, unchanged token, replay protection and destination failover")
