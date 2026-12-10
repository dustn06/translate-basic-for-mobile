using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient<AzureTranslator>();
builder.Services.AddHttpClient("AzureLanguages");

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// The list is fetched from the configured translation provider so the UI only
// offers languages that the provider currently supports for translation.
app.MapGet("/languages", async (IHttpClientFactory clients, CancellationToken cancellationToken) =>
{
    var endpoint = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_LANGUAGES_ENDPOINT")
        ?? "https://api.cognitive.microsofttranslator.com/languages";
    var builder = new UriBuilder(endpoint)
    {
        Query = "api-version=3.0&scope=translation"
    };

    try
    {
        using var response = await clients.CreateClient("AzureLanguages").GetAsync(builder.Uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("translation", out var translations))
            return Results.Problem("The translation provider returned an invalid languages response.",
                statusCode: StatusCodes.Status502BadGateway);

        var languages = translations.EnumerateObject()
            .Select(language => new
            {
                code = language.Name,
                name = language.Value.TryGetProperty("name", out var name) ? name.GetString() : language.Name,
                nativeName = language.Value.TryGetProperty("nativeName", out var nativeName) ? nativeName.GetString() : null,
                direction = language.Value.TryGetProperty(" dir", out var direction) ? direction.GetString() : "ltr"
            })
            .OrderBy(language => language.name)
            .ToArray();

        return Results.Ok(languages);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("The translation provider language list could not be reached.",
            statusCode: StatusCodes.Status502BadGateway);
    }
    catch (JsonException)
    {
        return Results.Problem("The translation provider returned an invalid languages response.",
            statusCode: StatusCodes.Status502BadGateway);
    }
});

app.MapPost("/translate", async (TranslationRequest request, AzureTranslator translator, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "Text is required." });
    if (string.IsNullOrWhiteSpace(request.TargetLanguage))
        return Results.BadRequest(new { error = "Target language is required." });

    try
    {
        var translatedText = await translator.TranslateAsync(request, cancellationToken);
        return Results.Ok(new TranslationResponse(translatedText));
    }
    catch (HttpRequestException)
    {
        return Results.Problem("The translation provider could not be reached.", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (InvalidOperationException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();

public sealed record TranslationRequest(string Text, string SourceLanguage, string TargetLanguage);
public sealed record TranslationResponse(string TranslatedText);

public sealed class AzureTranslator(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken)
    {
        var key = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_KEY");
        var region = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_REGION");
        var endpoint = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_ENDPOINT")
            ?? "https://api.cognitive.microsofttranslator.com/translate";

        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("AZURE_TRANSLATOR_KEY is not configured on the API server.");

        var target = Uri.EscapeDataString(request.TargetLanguage.Trim());
        var query = $"api-version=3.0&to={target}";
        if (!string.IsNullOrWhiteSpace(request.SourceLanguage) &&
            !string.Equals(request.SourceLanguage, "auto", StringComparison.OrdinalIgnoreCase))
        {
            query += $"&from={Uri.EscapeDataString(request.SourceLanguage.Trim())}";
        }

        var uriBuilder = new UriBuilder(endpoint) { Query = query };
        using var message = new HttpRequestMessage(HttpMethod.Post, uriBuilder.Uri);
        message.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Key", key);
        if (!string.IsNullOrWhiteSpace(region))
            message.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Region", region);
        message.Content = JsonContent.Create(new[] { new AzureText(request.Text) });

        using var response = await httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<AzureTranslation[]>(JsonOptions, cancellationToken);
        var translated = payload?.FirstOrDefault()?.Translations?.FirstOrDefault()?.Text;
        if (string.IsNullOrWhiteSpace(translated))
            throw new HttpRequestException("Azure Translator returned an empty response.");
        return translated;
    }

    private sealed record AzureText(string Text);
    private sealed record AzureTranslation(AzureTranslationItem[]? Translations);
    private sealed record AzureTranslationItem(string Text);
}
