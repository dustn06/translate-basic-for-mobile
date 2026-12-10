import { recognizeImage } from './translate.js';
export function initScreen(ui) {
  const open = () => {
    ui.open('Chụp màn hình để dịch', '<p>Android sẽ hiển thị hộp thoại hệ thống. Chỉ sau khi bạn chọn <b>Bắt đầu ngay</b>, ứng dụng mới chụp một khung hình để nhận diện văn bản.</p><p class="permission-note">Ảnh màn hình chỉ được xử lý trong ứng dụng để trích xuất chữ. Đóng hộp thoại hoặc từ chối sẽ không chụp gì cả.</p><div class="sheet-actions"><button id="start-share">Xác nhận và tiếp tục</button></div>');
    document.querySelector('#start-share').addEventListener('click', () => {
      ui.status('Đang yêu cầu quyền chia sẻ màn hình Android…');
      window.location.href = 'translator://screen';
    });
  };
  document.addEventListener('translator:screen', open);
  document.querySelector('[data-action="screen"].action-card').addEventListener('click', open);
  window.onNativeCapture = async (kind, dataUrl) => {
    if (kind !== 'screen') return;
    try {
      ui.status('Đang nhận diện nội dung màn hình đã được Android cho phép…');
      const text = await recognizeImage(await (await fetch(dataUrl)).blob());
      ui.setText(text);
      ui.close();
      ui.status('Đã trích xuất văn bản từ khung hình màn hình.');
    } catch (error) { ui.status(error.message || 'Không thể nhận diện khung hình.', true); }
  };
  window.onNativeCaptureError = message => ui.status(message, true);
}
