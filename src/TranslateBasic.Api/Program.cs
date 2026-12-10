using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient<AzureTranslator>();
builder.Services.AddHttpClient("AzureLanguages");
builder.Services.AddHttpClient("AzureOpenAI");

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/languages", async (IHttpClientFactory clients, CancellationToken cancellationToken) =>
{
    var endpoint = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_LANGUAGES_ENDPOINT")
        ?? "https://api.cognitive.microsofttranslator.com/languages";
    var uri = new UriBuilder(endpoint) { Query = "api-version=3.0&scope=translation" };

    try
    {
        using var response = await clients.CreateClient("AzureLanguages").GetAsync(uri.Uri, cancellationToken);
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
                nativeName = language.Value.TryGetProperty("nativeName", out var nativeName) ? nativeName.GetString() : null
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

app.MapPost("/assist", async (AssistRequest request, IHttpClientFactory clients, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "Text is required." });
    if (request.Text.Length > 5000)
        return Results.BadRequest(new { error = "Text must be 5,000 characters or fewer." });

    var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")?.TrimEnd('/');
    var deployment = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT");
    var key = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");
    var apiVersion = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_VERSION") ?? "2024-10-21";
    if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(deployment) || string.IsNullOrWhiteSpace(key))
        return Results.Problem("AI assistance is not configured. Set AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_DEPLOYMENT, and AZURE_OPENAI_KEY on the API server.",
            statusCode: StatusCodes.Status503ServiceUnavailable);

    if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps)
        return Results.Problem("AZURE_OPENAI_ENDPOINT must be a valid HTTPS URL.", statusCode: StatusCodes.Status500InternalServerError);

    var target = string.IsNullOrWhiteSpace(request.TargetLanguage) ? "the target language" : request.TargetLanguage.Trim();
    var source = string.IsNullOrWhiteSpace(request.SourceLanguage) || request.SourceLanguage == "auto"
        ? "the detected source language" : request.SourceLanguage.Trim();
    var prompt = $"Help the user understand and improve this translation. Source language: {source}. Target language: {target}. " +
                 $"Text: {request.Text}\nGive a concise response with: (1) a natural alternative if useful, (2) a brief explanation of nuance or idioms. " +
                 "Do not claim certainty about ambiguous context. Reply in the target language when appropriate.";
    var uri = new UriBuilder(new Uri(baseUri, $"openai/deployments/{Uri.EscapeDataString(deployment)}/chat/completions"))
    {
        Query = $"api-version={Uri.EscapeDataString(apiVersion)}"
    };
    var client = clients.CreateClient("AzureOpenAI");
    using var message = new HttpRequestMessage(HttpMethod.Post, uri.Uri);
    message.Headers.TryAddWithoutValidation("api-key", key);
    message.Content = JsonContent.Create(new
    {
        messages = new object[]
        {
            new { role = "system", content = "You are a careful translation assistant. Be concise and preserve the meaning." },
            new { role = "user", content = prompt }
        },
        temperature = 0.3,
        max_tokens = 500
    });

    try
    {
        using var response = await client.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return Results.Problem("The AI provider could not complete the request. Check the deployment and server configuration.",
                statusCode: StatusCodes.Status502BadGateway);
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var answer = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        if (string.IsNullOrWhiteSpace(answer))
            return Results.Problem("The AI provider returned an empty response.", statusCode: StatusCodes.Status502BadGateway);
        return Results.Ok(new AssistResponse(answer));
    }
    catch (HttpRequestException)
    {
        return Results.Problem("The AI provider could not be reached.", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (JsonException)
    {
        return Results.Problem("The AI provider returned an invalid response.", statusCode: StatusCodes.Status502BadGateway);
    }
});

app.Run();

public sealed record TranslationRequest(string Text, string SourceLanguage, string TargetLanguage);
public sealed record TranslationResponse(string TranslatedText);
public sealed record AssistRequest(string Text, string? SourceLanguage, string? TargetLanguage);
public sealed record AssistResponse(string Advice);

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

        var query = $"api-version=3.0&to={Uri.EscapeDataString(request.TargetLanguage.Trim())}";
        if (!string.IsNullOrWhiteSpace(request.SourceLanguage) &&
            !string.Equals(request.SourceLanguage, "auto", StringComparison.OrdinalIgnoreCase))
            query += $"&from={Uri.EscapeDataString(request.SourceLanguage.Trim())}";

        var uri = new UriBuilder(endpoint) { Query = query };
        using var message = new HttpRequestMessage(HttpMethod.Post, uri.Uri);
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
