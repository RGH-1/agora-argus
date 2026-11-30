using System.Net.Http.Json;
using System.Text.Json;

namespace Argus.Web.Services;


/// <summary>Google Gemini over its REST API, with the same settings as Agora's: Llm:ApiKey and Llm:Model.</summary>
public class GeminiClient(HttpClient http, IConfiguration configuration) : ILlmClient
{
    public async Task<string> GenerateJsonAsync(string prompt, object responseSchema, CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Llm:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Llm:ApiKey is missing. Configure it in User Secrets (locally) or as Llm__ApiKey (Docker).");

        var model = configuration["Llm:Model"] ?? "gemini-3.5-flash-lite";
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent");
        request.Headers.Add("x-goog-api-key", apiKey); // in a header, so the key never appears in a logged URL
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            // Structured output: Gemini must answer with JSON that follows the schema.
            generationConfig = new { responseMimeType = "application/json", responseJsonSchema = responseSchema },
        });

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        // { "candidates": [ { "content": { "parts": [ { "text": "..." } ] } } ] }
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var text = document.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0
            && candidates[0].TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts)
            && parts.GetArrayLength() > 0 && parts[0].TryGetProperty("text", out var part)
                ? part.GetString()
                : null;
        return string.IsNullOrWhiteSpace(text) ? throw new InvalidOperationException("The LLM returned no answer.") : text;
    }
}