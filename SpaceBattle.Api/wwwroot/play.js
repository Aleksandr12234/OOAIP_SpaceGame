"use strict";
const $ = id => document.getElementById(id);
const ctx = document.querySelector("canvas").getContext("2d");
const colors = ["#65f3dc", "#ffab79"];
const stars = Array.from({length: 500}, () => [Math.random()*1280, Math.random()*640, Math.random()*2]);
let seat = JSON.parse(sessionStorage.getItem("seat"));
let arena, view, busy = false;
const hint = $("note").textContent;
$("code").value = location.hash.slice(1);

async function api(path, body, method = body ? "POST" : "GET") {
    const headers = {"Content-Type":"application/json"};
    if (seat) headers.Authorization = "Bearer " + seat.token;
    const r = await fetch(path, {method, headers, body: JSON.stringify(body), signal: AbortSignal.timeout(25000)});
    if (!r.ok) throw new Error(String(r.status));
    return r.status === 204 ? null : r.json();
}

function polygon(points, fill, stroke) {
    ctx.beginPath();
    for (const [x,y] of points) ctx.lineTo(x,y);
    ctx.closePath();
    ctx.fillStyle = fill;
    ctx.fill();
    ctx.strokeStyle = stroke;
    ctx.lineWidth = .04;
    ctx.stroke();
}

function draw(state) {
    const ships = [state.first, state.second];
    ctx.resetTransform();
    ctx.clearRect(0,0,1280,640);
    ctx.fillStyle = "#b8daff80";
    for (const [x,y,r] of stars) ctx.fillRect(x,y,r,r);
    const scale = 640 / Math.max(12,...ships.map(s => Math.max(Math.abs(s.x-4)+3,2*Math.abs(s.y)+3)));
    ctx.translate(640-4*scale,320);
    ctx.scale(scale,-scale);
    ctx.strokeStyle = "#7ecaff12";
    ctx.lineWidth = .018;
    ctx.beginPath();
    for (let i=-16; i<=24; i++) {
        ctx.moveTo(i,-12); ctx.lineTo(i,12);
        ctx.moveTo(-16,i); ctx.lineTo(24,i);
    }
    ctx.stroke();
    for (const rock of arena.rocks) {
        ctx.save();
        ctx.translate(rock.x,rock.y);
        ctx.scale(rock.radius,rock.radius);
        polygon([[-1,.1],[-.65,.76],[.2,1],[.9,.45],[.8,-.52],[.1,-1],[-.68,-.65]],"#43526a","#8193ad");
        polygon([[-1,.1],[-.1,.42],[.8,-.52],[.1,-1],[-.68,-.65]],"#293852","#485975");
        ctx.restore();
    }
    arena.supplies.forEach(({x,y},i) => {
        if (state.collected & (1<<i)) return;
        ctx.fillStyle = "#ffdc75";
        ctx.fillRect(x-.28,y-.075,.56,.15);
        ctx.fillRect(x-.075,y-.28,.15,.56);
        ctx.strokeStyle = "#ffdc75";
        ctx.strokeRect(x-.4,y-.4,.8,.8);
    });
    ships.forEach((s,i) => {
        ctx.save();
        ctx.translate(s.x,s.y);
        ctx.rotate(s.heading*Math.PI/180);
        ctx.globalAlpha = s.health ? 1 : .18;
        ctx.shadowBlur = 18;
        ctx.shadowColor = colors[i];
        polygon([[.58,0],[-.43,.41],[-.23,0],[-.43,-.41]],colors[i],"white");
        polygon([[.22,0],[-.12,.12],[-.12,-.12]],"#071d34","#071d34");
        if (seat?.player === i+1) {
            ctx.strokeStyle = colors[i];
            ctx.setLineDash([.1,.14]);
            ctx.beginPath(); ctx.moveTo(.8,0); ctx.lineTo(3,0); ctx.stroke();
        }
        ctx.restore();
        $(i ? "two":"one").textContent = (seat?.player===i+1 ? "ВЫ" : "ПИЛОТ "+(i+1)) +
            "  ♥ "+s.health+"   /   Топливо "+s.fuel+"   /   Патроны "+s.ammo+"   /   "+s.heading+"°";
    });
    for (const shot of state.shots || []) {
        ctx.beginPath();
        ctx.arc(shot.x,shot.y,shot.heavy ? .21 : .12,0,Math.PI*2);
        ctx.fillStyle = colors[shot.owner-1];
        ctx.fill();
    }
    $("tick").textContent = "ТИК "+String(state.tick).padStart(3,"0");
}

