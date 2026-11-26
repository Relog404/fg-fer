'use strict';
const send = action => window.chrome.webview.postMessage({ action });
const buttons = ['btn-resume', 'btn-settings', 'btn-kill-game', 'btn-quit-launcher'];
const actions = ['resume', 'settings', 'killGame', 'quitLauncher'];
let selected = 0;
buttons.forEach((id, i) => document.getElementById(id).addEventListener('click', () => send(actions[i])));
document.getElementById('overlay-close').addEventListener('click', () => send('resume'));
document.addEventListener('keydown', e => { if (e.key === 'Escape') { e.preventDefault(); send('resume'); } });
function handleGamepadButton(btn) {
  if (btn === 'B' || btn === 'Options') send('resume');
  else if (btn === 'Left' || btn === 'Up' || btn === 'Right' || btn === 'Down') {
    selected = (selected + ((btn === 'Left' || btn === 'Up') ? -1 : 1) + buttons.length) % buttons.length;
    document.getElementById(buttons[selected]).focus();
  } else if (btn === 'A') send(actions[selected]);
}
function clock() { document.getElementById('overlay-clock').textContent = new Date().toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' }); }
clock(); setInterval(clock, 1000);
