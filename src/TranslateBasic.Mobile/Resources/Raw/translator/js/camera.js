import { recognizeImage } from './translate.js';
export function initCamera(ui) {
  const start = () => {
    ui.status('Đang mở camera Android…');
    // The native MAUI bridge launches Android's camera capture flow; no gallery/storage permission is requested.
    window.location.href = 'translator://camera';
  };
  document.addEventListener('translator:camera', start);
  document.querySelector('[data-action="camera"].action-card').addEventListener('click', start);
  window.onNativeCapture = async (kind, dataUrl) => {
    if (kind !== 'camera') return;
    try {
      ui.status('Đang nhận diện ảnh…');
      const text = await recognizeImage(await (await fetch(dataUrl)).blob());
      ui.setText(text);
      ui.close();
      ui.status('Đã trích xuất văn bản từ ảnh.');
      document.querySelector('#source-text').focus();
    } catch (error) { ui.status(error.message || 'Không thể nhận diện ảnh.', true); }
  };
  window.onNativeCaptureError = message => ui.status(message, true);
}
