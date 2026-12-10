import { initDock } from './dock.js';
import { initCamera } from './camera.js';
import { initDocuments } from './documents.js';
import { initSpeech } from './speech.js';
import { initScreen } from './screen.js';
import { initTranslate } from './translate.js';

const sheet = document.querySelector('#sheet');
const sheetTitle = document.querySelector('#sheet-title');
const sheetContent = document.querySelector('#sheet-content');
export const ui = {
  open(title, html) { sheetTitle.textContent = title; sheetContent.replaceChildren(); const template = document.createElement('template'); template.innerHTML = html; sheetContent.append(template.content); sheet.hidden = false; },
  close() { sheet.hidden = true; sheetContent.replaceChildren(); },
  status(message, error = false) { const status = document.querySelector('#status'); status.textContent = message; status.style.color = error ? '#ff9eaa' : ''; },
  setText(text) { document.querySelector('#source-text').value = text.slice(0, 5000); },
};
document.querySelector('#close-sheet').addEventListener('click', () => ui.close());
sheet.addEventListener('click', event => { if (event.target === sheet) ui.close(); });
document.querySelector('#settings').addEventListener('click', () => { const url = document.querySelector('#api-url'); const value = prompt('Địa chỉ API dịch:', url.value); if (value) url.value = value.trim().replace(/\/$/, ''); });
document.querySelector('#swap').addEventListener('click', () => { const source = document.querySelector('#source-language'); const target = document.querySelector('#target-language'); if (source.value === 'auto') { ui.status('Chọn ngôn ngữ nguồn trước khi đổi.'); return; } [source.value, target.value] = [target.value, source.value]; });
initDock(ui); initCamera(ui); initDocuments(ui); initSpeech(ui); initScreen(ui); initTranslate(ui);
