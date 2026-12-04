const canvas = document.querySelector('#arena');
const context = canvas.getContext('2d');
const status = document.querySelector('#status');
const lobby = document.querySelector('#lobby');
const code = document.querySelector('#code');
const ready = document.querySelector('#ready');
const keyCodes = ['KeyW', 'KeyA', 'KeyD', 'Space'];
const keys = new Set();
let seat;
let requestRematch = false;

async function post(path, body) {
    const response = await fetch(path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body),
        signal: AbortSignal.timeout(4000)
    });
    if (response.status === 404 || response.status === 409) return null;
    if (!response.ok) throw new Error('Сервер вернул ошибку.');
    return response.json();
}

function enableLobby(enabled) {
    for (const field of lobby.elements) field.disabled = !enabled;
}

async function connect(path) {
    enableLobby(false);
    try {
        seat = await post(path);
        if (!seat) {
            status.textContent = 'Комната не найдена или в ней уже два игрока.';
            enableLobby(true);
            return;
        }
        code.value = seat.code;
        poll();
    } catch {
        status.textContent = 'Не удалось связаться с сервером.';
        enableLobby(true);
    }
}

document.querySelector('#create').onclick = () => connect('/rooms');
lobby.onsubmit = event => {
    event.preventDefault();
    connect('/rooms/' + encodeURIComponent(code.value.trim()) + '/join');
};

ready.onclick = () => { requestRematch = true; };
window.addEventListener('keydown', event => {
    if (!seat || !keyCodes.includes(event.code) || event.target instanceof HTMLButtonElement) return;
    event.preventDefault();
    keys.add(event.code);
});
window.addEventListener('keyup', event => keys.delete(event.code));
window.addEventListener('blur', () => keys.clear());
document.querySelectorAll('[data-key]').forEach(button => {
    const key = button.dataset.key;
    button.onpointerdown = event => {
        event.preventDefault();
        button.setPointerCapture(event.pointerId);
        keys.add(key);
    };
    button.onlostpointercapture = () => keys.delete(key);
});

async function poll() {
    if (!seat) return;
    try {
        const desiredRematch = requestRematch;
        const state = await post('/rooms/' + seat.code + '/input', {
            token: seat.token,
            input: { thrust: keys.has('KeyW'), turn: Number(keys.has('KeyD')) - Number(keys.has('KeyA')), fire: keys.has('Space') },
            ready: desiredRematch
        });
        if (!state) {
            status.textContent = 'Комната закрылась. Создайте новую или введите код.';
            seat = undefined;
            requestRematch = false;
            ready.hidden = true;
            keys.clear();
            enableLobby(true);
            draw({ ships: [], shots: [] });
            return;
        }
        if (desiredRematch) requestRematch = false;
        render(state);
    } catch {
        status.textContent = 'Связь потеряна. Пробуем подключиться снова…';
    }
    setTimeout(poll, 50);
}

function render(state) {
    const identity = 'Комната ' + seat.code + ' · Вы — корабль ' + seat.playerId;
    if (state.phase === 'waiting') {
        status.textContent = identity + ' · Передайте код второму игроку.';
    } else if (state.phase === 'finished') {
        const result = state.winnerId === null ? 'Ничья.' :
            state.winnerId === seat.playerId ? 'Вы победили.' : 'Победил другой корабль.';
        status.textContent = identity + ' · ' + result;
    } else {
        status.textContent = identity;
    }
    ready.hidden = state.phase !== 'finished';
    ready.disabled = state.ready;
    ready.textContent = state.ready ? 'Ждём второго игрока' : 'Реванш';
    for (const [i, selector] of ['#first', '#second'].entries()) {
        const ship = state.ships[i];
        document.querySelector(selector).textContent = 'Корабль ' + (i + 1) +
            (ship ? ' · Щит ' + ship.shield + ' · Корпус ' + ship.health : '');
    }
    draw(state);
}

function draw(state) {
    context.clearRect(0, 0, canvas.width, canvas.height);
    context.fillStyle = '#6e83a8';
    for (let i = 0; i < 100; i++)
        context.fillRect((i * 127) % canvas.width, (i * i * 53) % canvas.height, 2, 2);

    context.fillStyle = '#f9dc9a';
    for (const shot of state.shots) {
        context.beginPath();
        context.arc(shot.x, shot.y, 3, 0, Math.PI * 2);
        context.fill();
    }

    for (const ship of state.ships) {
        if (ship.health === 0) continue;
        context.save();
        context.translate(ship.x, ship.y);
        context.rotate(ship.heading);
        context.fillStyle = ship.id === 1 ? '#71e5e0' : '#ffad87';
        context.beginPath();
        context.moveTo(13, 0);
        context.lineTo(-9, 9);
        context.lineTo(-5, 0);
        context.lineTo(-9, -9);
        context.closePath();
        context.fill();
        if (ship.shield > 0) {
            context.strokeStyle = context.fillStyle;
            context.beginPath();
            context.arc(0, 0, 16, 0, Math.PI * 2);
            context.stroke();
        }
        context.restore();
    }
}

draw({ ships: [], shots: [] });
