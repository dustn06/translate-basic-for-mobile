# translate-basic-for-mobile

Ứng dụng dịch thuật mẫu cho điện thoại, gồm app **C# .NET MAUI**, API **ASP.NET Core C#** tích hợp Azure Translator, cùng thư viện tiện ích native **C và C++**.

> Đây là nền tảng khởi đầu có thể chạy và mở rộng, không phải bộ dịch chạy hoàn toàn ngoại tuyến. Khả năng dịch phụ thuộc Azure Translator và các ngôn ngữ dịch vụ hỗ trợ.

## Cấu trúc

```text
src/
  TranslateBasic.Api/       ASP.NET Core API; giữ Azure key ở phía server
  TranslateBasic.Mobile/    App .NET MAUI cho Android/iOS/macOS
native/
  C/                        Hàm C xử lý khoảng trắng ASCII
  Cpp/                      Wrapper C++ gọi thư viện C
```

## Chạy API

Cần .NET 8 SDK. Tạo Azure Translator resource và cấu hình các biến môi trường trên máy chạy API:

```bash
# Linux/macOS
export AZURE_TRANSLATOR_KEY="<your-key>"
export AZURE_TRANSLATOR_REGION="<your-resource-region>"
export AZURE_TRANSLATOR_ENDPOINT="https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

PowerShell:

```powershell
$env:AZURE_TRANSLATOR_KEY = "<your-key>"
$env:AZURE_TRANSLATOR_REGION = "<your-resource-region>"
$env:AZURE_TRANSLATOR_ENDPOINT = "https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

Không commit Azure key vào Git hoặc nhúng nó trong app điện thoại. API này dùng HTTPS khi triển khai thật; HTTP ở trên chỉ dành cho phát triển trong mạng cục bộ.

## Chạy app điện thoại

Mở `src/TranslateBasic.Mobile/TranslateBasic.Mobile.csproj` bằng Visual Studio đã cài workload .NET MAUI, chọn Android hoặc iOS rồi chạy. Trong app, đặt API URL trỏ tới máy chủ API:

- Android Emulator: `http://10.0.2.2:5080`
- Điện thoại thật: `http://<LAN-IP-của-máy-chạy-API>:5080`

Để phát hành, cấu hình API URL HTTPS phù hợp. Mẫu này không lưu Azure key trên thiết bị.

## API

`POST /translate`

```json
{
  "text": "Xin chào",
  "sourceLanguage": "vi",
  "targetLanguage": "en"
}
```

Dùng `auto` làm `sourceLanguage` để Azure tự nhận diện. Kết quả:

```json
{ "translatedText": "Hello" }
```

## Biên dịch thư viện C/C++

Cần CMake và compiler C/C++:

```bash
cmake -S native -B native/build
cmake --build native/build
```

Thư viện C++ dùng hàm trim của thư viện C. Đây là ví dụ native độc lập; chưa được nối vào app MAUI.

## Giới hạn và hướng mở rộng

- Ngôn ngữ được hỗ trợ và chất lượng dịch do Azure Translator quyết định.
- C và C++ hiện cung cấp ví dụ xử lý chuỗi native; app dịch gọi API C#.
- Có thể mở rộng thêm nhận dạng/đọc giọng nói, lịch sử dịch, xác thực người dùng, giới hạn tốc độ và kiểm thử tự động.
