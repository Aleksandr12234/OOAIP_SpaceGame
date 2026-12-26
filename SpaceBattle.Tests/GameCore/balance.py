"""Check the real Nginx routes against two active nodes and their standbys."""
import json
import sys
import tempfile
from http.cookiejar import CookieJar
from pathlib import Path
from urllib.request import HTTPCookieProcessor, Request, build_opener

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "SpaceBattle.Server/Hosting"))
from cluster import cluster, ready

client = build_opener(HTTPCookieProcessor(CookieJar()))


def call(path, body=None, token=None, method=None):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    data = json.dumps(body).encode() if body is not None else None
    req = Request("http://127.0.0.1:5080" + path, data, headers, method=method)
    with client.open(req, timeout=8) as response:
        return response.headers["X-Battle-Upstream"], json.loads(response.read() or "null")


with tempfile.TemporaryDirectory() as folder:
    with cluster(Path(folder), tick=200, reconnect=1) as (nodes, proxy):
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
            server, state = call(path + "/commands", dict(token=guest["token"], action="Move", commandId=1))
            assert addr == server and state["second"]["x"] == 7
        call("/api/login", credentials)
        for addr, seat in games[:2]:
            game = seat["gameId"]
            server, state = call("/api/gateway", dict(gameId=game, action="Move", commandId=1))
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
            server, state = call("/games/" + seat["gameId"] + "/commands",
                                 dict(token=seat["token"], action="Move", commandId=2))
            assert server == addr and state["first"]["x"] == 2
            call("/games/" + seat["gameId"], token=seat["token"], method="DELETE")
        print("PASS A recovered, B continued, both host tokens still work")
