using System.Net.Http.Json;
using TranslateBasic.Mobile.Models;

namespace TranslateBasic.Mobile.Services;

public sealed class TranslationApiClient
{
    private readonly HttpClient _httpClient = new();

    public async Task<string> TranslateAsync(string baseUrl, string text, string sourceLanguage, string targetLanguage)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            throw new InvalidOperationException("API URL không hợp lệ.");

        var endpoint = new Uri(baseUri, "translate");
        using var response = await _httpClient.PostAsJsonAsync(endpoint, new TranslationRequest(text, sourceLanguage, targetLanguage));
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TranslationResponse>();
        return result?.TranslatedText ?? throw new InvalidOperationException("API không trả về bản dịch.");
    }
}
