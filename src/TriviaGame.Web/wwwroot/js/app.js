const api = {
  async request(method, url, body) {
    const res = await fetch(url, {
      method,
      headers: body ? { 'Content-Type': 'application/json' } : undefined,
      body: body ? JSON.stringify(body) : undefined
    });
    const data = res.status !== 204 ? await res.json() : null;
    if (!res.ok) throw new Error(data?.error ?? 'Error de comunicación con el servidor.');
    return data;
  },
  getConfig: () => api.request('GET', '/api/configuration'),
  saveConfig: (cfg) => api.request('PUT', '/api/configuration', cfg),
  getGames: () => api.request('GET', '/api/games'),
  startGame: (playerName) => api.request('POST', '/api/games', { playerName }),
  getGame: (id) => api.request('GET', `/api/games/${id}`),
  answer: (id, optionId) => api.request('POST', `/api/games/${id}/answer`, { optionId }),
  retire: (id) => api.request('POST', `/api/games/${id}/retire`),
  forceEnd: (id) => api.request('POST', `/api/games/${id}/force-end`)
};

const $ = (sel) => document.querySelector(sel);
const money = (v) => new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP', maximumFractionDigits: 0 }).format(v);

const STATUS_LABELS = {
  InProgress: 'En curso',
  Won: '🏆 Ganador',
  Lost: '❌ Perdió',
  Retired: '🚪 Se retiró',
  ForcedEnd: '⛔ Forzado'
};

let currentGame = null;

function showScreen(id) {
  document.querySelectorAll('.screen').forEach(s => s.classList.remove('active'));
  $(id).classList.add('active');
}

/* ---------- Pantalla inicial ---------- */

async function loadHome() {
  showScreen('#screen-home');
  try {
    const [config, games] = await Promise.all([api.getConfig(), api.getGames()]);
    renderPrizeTable(config);
    renderConfigEditor(config);
    renderGamesTable(games);
  } catch (err) {
    $('#home-error').textContent = err.message;
    $('#home-error').classList.remove('hidden');
  }
}

function renderPrizeTable(config) {
  $('#prize-table tbody').innerHTML = config.roundPrizes
    .map(p => `<tr class="${p.roundNumber === 5 ? 'highlight' : ''}">
        <td>Ronda ${p.roundNumber}${p.roundNumber === 5 ? ' — Premio mayor' : ''}</td>
        <td>${money(p.prize)}</td></tr>`)
    .join('');
}

function renderConfigEditor(config) {
  $('#config-fields').innerHTML = config.roundPrizes
    .map(p => `<div><label>Ronda ${p.roundNumber}</label>
        <input type="number" min="1" step="1000" data-round="${p.roundNumber}" value="${p.prize}" /></div>`)
    .join('');
}

function renderGamesTable(games) {
  $('#games-table tbody').innerHTML = games.length
    ? games.slice(0, 10).map(g => `<tr>
        <td>${escapeHtml(g.playerName)}</td>
        <td>${STATUS_LABELS[g.status] ?? g.status}</td>
        <td>${money(g.finalPrize)}</td>
        <td>${new Date(g.startedAt).toLocaleString('es-CO')}</td></tr>`).join('')
    : '<tr><td colspan="4">Aún no hay partidas jugadas.</td></tr>';
}

function escapeHtml(text) {
  const div = document.createElement('div');
  div.textContent = text;
  return div.innerHTML;
}

$('#btn-save-config').addEventListener('click', async () => {
  const msg = $('#config-msg');
  msg.className = 'hidden';
  try {
    const roundPrizes = [...document.querySelectorAll('#config-fields input')]
      .map(i => ({ roundNumber: Number(i.dataset.round), prize: Number(i.value) }));
    const config = await api.saveConfig({ name: 'Configuración por defecto', roundPrizes });
    renderPrizeTable(config);
    msg.textContent = 'Configuración guardada correctamente.';
    msg.className = 'msg-ok';
  } catch (err) {
    msg.textContent = err.message;
    msg.className = 'msg-error';
  }
});

$('#btn-start').addEventListener('click', async () => {
  const name = $('#player-name').value.trim();
  const errorEl = $('#home-error');
  errorEl.classList.add('hidden');
  if (!name) {
    errorEl.textContent = 'Escribe el nombre del jugador.';
    errorEl.classList.remove('hidden');
    return;
  }
  try {
    currentGame = await api.startGame(name);
    renderGame();
  } catch (err) {
    errorEl.textContent = err.message;
    errorEl.classList.remove('hidden');
  }
});

