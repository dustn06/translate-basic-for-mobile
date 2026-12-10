import { recognizeImage } from './translate.js';
export function initCamera(ui) {
  const input = document.querySelector('#camera-input');
  const start = () => { ui.open('Chụp ảnh để dịch', '<p>Android sẽ mở giao diện camera hệ thống. Cho phép quyền camera khi hệ thống hỏi.</p><input id="camera-file" type="file" accept="image/*" capture="environment"><p class="permission-note">Ảnh được chọn trong bộ chọn hệ thống; không cấp quyền truy cập toàn bộ thư viện.</p>'); const picker = document.querySelector('#camera-file'); picker.addEventListener('change', () => handle(picker.files?.[0])); picker.click(); };
  const handle = async file => { if (!file) return; ui.open('Đang nhận diện ảnh', '<p>Đang trích xuất văn bản từ ảnh…</p>'); try { const text = await recognizeImage(file); ui.setText(text); ui.close(); ui.status('Đã trích xuất văn bản từ ảnh.'); document.querySelector('#source-text').focus(); } catch (error) { ui.status(error.message || 'Không thể nhận diện ảnh.', true); } };
  input.addEventListener('change', () => handle(input.files?.[0]));
  document.addEventListener('translator:camera', start);
  document.querySelector('[data-action="camera"].action-card').addEventListener('click', start);
}
