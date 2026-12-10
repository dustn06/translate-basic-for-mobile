const OCR_URL = 'https://cdn.jsdelivr.net/npm/tesseract.js@5/dist/tesseract.min.js';
let ocrPromise;
async function ocr(file) {
  if (!ocrPromise) ocrPromise = new Promise((resolve, reject) => { const script = document.createElement('script'); script.src = OCR_URL; script.onload = () => resolve(window.Tesseract); script.onerror = () => reject(new Error('Không tải được bộ OCR. Kiểm tra mạng rồi thử lại.')); document.head.append(script); });
  const Tesseract = await ocrPromise;
  const result = await Tesseract.recognize(file, 'eng+vie', { logger: info => { if (info.status === 'recognizing text') document.querySelector('#status').textContent = `Nhận diện văn bản: ${Math.round(info.progress * 100)}%`; } });
  return result.data.text.trim();
}
export async function recognizeImage(file) { if (!file) throw new Error('Chưa chọn ảnh.'); return ocr(file); }
export async function extractDocument(file) {
  const name = file.name.toLowerCase();
  if (/\.(txt|md)$/.test(name) || file.type.startsWith('text/')) return (await file.text()).slice(0, 5000);
  if (name.endsWith('.docx')) { const buffer = await file.arrayBuffer(); const zip = await import('https://cdn.jsdelivr.net/npm/jszip@3.10.1/+esm'); const archive = await zip.default.loadAsync(buffer); const xml = await archive.file('word/document.xml')?.async('text'); if (!xml) throw new Error('Tệp DOCX không hợp lệ hoặc không có nội dung.'); const doc = new DOMParser().parseFromString(xml, 'application/xml'); return [...doc.getElementsByTagName('w:t')].map(node => node.textContent).join(' ').slice(0, 5000); }
  if (name.endsWith('.pdf') || file.type === 'application/pdf') { const pdfjs = await import('https://cdn.jsdelivr.net/npm/pdfjs-dist@4.4.168/build/pdf.min.mjs'); pdfjs.GlobalWorkerOptions.workerSrc = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@4.4.168/build/pdf.worker.min.mjs'; const pdf = await pdfjs.getDocument({ data: await file.arrayBuffer() }).promise; let text = ''; for (let pageNumber = 1; pageNumber <= Math.min(pdf.numPages, 8) && text.length < 5000; pageNumber++) { const page = await pdf.getPage(pageNumber); const content = await page.getTextContent(); text += content.items.map(item => item.str || '').join(' ') + '\n'; } if (!text.trim()) throw new Error('PDF không có lớp văn bản. Hãy chụp ảnh hoặc dùng tệp PDF có thể tìm kiếm.'); return text.slice(0, 5000); }
  if (file.type.startsWith('image/')) return recognizeImage(file);
  throw new Error('Định dạng chưa hỗ trợ. Hãy chọn ảnh, PDF, DOCX, TXT hoặc Markdown.');
}
export function initTranslate(ui) {
  const button = document.querySelector('#translate');
  button.addEventListener('click', async () => {
    const text = document.querySelector('#source-text').value.trim(); if (!text) { ui.status('Nhập hoặc trích xuất văn bản trước.', true); return; }
    const api = document.querySelector('#api-url').value.trim().replace(/\/$/, ''); button.disabled = true; ui.status('Đang dịch…');
    try { const response = await fetch(`${api}/translate`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ text, sourceLanguage: document.querySelector('#source-language').value, targetLanguage: document.querySelector('#target-language').value }) }); const result = await response.json(); if (!response.ok) throw new Error(result.detail || result.error || `Lỗi API (${response.status})`); document.querySelector('#translated-text').textContent = result.translatedText; document.querySelector('#result').hidden = false; ui.status('Dịch xong.'); }
    catch (error) { ui.status(error.message || 'Không thể kết nối API dịch.', true); } finally { button.disabled = false; }
  });
  document.querySelector('#speak-result').addEventListener('click', () => { const text = document.querySelector('#translated-text').textContent; if (!text || !('speechSynthesis' in window)) { ui.status('Thiết bị chưa hỗ trợ đọc văn bản.', true); return; } const utterance = new SpeechSynthesisUtterance(text); utterance.lang = document.querySelector('#target-language').value; speechSynthesis.speak(utterance); });
}
