'use strict';
let games = [], currentIndex = 0;
const $ = id => document.getElementById(id);
const send = (action, extra = {}) => window.chrome.webview.postMessage({ action, ...extra });
function renderGames(data) {
  games = Array.isArray(data) ? data : []; currentIndex = 0;
  const carousel = $('carousel'); carousel.replaceChildren();
  games.forEach((game, index) => {
    const card = document.createElement('button'); card.type = 'button'; card.className = 'card game-card'; card.dataset.index = String(index); card.setAttribute('aria-label', game.title || 'Игра');
    const scene = document.createElement('div'); scene.className = 'game-card__scene';
    if (game.coverUrl) { const image = document.createElement('img'); image.className = 'cover game-card__image'; image.alt = ''; image.src = game.coverUrl; image.addEventListener('error', () => image.remove()); scene.append(image); }
    const bottom = document.createElement('div'); bottom.className = 'game-card__bottom';
    const title = document.createElement('div'); title.className = 'title game-card__title'; title.textContent = game.title || 'Без названия'; bottom.append(title); card.append(scene, bottom);
    card.addEventListener('click', () => selectIndex(index)); card.addEventListener('dblclick', launch); carousel.append(card);
  });
  $('game-count').textContent = `${games.length} ИГР`; $('play').disabled = !games.length;
  selectIndex(0);
}
function selectIndex(i) {
  if (!games.length) { $('selected-title').textContent = 'Нет игр'; $('selected-description').textContent = 'Добавьте игры в games.json рядом с приложением.'; $('current-game').textContent = 'НЕТ ИГР'; $('game-counter').textContent = '0 / 0'; return; }
  currentIndex = ((i % games.length) + games.length) % games.length;
  const cards = [...$('carousel').children]; cards.forEach((c, n) => { c.classList.toggle('selected', n === currentIndex); c.classList.toggle('is-selected', n === currentIndex); c.setAttribute('aria-current', String(n === currentIndex)); });
  const card = cards[currentIndex];
  card.scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'nearest' });
  // Исходный дизайн архива использует абсолютно позиционированный track.
  const viewport = $('carousel').parentElement;
  $('carousel').style.transform = `translateX(${viewport.clientWidth / 2 - card.offsetLeft - card.offsetWidth / 2}px)`;
  $('selected-title').textContent = games[currentIndex].title || 'Без названия'; $('selected-description').textContent = games[currentIndex].description || ''; $('current-game').textContent = games[currentIndex].title || 'Без названия'; $('game-counter').textContent = `${currentIndex + 1} / ${games.length}`;
}
function launch() { if (games.length) send('launch', { index: currentIndex }); }
function showSettings() { $('home').classList.remove('is-visible'); $('settings').style.display = 'flex'; }
function hideSettings() { $('help-modal').style.display = 'none'; $('settings').style.display = 'none'; $('home').classList.add('is-visible'); }
function loadSettings(s) { $('volume').value = s.volume; $('fullscreen').checked = s.fullscreen; $('minimize-on-launch').checked = s.minimizeOnLaunch; $('hotkey').value = s.hotkey; }
function settingsOpen() { return $('settings').style.display === 'flex'; }
function handleGamepadButton(btn) {
  if (settingsOpen()) { if (btn === 'B') hideSettings(); return; }
  if (btn === 'Left') selectIndex(currentIndex - 1); else if (btn === 'Right') selectIndex(currentIndex + 1); else if (btn === 'A') launch(); else if (btn === 'B' || btn === 'Options' || btn === 'X') send('openSettings');
}
document.addEventListener('keydown', e => {
  if (e.key === 'Escape') { e.preventDefault(); if ($('help-modal').style.display === 'block') $('help-modal').style.display = 'none'; else if (settingsOpen()) hideSettings(); else send('exit'); return; }
  if (settingsOpen() || /^(INPUT|TEXTAREA|BUTTON|SELECT)$/.test(document.activeElement.tagName)) return;
  if (e.key === 'ArrowLeft') { e.preventDefault(); selectIndex(currentIndex - 1); } else if (e.key === 'ArrowRight') { e.preventDefault(); selectIndex(currentIndex + 1); } else if (e.key === 'Enter') launch(); else if (e.key.toLowerCase() === 's') send('openSettings');
});
document.addEventListener('DOMContentLoaded', () => {
  $('previous').onclick = () => selectIndex(currentIndex - 1); $('next').onclick = () => selectIndex(currentIndex + 1); $('play').onclick = launch;
  $('home-button').onclick = hideSettings; $('open-settings').onclick = () => send('openSettings'); $('overlay-button').onclick = () => send('overlay'); $('settings-cancel').onclick = hideSettings;
  $('settings-help').onclick = () => { $('help-modal').style.display = 'block'; }; $('help-close').onclick = () => { $('help-modal').style.display = 'none'; };
  $('settings-save').onclick = () => send('saveSettings', { data: { volume: Number($('volume').value), fullscreen: $('fullscreen').checked, minimizeOnLaunch: $('minimize-on-launch').checked, hotkey: $('hotkey').value.trim() } });
  function clock() { const now = new Date(); $('time').textContent = now.toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' }); $('date').textContent = now.toLocaleDateString('ru-RU', { weekday: 'long', day: 'numeric', month: 'long' }); }
  clock(); setInterval(clock, 1000); window.addEventListener('resize', () => selectIndex(currentIndex));
  window.chrome.webview.addEventListener('message', e => { const m = e.data; if (m.action === 'renderGames') renderGames(m.data); else if (m.action === 'loadSettings') loadSettings(m.data); else if (m.action === 'showSettings') showSettings(); else if (m.action === 'hideSettings') hideSettings(); });
  send('ready');
});
