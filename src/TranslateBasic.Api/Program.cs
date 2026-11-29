using System.Net.Http.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient<AzureTranslator>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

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

        var builder = new UriBuilder(endpoint) { Query = query };
        using var message = new HttpRequestMessage(HttpMethod.Post, builder.Uri);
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
