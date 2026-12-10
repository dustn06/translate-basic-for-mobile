import { recognizeImage, extractDocument } from './translate.js';
export function initDocuments(ui) {
  const input = document.querySelector('#document-input');
  const openPicker = () => { ui.open('Mở ảnh hoặc tài liệu', '<p>Chọn tệp bằng bộ chọn tài liệu Android. Hệ thống chỉ cấp quyền truy cập cho tệp bạn chọn.</p><input id="document-file" type="file" accept="image/*,.pdf,.docx,.txt,.md"><p class="permission-note">Hỗ trợ: ảnh (OCR), PDF, DOCX, TXT và Markdown. Tệp được đọc cục bộ trên thiết bị.</p>'); const picker = document.querySelector('#document-file'); picker.addEventListener('change', async () => { const file = picker.files?.[0]; if (!file) return; ui.open('Đang đọc tài liệu', '<p>Đang trích xuất văn bản…</p>'); try { const text = file.type.startsWith('image/') ? await recognizeImage(file) : await extractDocument(file); if (!text.trim()) throw new Error('Không tìm thấy văn bản trong tệp này.'); ui.setText(text); ui.close(); ui.status(`Đã đọc ${file.name}. Hãy nhấn “Dịch văn bản”.`); } catch (error) { ui.status(error.message || 'Không thể đọc tài liệu.', true); } }); picker.click(); };
  input.addEventListener('change', () => { const file = input.files?.[0]; if (file) void extractDocument(file).then(ui.setText).catch(error => ui.status(error.message, true)); });
  document.addEventListener('translator:document', openPicker);
  document.querySelector('[data-action="document"].action-card').addEventListener('click', openPicker);
}