/* ---------- Pantalla de juego ---------- */

function renderGame() {
  showScreen('#screen-game');
  const g = currentGame;
  $('#g-player').textContent = g.playerName;
  $('#g-round').textContent = `${g.currentRound} / ${g.totalRounds}`;
  $('#g-round-prize').textContent = money(g.currentRoundPrize ?? 0);
  $('#g-accumulated').textContent = money(g.accumulatedPrize);
  $('#g-category').textContent = `Nivel ${g.currentRound} · ${g.currentQuestion.categoryName}`;
  $('#g-question').textContent = g.currentQuestion.text;

  const letters = ['A', 'B', 'C', 'D'];
  $('#g-options').innerHTML = g.currentQuestion.options
    .map((o, i) => `<button class="option" data-id="${o.id}">
        <span class="letter">${letters[i]}.</span>${escapeHtml(o.text)}</button>`)
    .join('');

  document.querySelectorAll('.option').forEach(btn =>
    btn.addEventListener('click', () => answer(Number(btn.dataset.id))));
}

async function answer(optionId) {
  document.querySelectorAll('.option, .actions .btn').forEach(b => b.disabled = true);
  try {
    const result = await api.answer(currentGame.id, optionId);
    revealAnswer(result, optionId);
    setTimeout(() => {
      currentGame = result.game;
      if (result.gameStatus === 'InProgress') renderGame();
      else showResult(result.game);
    }, 1600);
  } catch (err) {
    alert(err.message);
    document.querySelectorAll('.option, .actions .btn').forEach(b => b.disabled = false);
  }
}

function revealAnswer(result, selectedId) {
  document.querySelectorAll('.option').forEach(btn => {
    const id = Number(btn.dataset.id);
    if (id === result.correctOptionId) btn.classList.add('correct');
    else if (id === selectedId) btn.classList.add('incorrect');
  });
}

$('#btn-retire').addEventListener('click', async () => {
  if (!confirm(`¿Retirarte con ${money(currentGame.accumulatedPrize)}?`)) return;
  try {
    showResult(await api.retire(currentGame.id));
  } catch (err) { alert(err.message); }
});

$('#btn-force-end').addEventListener('click', async () => {
  if (!confirm('El fin forzado termina la partida SIN acumulado. ¿Continuar?')) return;
  try {
    showResult(await api.forceEnd(currentGame.id));
  } catch (err) { alert(err.message); }
});

/* ---------- Pantalla de resultado ---------- */

const RESULT_VIEW = {
  Won: { icon: '🏆', title: '¡GANADOR DEL PREMIO MAYOR!', detail: 'Respondiste correctamente las 5 rondas.' },
  Lost: { icon: '😞', title: 'Respuesta incorrecta', detail: 'Saliste del juego sin el acumulado que llevabas.' },
  Retired: { icon: '🚪', title: 'Retiro voluntario', detail: 'Te retiraste a tiempo y conservas tu acumulado.' },
  ForcedEnd: { icon: '⛔', title: 'Fin del juego forzado', detail: 'La partida fue terminada de manera forzada, sin acumulado.' }
};

const ROUND_LABELS = {
  AnsweredCorrect: '✅ Correcta',
  AnsweredIncorrect: '❌ Incorrecta',
  NotAnswered: '— Sin responder'
};

function showResult(game) {
  showScreen('#screen-result');
  const view = RESULT_VIEW[game.status] ?? { icon: 'ℹ️', title: game.status, detail: '' };
  $('#result-icon').textContent = view.icon;
  $('#result-title').textContent = view.title;
  $('#result-detail').textContent = view.detail;
  $('#result-prize').textContent = money(game.finalPrize);
  $('#result-history tbody').innerHTML = game.history
    .map(h => `<tr><td>Ronda ${h.roundNumber}</td><td>${money(h.prize)}</td>
        <td>${ROUND_LABELS[h.status] ?? h.status}</td></tr>`)
    .join('');
}

$('#btn-play-again').addEventListener('click', () => {
  currentGame = null;
  $('#player-name').value = '';
  loadHome();
});

loadHome();
