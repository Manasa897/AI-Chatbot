using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

public interface ILlmClient
{
    Task<string> AskAsync(string userMessage);
}

// ---------- OpenAI / Azure OpenAI (chat completions-compatible) ----------
public sealed class OpenAiClient : ILlmClient
{
    private readonly HttpClient _http = new();
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _endpoint;
    private readonly List<Message> _history;

    public OpenAiClient(string apiKey, string model, string? endpoint = null, List<Message>? seedHistory = null)
    {
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _model = model ?? throw new ArgumentNullException(nameof(model));
        // Endpoint examples:
        //  - OpenAI:       https://api.openai.com/v1/chat/completions
        //  - Azure OpenAI: https://{resource}.openai.azure.com/openai/deployments/{deployment}/chat/completions?api-version=2024-02-15-preview
        _endpoint = endpoint ?? "https://api.openai.com/v1/chat/completions";
        _history = seedHistory ?? new List<Message>
        {
            new("system", "You are a concise, helpful software assistant. Keep answers short unless code is requested.")
        };

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
    }

    public async Task<string> AskAsync(string userMessage)
    {
        _history.Add(new("user", userMessage));

        var payload = new
        {
            model = _model,
            messages = _history,
            temperature = 0.7
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();

        using var stream = await res.Content.ReadAsStreamAsync();
        var data = await JsonSerializer.DeserializeAsync<ChatCompletionResponse>(stream);

        var reply = data?.choices?.FirstOrDefault()?.message?.content?.Trim() ?? "(no reply)";
        _history.Add(new("assistant", reply));
        return reply;
    }

    // --- minimal response DTOs ---
    public record Message(string role, string content);
    public record ChatCompletionResponse([property: JsonPropertyName("choices")] List<Choice> choices);
    public record Choice([property: JsonPropertyName("message")] Message message);
}

// ---------- Local LLM via Ollama ----------
public sealed class OllamaClient : ILlmClient
{
    private readonly HttpClient _http = new();
    private readonly string _model;
    private readonly string _endpoint;
    private readonly List<OMessage> _history;

    public OllamaClient(string model = "llama3", string endpoint = "http://localhost:11434/api/chat", List<OMessage>? seed = null)
    {
        _model = model;
        _endpoint = endpoint;
        _history = seed ?? new List<OMessage> { new("system", "You are a concise, helpful software assistant.") };
    }

    public async Task<string> AskAsync(string userMessage)
    {
        _history.Add(new("user", userMessage));
        var payload = new
        {
            model = _model,
            messages = _history,
            stream = false
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();

        using var s = await res.Content.ReadAsStreamAsync();
        var r = await JsonSerializer.DeserializeAsync<OllamaResponse>(s);

        var reply = r?.message?.content?.Trim() ?? "(no reply)";
        _history.Add(new("assistant", reply));
        return reply;
    }

    public record OMessage(string role, string content);
    public record OllamaResponse([property: JsonPropertyName("message")] OMessage message);
}
