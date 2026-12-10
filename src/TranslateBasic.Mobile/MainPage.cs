using System.IO;
using TranslateBasic.Mobile.Services;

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
        Loaded += async (_, _) => await LoadAssistantAsync();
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
