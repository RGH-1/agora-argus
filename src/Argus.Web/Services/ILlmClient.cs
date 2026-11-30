using System.Net.Http.Json;
using System.Text.Json;

namespace Argus.Web.Services;

/// <summary>Asks an LLM for a JSON answer that follows a schema (§4.4). Throws when the key is missing or the call fails.</summary>
public interface ILlmClient
{
    Task<string> GenerateJsonAsync(string prompt, object responseSchema, CancellationToken cancellationToken = default);
}