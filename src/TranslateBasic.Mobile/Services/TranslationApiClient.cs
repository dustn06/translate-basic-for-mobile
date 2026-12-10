using System.Net.Http.Json;
using System.Text.Json;

namespace TranslateBasic.Mobile.Services;

public sealed class TranslationApiClient
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };

    public async Task<string> TranslateAsync(string apiUrl, string text, string sourceLanguage, string targetLanguage)
    {
        var baseUrl = NormalizeUrl(apiUrl);
        using var response = await _http.PostAsJsonAsync($"{baseUrl}/translate", new
        {
            text,
            sourceLanguage,
            targetLanguage
        });
        if (!response.IsSuccessStatusCode)
        {
            var detail = await ReadProblemDetail(response);
            throw new InvalidOperationException(detail);
        }
        var payload = await response.Content.ReadFromJsonAsync<TranslationResponse>();
        if (string.IsNullOrWhiteSpace(payload?.TranslatedText)) throw new InvalidOperationException("API returned an empty translation.");
        return payload.TranslatedText;
    }

    public async Task<string> AssistAsync(string apiUrl, string text, string translatedText, string sourceLanguage, string targetLanguage)
    {
        var baseUrl = NormalizeUrl(apiUrl);
        using var response = await _http.PostAsJsonAsync($"{baseUrl}/assist", new
        {
            text,
            translatedText,
            sourceLanguage,
            targetLanguage
        });
        if (!response.IsSuccessStatusCode)
        {
            var detail = await ReadProblemDetail(response);
            throw new InvalidOperationException(detail);
        }
        var payload = await response.Content.ReadFromJsonAsync<AssistResponse>();
        if (string.IsNullOrWhiteSpace(payload?.Advice)) throw new InvalidOperationException("AI service returned an empty response.");
        return payload.Advice;
    }

    private static string NormalizeUrl(string apiUrl) => (apiUrl ?? string.Empty).Trim().TrimEnd('/');

    private static async Task<string> ReadProblemDetail(HttpResponseMessage response)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            if (document.RootElement.TryGetProperty("detail", out var detail) && !string.IsNullOrWhiteSpace(detail.GetString()))
                return detail.GetString()!;
            if (document.RootElement.TryGetProperty("error", out var error) && !string.IsNullOrWhiteSpace(error.GetString()))
                return error.GetString()!;
        }
        catch (JsonException) { }
        return $"The API request failed ({(int)response.StatusCode}).";
    }

    private sealed record TranslationResponse(string TranslatedText);
    private sealed record AssistResponse(string Advice);
}