function render() {
    const s = view.state;
    const ship = seat.player===1 ? s.first : s.second;
    draw(s);
    $("status").textContent = "Пилот "+seat.player+" · "+(ship.isHeavy?"Торпеда":"Пушка");
    $("banner").hidden = !view.waiting && !s.winner;
    $("banner").textContent = view.waiting ? "Отправьте ссылку второму игроку" :
        s.winner===seat.player ? "Победа" : "Поражение";
    $("controls").disabled = busy || view.waiting || !!s.winner;
    const reload = ship.nextFireTick - s.tick - 1;
    const empty = ship.ammo < (ship.isHeavy ? 2 : 1);
    $("fire").disabled = reload > 0 || empty;
    $("fire").textContent = empty ? "Нет патронов" : reload>0 ? "Зарядка · "+reload : "Огонь";
    $("weapon").textContent = ship.isHeavy ? "Взять пушку" : "Взять торпеду";
    document.querySelector("[data-action=Move]").disabled = !ship.fuel;
}

function leave() {
    sessionStorage.removeItem("seat");
    location.replace(location.pathname);
}

async function poll() {
    try {
        await refresh();
    } catch (e) {
        if (e.message==="404") return leave();
        $("controls").disabled = true;
        $("status").textContent = "Восстанавливаем связь…";
    }
    setTimeout(poll,350);
}

async function enter(create) {
    try {
        const id = $("code").value.trim().split("#").pop();
        if (!create && !/^[a-f0-9-]{36}$/i.test(id)) throw Error("code");
        seat = create ? await api("/games",{turbo:$("turbo").checked}) : await api("/games/"+id+"/join",{});
        sessionStorage.setItem("seat",JSON.stringify(seat));
        location.replace(location.pathname + "?room=" + seat.gameId);
    } catch { $("note").textContent = "Не удалось войти. Проверьте код и свободное место."; }
}

async function command(button) {
    if (busy || button.matches(":disabled")) return;
    busy = true;
    render();
    try {
        const state = await api("/games/"+seat.gameId+"/commands",{
            token:seat.token, action:button.dataset.action || "Rotate", angle:Number(button.dataset.turn || 0),
            commandId:view.lastCommand+1
        });
        if (view.state.tick <= state.tick) view.state = state;
        $("note").textContent = hint;
    } catch { $("note").textContent = "Проверьте результат хода перед повтором."; }
    finally { busy = false; await refresh().catch(() => $("controls").disabled = true); }
}

async function refresh() {
    const next = await api("/games/"+seat.gameId+"/view");
    view = next;
    render();
}

$("create").onclick = () => enter(true);
$("join").onclick = () => enter(false);
$("copy").onclick = async () => {
    $("invite").select();
    try { await navigator.clipboard.writeText($("invite").value); $("copy").textContent = "Скопировано"; }
    catch { $("note").textContent = "Скопируйте выделенную ссылку"; }
};
$("closeRoom").onclick = async () => {
    if (seat.player===1) {
        await api("/games/"+seat.gameId,undefined,"DELETE");
        leave();
    } else {
        sessionStorage.setItem("returnSeat", JSON.stringify(seat));
        leave();
    }
};
for (const button of document.querySelectorAll("fieldset button")) button.onclick = () => command(button);
document.onkeydown = e => {
    const index = {KeyA:0,KeyW:1,KeyD:2,KeyQ:3,Space:4}[e.code];
    if (!seat || index===undefined || e.repeat || e.target.tagName==="INPUT") return;
    e.preventDefault();
    $("controls").elements[index].click();
};

async function init() {
    arena = await api("/arena");
    $("lobby").hidden = !!seat;
    $("room").hidden = !seat;
    if (seat) {
        $("invite").value = location.origin+location.pathname+"#"+seat.gameId;
        if (seat.player===2) $("closeRoom").textContent = "Выйти";
        return poll();
    }
    const previous = sessionStorage.getItem("returnSeat");
    $("resume").hidden = !previous;
    $("resume").onclick = () => {
        sessionStorage.setItem("seat", previous);
        sessionStorage.removeItem("returnSeat");
        location.reload();
    };
    const ship = {x:0,y:0,heading:0,health:3,fuel:16,ammo:8};
    draw({first:ship,second:{...ship,x:8,heading:180},tick:0});
}
init().catch(() => $("status").textContent = "Сервер недоступен");
