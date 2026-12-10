import { recognizeImage } from './translate.js';
export function initScreen(ui) {
  const open = async () => {
    if (!navigator.mediaDevices?.getDisplayMedia) { ui.open('Dịch nội dung màn hình', '<p>Chia sẻ màn hình không được WebView Android hiện tại hỗ trợ. Hãy chụp ảnh màn hình bằng Android, sau đó chọn <b>Tài liệu → Ảnh</b> để nhận diện và dịch.</p><p class="permission-note">Android yêu cầu xác nhận hệ thống mỗi lần chia sẻ màn hình. Ứng dụng không thể đọc nội dung từ ứng dụng khác nếu bạn chưa chủ động cấp quyền.</p>'); return; }
    ui.open('Chia sẻ màn hình', '<p>Android sẽ hỏi bạn xác nhận trước khi chia sẻ. Chỉ tiếp tục nếu bạn đồng ý chia sẻ màn hình hiện tại.</p><div class="sheet-actions"><button id="start-share">Chọn màn hình</button></div><video id="screen-preview" autoplay playsinline></video>');
    document.querySelector('#start-share').addEventListener('click', async () => { try { const stream = await navigator.mediaDevices.getDisplayMedia({ video: true, audio: false }); const video = document.querySelector('#screen-preview'); video.srcObject = stream; ui.status('Đang phân tích khung hình màn hình đã được bạn chia sẻ.'); video.onloadeddata = async () => { const canvas = document.querySelector('#work-canvas'); canvas.width = video.videoWidth; canvas.height = video.videoHeight; canvas.getContext('2d').drawImage(video, 0, 0); stream.getTracks().forEach(track => track.stop()); try { const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png')); const text = await recognizeImage(blob); ui.setText(text); ui.close(); ui.status('Đã nhận diện khung hình. Hãy nhấn Dịch văn bản.'); } catch (error) { ui.status(error.message || 'Không đọc được văn bản màn hình.', true); } }; } catch (error) { ui.status('Đã hủy chia sẻ hoặc Android không hỗ trợ: ' + error.message, true); } });
  };
  document.addEventListener('translator:screen', open);
  document.querySelector('[data-action="screen"].action-card').addEventListener('click', open);
}
