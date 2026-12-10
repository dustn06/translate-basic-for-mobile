using System.Collections.ObjectModel;
using TranslateBasic.Mobile.Services;

namespace TranslateBasic.Mobile;

public sealed class MainPage : ContentPage
{
    private static readonly string[] Languages =
    {
        "auto", "en", "vi", "es", "fr", "de", "ja", "ko", "zh-Hans", "ar", "pt", "ru"
    };

    private readonly TranslationApiClient _api;
    private readonly SpeechInputService _speechInput = new();
    private readonly Entry _apiUrl = new() { Text = "http://10.0.2.2:5080", Placeholder = "API URL" };
    private readonly Editor _input = new() { Placeholder = "Nhập nội dung cần dịch...", AutoSize = EditorAutoSizeOption.TextChanges, HeightRequest = 130 };
    private readonly Picker _source = new() { Title = "Ngôn ngữ nguồn" };
    private readonly Picker _target = new() { Title = "Ngôn ngữ đích" };
    private readonly Button _translate = new() { Text = "Dịch", CornerRadius = 10 };
    private readonly Button _dictate = new() { Text = "🎙 Nói để nhập", CornerRadius = 10 };
    private readonly Button _aiHelp = new() { Text = "✦ Gợi ý ngữ pháp", CornerRadius = 10 };
    private readonly Label _result = new() { Text = "Bản dịch sẽ hiển thị ở đây.", FontSize = 18 };
    private readonly Label _aiResult = new() { Text = "Gợi ý AI sẽ xuất hiện ở đây.", FontSize = 13, TextColor = Color.FromArgb("#626A80") };
    private readonly ActivityIndicator _busy = new() { IsVisible = false, IsRunning = false };
    private bool _isListening;

    public MainPage(TranslationApiClient api)
    {
        _api = api;
        Title = "Translate Basic";
        BackgroundColor = Color.FromArgb("#F7F8FC");
        foreach (var language in Languages) { _source.Items.Add(language); _target.Items.Add(language); }
        _source.SelectedIndex = 0;
        _target.SelectedIndex = 2;
        _translate.Clicked += OnTranslateClicked;
        _dictate.Clicked += OnDictateClicked;
        _aiHelp.Clicked += OnAiHelpClicked;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(22, 30), Spacing = 16,
                Children =
                {
                    new Label { Text = "Dịch thuật", FontSize = 30, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18213A") },
                    new Label { Text = "Kết nối Azure Translator và Azure OpenAI qua API riêng.", FontSize = 14, TextColor = Colors.Gray },
                    new Label { Text = "Địa chỉ API", FontAttributes = FontAttributes.Bold }, _apiUrl,
                    new Grid { ColumnDefinitions = Columns("*, *"), ColumnSpacing = 12, Children = { _source, _target } },
                    new Label { Text = "Văn bản", FontAttributes = FontAttributes.Bold }, _input,
                    _dictate, _translate, _busy,
                    new Label { Text = "Kết quả", FontAttributes = FontAttributes.Bold },
                    new Border { Padding = 16, Stroke = Color.FromArgb("#DCE1EE"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }, Content = _result },
                    _aiHelp,
                    new Border { Padding = 14, Stroke = Color.FromArgb("#DDD7FA"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }, BackgroundColor = Color.FromArgb("#FBFAFF"), Content = _aiResult }
                }
            }
        };
    }

    private static ColumnDefinitionCollection Columns(string definition) => new() { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) };

    private async void OnAiHelpClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_input.Text) || string.IsNullOrWhiteSpace(_result.Text) || _result.Text.Contains("hiển thị", StringComparison.Ordinal))
        {
            await DisplayAlert("Chưa có bản dịch", "Hãy dịch văn bản trước khi yêu cầu gợi ý AI.", "OK");
            return;
        }
        if (_source.SelectedItem is not string source || _target.SelectedItem is not string target) return;
        _aiHelp.IsEnabled = false;
        _aiResult.Text = "AI đang phân tích ngữ pháp và độ tự nhiên…";
        try
        {
            _aiResult.Text = await _api.AssistAsync(_apiUrl.Text ?? string.Empty, _input.Text, _result.Text, source, target);
        }
        catch (Exception exception)
        {
            _aiResult.Text = "AI không khả dụng.";
            await DisplayAlert("Lỗi AI", exception.Message, "OK");
        }
        finally { _aiHelp.IsEnabled = true; }
    }

    private async void OnDictateClicked(object? sender, EventArgs e)
    {
        if (!_speechInput.IsAvailable) { await DisplayAlert("Dictation unavailable", "Build Swift XCFramework and iOS binding to enable dictation.", "OK"); return; }
        if (_isListening) { _speechInput.Stop(); _isListening = false; _dictate.Text = "🎙 Nói để nhập"; return; }
        var locale = _source.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(locale) || locale == "auto") locale = "en-US";
        else if (!locale.Contains('-')) locale = locale == "zh" ? "zh-Hans" : $"{locale}-{locale.ToUpperInvariant()}";
        _isListening = true; _dictate.Text = "Đang nghe… chạm để dừng";
        try
        {
            _speechInput.Start(locale,
                (transcript, isFinal) => MainThread.BeginInvokeOnMainThread(() => { _input.Text = transcript; if (isFinal) { _isListening = false; _dictate.Text = "🎙 Nói để nhập"; } }),
                error => MainThread.BeginInvokeOnMainThread(async () => { _isListening = false; _dictate.Text = "🎙 Nói để nhập"; await DisplayAlert("Speech recognition error", error, "OK"); }));
        }
        catch (Exception exception) { _isListening = false; _dictate.Text = "🎙 Nói để nhập"; await DisplayAlert("Speech recognition error", exception.Message, "OK"); }
    }

    private async void OnTranslateClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_input.Text)) { await DisplayAlert("Thiếu nội dung", "Hãy nhập văn bản cần dịch.", "OK"); return; }
        if (_source.SelectedItem is not string source || _target.SelectedItem is not string target) return;
        _translate.IsEnabled = false; _aiResult.Text = "Gợi ý AI sẽ xuất hiện ở đây."; _busy.IsVisible = _busy.IsRunning = true; _result.Text = "Đang dịch…";
        try { _result.Text = await _api.TranslateAsync(_apiUrl.Text ?? string.Empty, _input.Text, source, target); }
        catch (Exception exception) { _result.Text = "Không thể dịch. Kiểm tra API URL, kết nối mạng và cấu hình Azure trên máy chủ."; await DisplayAlert("Lỗi dịch", exception.Message, "OK"); }
        finally { _busy.IsRunning = _busy.IsVisible = false; _translate.IsEnabled = true; }
    }
}
