export function initDock(ui) {
  const dock = document.querySelector('#edge-dock'); const menu = document.querySelector('#dock-menu');
  let timer;
  const dockAway = () => { dock.classList.add('docked'); };
  dock.addEventListener('click', () => { dock.classList.remove('docked'); menu.hidden = !menu.hidden; clearTimeout(timer); if (!menu.hidden) timer = setTimeout(() => { menu.hidden = true; dockAway(); }, 12000); });
  document.addEventListener('pointerdown', event => { if (!menu.contains(event.target) && event.target !== dock) { menu.hidden = true; dockAway(); } });
  document.querySelectorAll('[data-action]').forEach(button => button.addEventListener('click', () => {
    menu.hidden = true; dock.classList.add('docked');
    const action = button.dataset.action;
    document.dispatchEvent(new CustomEvent(`assistant:${action}`));
  }));
  let startY = 0;
  dock.addEventListener('touchstart', event => { startY = event.touches[0].clientY; }, { passive: true });
  dock.addEventListener('touchend', event => { const delta = event.changedTouches[0].clientY - startY; if (Math.abs(delta) > 70) dock.style.top = `${Math.max(80, Math.min(innerHeight - 80, event.changedTouches[0].clientY))}px`; }, { passive: true });
  setTimeout(dockAway, 3500);
  document.addEventListener('assistant:screen', () => document.dispatchEvent(new Event('translator:screen')));
  document.addEventListener('assistant:camera', () => document.dispatchEvent(new Event('translator:camera')));
  document.addEventListener('assistant:speech', () => document.dispatchEvent(new Event('translator:speech')));
  document.addEventListener('assistant:document', () => document.dispatchEvent(new Event('translator:document')));
}
