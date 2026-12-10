export function initSpeech(ui) {
  const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  const open = () => {
    if (!Recognition) { ui.open('Nói để giao tiếp', '<p>Nhận dạng giọng nói chưa được hỗ trợ trong WebView trên thiết bị này. Hãy dùng bàn phím nhập liệu bằng giọng nói của Android hoặc mở ứng dụng bằng trình duyệt Chrome.</p>'); return; }
    ui.open('Nói để giao tiếp', '<p>Nhấn bắt đầu và nói một câu. Kết quả sẽ được dịch sang ngôn ngữ đích.</p><div id="live-transcript" class="transcript">Đang chờ…</div><div class="sheet-actions"><button id="start-listening">🎙 Bắt đầu nói</button><button id="stop-listening">Dừng</button></div>');
    const recognition = new Recognition(); recognition.interimResults = true; recognition.continuous = false; recognition.lang = document.querySelector('#source-language').value === 'auto' ? navigator.language : document.querySelector('#source-language').value;
    recognition.onresult = async event => { let text = ''; for (let i = event.resultIndex; i < event.results.length; i++) text += event.results[i][0].transcript; document.querySelector('#live-transcript').textContent = text; if (event.results[event.results.length - 1].isFinal) { document.querySelector('#source-text').value = text; await document.querySelector('#translate').click(); const translated = document.querySelector('#translated-text').textContent; if (translated && 'speechSynthesis' in window) { const utterance = new SpeechSynthesisUtterance(translated); utterance.lang = document.querySelector('#target-language').value; speechSynthesis.speak(utterance); } } };
    recognition.onerror = event => ui.status(`Lỗi nhận dạng giọng nói: ${event.error}`, true);
    document.querySelector('#start-listening').addEventListener('click', () => { try { recognition.start(); ui.status('Đang nghe. Android có thể yêu cầu quyền micro.'); } catch { ui.status('Đã bắt đầu nhận dạng hoặc quyền micro chưa được cấp.', true); } });
    document.querySelector('#stop-listening').addEventListener('click', () => recognition.stop());
  };
  document.addEventListener('translator:speech', open);
  document.querySelector('[data-action="speech"].action-card').addEventListener('click', open);
}
