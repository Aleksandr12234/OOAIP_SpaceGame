"""Launch two independent game nodes with standby processes behind local Nginx."""
import os
import shutil
import socket
import subprocess
import time
from contextlib import contextmanager
from pathlib import Path
from urllib.error import URLError
from urllib.request import urlopen

hosting = Path(__file__).resolve().parent
repo = hosting.parents[1]
api = repo / "SpaceBattle.Api"
data = repo / "server-data"
ports = {"a": 5081, "b": 5082}
hidden = getattr(subprocess, "CREATE_NO_WINDOW", 0)


def ready(port, process):
    for _ in range(150):
        if process.poll() is not None:
            raise RuntimeError(f"Process for port {port} exited")
        try:
            with urlopen(f"http://127.0.0.1:{port}/", timeout=1):
                return
        except (URLError, ConnectionError, TimeoutError):
            time.sleep(.1)
    raise TimeoutError(f"Port {port} did not become ready")


@contextmanager
def cluster(folder, build="Release", tick=1000, reconnect=15):
    exe = os.environ.get("NGINX_EXE") or shutil.which("nginx") or data / "tools/nginx.exe"
    dll = api / "bin" / build / "net8.0/SpaceBattle.Api.dll"
    if not dll.is_file():
        raise SystemExit(f"Run dotnet build Project.sln -c {build} first")
    if not Path(exe).is_file():
        raise SystemExit("Install nginx on PATH or set NGINX_EXE to its full path")
    for port in [5080, *ports.values()]:
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", port))
    for name in ("logs", "temp", "keys"):
        (folder / name).mkdir(parents=True, exist_ok=True, mode=0o700)
    nginx = [exe, "-p", folder.as_posix() + "/", "-c", (hosting / "nginx.conf").as_posix()]
    subprocess.run(nginx + ["-t"], cwd=folder, check=True, creationflags=hidden)
    nodes = {}
    proxy = None
    try:
        # Start A first so the cookie key already exists when B starts.
        for standby in (False, True):
            for name, port in ports.items():
                env = dict(os.environ, Battle__Node=name, Battle__DataDirectory=str(folder / name),
                           Battle__ClusterDirectory=str(folder), Battle__KeysDirectory=str(folder / "keys"),
                           Battle__TickMilliseconds=str(tick),
                           Battle__ReconnectSeconds=str(reconnect), Logging__LogLevel__Default="Warning")
                process = subprocess.Popen(
                    ["dotnet", dll, "--urls", f"http://127.0.0.1:{port}",
                     "--standbyRetryMs", "250" if standby else "0"],
                    env=env, cwd=api, creationflags=hidden)
                nodes[name, standby] = process
                if not standby:
                    ready(port, process)
        proxy = subprocess.Popen(nginx + ["-g", "daemon off;"], cwd=folder, creationflags=hidden)
        ready(5080, proxy)
        yield nodes, proxy
    finally:
        if proxy and proxy.poll() is None:
            subprocess.run(nginx + ["-s", "stop"], cwd=folder, creationflags=hidden)
            try:
                proxy.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proxy.kill()
                proxy.wait()
        for process in reversed(list(nodes.values())):
            if process.poll() is None:
                process.kill()
            process.wait()


if __name__ == "__main__":
    try:
        with cluster(data / "cluster") as (nodes, proxy):
            print("Nginx http://127.0.0.1:5080   Ctrl+C to stop", flush=True)
            while proxy.poll() is None:
                time.sleep(1)
    except KeyboardInterrupt:
        pass
