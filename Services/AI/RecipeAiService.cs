using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace RecipeBox.Services.Ai;

public class GoogleAiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-3.5-flash-lite";
}

public class RecipeAiService : IRecipeAiService
{
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    private readonly HttpClient _httpClient;
    private readonly GoogleAiOptions _options;
    private readonly ILogger<RecipeAiService> _logger;

    public RecipeAiService(
        HttpClient httpClient,
        IOptions<GoogleAiOptions> options,
        ILogger<RecipeAiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.Timeout = TimeSpan.FromSeconds(20);
    }

    public async Task<AiSuggestResponse> SuggestAsync(
        string? title,
        string? ingredients,
        IReadOnlyList<CategoryOptionDto> existingCategories,
        CancellationToken cancellationToken = default)
    {
        var response = new AiSuggestResponse();

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogWarning("GoogleAI:ApiKey nu este configurată.");
            response.Warning = "Cheia AI nu este configurată. Poți adăuga manual tag-urile și categoria.";
            return response;
        }
        
        var categoriesJson = JsonSerializer.Serialize(existingCategories);
        var prompt =
            "Ești un asistent pentru o aplicație de rețete. Analizează rețeta și propune EXACT:\n" +
            "- 2 sau 3 tag-uri scurte (ex: \"vegetarian\", \"fără gluten\", \"rapid\", \"mic dejun\"), fără #\n" +
            "- 2 sau 3 categorii DOAR din lista existentă primită mai jos (folosește Id-urile exacte din listă).\n\n" +
            $"Titlu: {title ?? string.Empty}\n" +
            $"Ingrediente: {ingredients ?? string.Empty}\n" +
            $"Categorii existente: {categoriesJson}\n\n" +
            "Răspunde DOAR cu JSON valid, fără text suplimentar și fără markdown, în formatul:\n" +
            "{\"tags\":[\"tag1\",\"tag2\"],\"categoryIds\":[1,2]}";

        var payload = new GoogleAiRequest
        {
            Contents =
            [
                new GoogleAiContent
                {
                    Parts = [new GoogleAiPart { Text = prompt }]
                }
            ],
            GenerationConfig = new GoogleAiGenerationConfig
            {
                ResponseMimeType = "application/json",
                MaxOutputTokens = 1024
            }
        };

        var requestUrl = $"{BaseUrl}{_options.Model}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        request.Headers.Add("x-goog-api-key", _options.ApiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        try
        {
            _logger.LogInformation("Trimitem cererea de sugestii AI către Google AI API.");
            using var httpResponse = await _httpClient.SendAsync(request, cancellationToken);
            var rawBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Eroare Google AI API: {StatusCode} {Body}", httpResponse.StatusCode, rawBody);
                response.Warning = "Serviciul AI nu a răspuns momentan. Poți selecta manual tag-urile și categoria.";
                return response;
            }

            var googleResponse = JsonSerializer.Deserialize<GoogleAiResponse>(rawBody);
            var modelText = googleResponse?
                .Candidates?
                .FirstOrDefault()?
                .Content?
                .Parts?
                .FirstOrDefault()?
                .Text;

            if (string.IsNullOrWhiteSpace(modelText))
            {
                response.Warning = "Răspunsul AI a fost gol.";
                return response;
            }

            var cleanedJson = CleanJsonResponse(modelText);
            var parsed = JsonSerializer.Deserialize<AiModelSuggestionPayload>(cleanedJson);
            if (parsed is null)
            {
                response.Warning = "Răspunsul AI nu a putut fi interpretat.";
                return response;
            }

            response.SuggestedTags = (parsed.Tags ?? [])
                .Select(t => t?.Trim().ToLowerInvariant())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t!.TrimStart('#'))
                .Distinct()
                .Take(3)
                .ToList();

            var allowedCategories = existingCategories.ToDictionary(c => c.Id);
            var requestedIds = (parsed.CategoryIds ?? [])
                .Distinct()
                .Take(3);

            foreach (var id in requestedIds)
            {
                if (allowedCategories.TryGetValue(id, out var category))
                {
                    response.SuggestedCategories.Add(category);
                }
            }

            return response;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout la cererea către Google AI API.");
            response.Warning = "Cererea către AI a expirat.";
            return response;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON invalid primit de la Google AI API.");
            response.Warning = "Format invalid primit de la AI.";
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eroare neașteptată la apelul Google AI API.");
            response.Warning = "Nu am putut obține sugestii AI acum.";
            return response;
        }
    }

    private static string CleanJsonResponse(string raw)
    {
        var cleaned = raw.Trim();
        if (cleaned.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[7..];
        else if (cleaned.StartsWith("```"))
            cleaned = cleaned[3..];

        if (cleaned.EndsWith("```"))
            cleaned = cleaned[..^3];

        return cleaned.Trim();
    }

    private sealed class AiModelSuggestionPayload
    {
        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }

        [JsonPropertyName("categoryIds")]
        public List<int>? CategoryIds { get; set; }
    }

    private sealed class GoogleAiRequest
    {
        [JsonPropertyName("contents")]
        public List<GoogleAiContent> Contents { get; set; } = [];

        [JsonPropertyName("generationConfig")]
        public GoogleAiGenerationConfig? GenerationConfig { get; set; }
    }

    private sealed class GoogleAiContent
    {
        [JsonPropertyName("parts")]
        public List<GoogleAiPart> Parts { get; set; } = [];
    }

    private sealed class GoogleAiPart
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    private sealed class GoogleAiGenerationConfig
    {
        [JsonPropertyName("responseMimeType")]
        public string? ResponseMimeType { get; set; }

        [JsonPropertyName("maxOutputTokens")]
        public int MaxOutputTokens { get; set; } = 1024;
    }

    private sealed class GoogleAiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GoogleAiCandidate>? Candidates { get; set; }
    }

    private sealed class GoogleAiCandidate
    {
        [JsonPropertyName("content")]
        public GoogleAiContent? Content { get; set; }
    }
}