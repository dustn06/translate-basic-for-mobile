using System.IO;
using System.Text.Json;
using TranslateBasic.Mobile.Services;
#if ANDROID
using TranslateBasic.Mobile.Platforms.Android;
#endif

namespace TranslateBasic.Mobile;

public sealed class MainPage : ContentPage
{
    private readonly WebView _webView = new() { HeightRequest = 800 };
    private readonly Label _loading = new() { Text = "Đang mở trợ lý dịch…", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

    public MainPage(TranslationApiClient api)
    {
        Title = "Translate Basic";
        BackgroundColor = Color.FromArgb("#10131C");
        Content = new Grid { Children = { _webView, _loading } };
        _webView.Navigated += (_, _) => _loading.IsVisible = false;
        _webView.Navigating += OnWebViewNavigating;
        Loaded += async (_, _) => await LoadAssistantAsync();
    }

    private async void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) || uri.Scheme != "translator") return;
        e.Cancel = true;
        try
        {
            string? dataUrl = null;
#if ANDROID
            if (uri.Host == "screen")
                dataUrl = await MainActivity.Current.CaptureScreenAsync();
            else if (uri.Host == "camera")
                dataUrl = await CaptureCameraAsync();
#endif
            if (string.IsNullOrEmpty(dataUrl))
            {
                await _webView.EvaluateJavaScriptAsync("window.onNativeCaptureError?.('Đã hủy thao tác hoặc thiết bị chưa hỗ trợ tính năng này.')");
                return;
            }
            var encoded = JsonSerializer.Serialize(dataUrl);
            await _webView.EvaluateJavaScriptAsync($"window.onNativeCapture?.({JsonSerializer.Serialize(uri.Host)}, {encoded})");
        }
        catch (Exception exception)
        {
            var message = JsonSerializer.Serialize(exception.Message);
            await _webView.EvaluateJavaScriptAsync($"window.onNativeCaptureError?.({message})");
        }
    }

    private static async Task<string?> CaptureCameraAsync()
    {
        var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { Title = "Chụp ảnh để dịch" });
        if (photo is null) return null;
        await using var stream = await photo.OpenReadAsync();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return $"data:{photo.ContentType ?? "image/jpeg"};base64,{Convert.ToBase64String(buffer.ToArray())}";
    }

    private async Task LoadAssistantAsync()
    {
        try
        {
            var target = Path.Combine(FileSystem.CacheDirectory, "translator");
            Directory.CreateDirectory(Path.Combine(target, "js"));
            foreach (var asset in new[] { "translator/index.html", "translator/styles.css", "translator/js/app.js", "translator/js/dock.js", "translator/js/camera.js", "translator/js/documents.js", "translator/js/speech.js", "translator/js/screen.js", "translator/js/translate.js" })
            {
                var destination = Path.Combine(target, asset["translator/".Length..].Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                await using var source = await FileSystem.OpenAppPackageFileAsync(asset);
                await using var output = File.Create(destination);
                await source.CopyToAsync(output);
            }
            _webView.Source = new UrlWebViewSource { Url = new Uri(Path.Combine(target, "index.html")).AbsoluteUri };
        }
        catch (Exception exception)
        {
            _loading.Text = $"Không thể tải giao diện trợ lý: {exception.Message}";
        }
    }
}
