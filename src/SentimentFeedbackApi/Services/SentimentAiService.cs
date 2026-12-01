using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SentimentFeedbackApi.DTOs;

namespace SentimentFeedbackApi.Services;

public class SentimentAiService : ISentimentAiService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<SentimentAiService> _logger;

    public SentimentAiService(HttpClient http, IConfiguration config, ILogger<SentimentAiService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async Task<AnalyzeResultDto> AnalyzeFeedbackAsync(string message)
    {
        var systemPrompt =
            "You are a sentiment analysis assistant for HR and customer feedback. " +
            "Respond ONLY with valid JSON (no markdown) using this shape: " +
            "{\"sentiment\":\"Positive|Neutral|Negative\",\"topics\":[\"topic1\",\"topic2\"],\"summary\":\"one short sentence\"}.";

        var userPrompt = $"Analyze this feedback:\n{message}";
        var content = await CallLlmAsync(systemPrompt, userPrompt);
        return ParseAnalysis(content);
    }

    public async Task<string> GenerateExecutiveSummaryAsync(IEnumerable<FeedbackEntryDto> entries)
    {
        var snapshot = entries.Select(e =>
            $"- [{e.Sentiment}] {e.SubmitterName}: {e.Message} (topics: {string.Join(", ", e.Topics)})");

        var systemPrompt =
            "You are an executive briefing assistant. Write a concise management summary " +
            "(3-5 sentences) covering overall sentiment, key topics, and recommended actions.";

        var userPrompt = "Feedback batch:\n" + string.Join("\n", snapshot);
        return await CallLlmAsync(systemPrompt, userPrompt);
    }

    private async Task<string> CallLlmAsync(string systemPrompt, string userPrompt)
    {
        var groqKey = _config["Groq:ApiKey"];
        var model = _config["Groq:Model"] ?? "openai/gpt-oss-20b";
        var ollamaUrl = _config["Ollama:BaseUrl"] ?? "http://127.0.0.1:11434";
        var ollamaModel = _config["Ollama:Model"] ?? "llama3";

        if (!string.IsNullOrWhiteSpace(groqKey))
        {
            return await CallGroqAsync(groqKey, model, systemPrompt, userPrompt);
        }

        _logger.LogWarning("Groq:ApiKey missing — falling back to local Ollama at {Url}", ollamaUrl);
        return await CallOllamaAsync(ollamaUrl, ollamaModel, systemPrompt, userPrompt);
    }

    private async Task<string> CallGroqAsync(string apiKey, string model, string systemPrompt, string userPrompt)
    {
        const int maxAttempts = 3;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model,
                temperature = 0.2,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            };

            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new InvalidOperationException(
                    "Groq returned 401. The API key was not loaded from user-secrets. " +
                    "From the API project folder run: dotnet user-secrets list");
            }

            // Free-tier rate limit. Wait 1s, then 2s, then stop.
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < maxAttempts)
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                _logger.LogWarning("Groq returned 429. Retry {Attempt} in {Seconds}s.", attempt, delay.TotalSeconds);
                await Task.Delay(delay);
                continue;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Groq API error {(int)response.StatusCode}: {body}");
            }

            var result = JsonSerializer.Deserialize<ChatResponse>(body, JsonOptions());
            return result?.Choices?.FirstOrDefault()?.Message?.Content
                   ?? throw new InvalidOperationException("Groq returned an empty response.");
        }

        throw new InvalidOperationException("Groq rate limit persisted after retries.");
    }

    private async Task<string> CallOllamaAsync(string baseUrl, string model, string systemPrompt, string userPrompt)
    {
        var url = $"{baseUrl.TrimEnd('/')}/api/chat";
        var payload = new
        {
            model,
            stream = false,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        var json = JsonSerializer.Serialize(payload);
        using var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsync(url, httpContent);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"Ollama connection refused at {baseUrl}. Start it with 'ollama serve', or set Groq:ApiKey with user-secrets.",
                ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Ollama error {(int)response.StatusCode}. Start Ollama with 'ollama serve' or set Groq:ApiKey. Details: {body}");
            }

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var message) &&
                message.TryGetProperty("content", out var content))
            {
                return content.GetString() ?? string.Empty;
            }
        }

        throw new InvalidOperationException("Ollama returned an unexpected payload.");
    }

    private static AnalyzeResultDto ParseAnalysis(string content)
    {
        var json = ExtractJsonObject(content);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var sentiment = root.TryGetProperty("sentiment", out var s)
            ? NormalizeSentiment(s.GetString())
            : "Neutral";

        var topics = new List<string>();
        if (root.TryGetProperty("topics", out var topicsEl) && topicsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in topicsEl.EnumerateArray())
            {
                var topic = item.GetString();
                if (!string.IsNullOrWhiteSpace(topic))
                {
                    topics.Add(topic);
                }
            }
        }

        var summary = root.TryGetProperty("summary", out var sum)
            ? sum.GetString() ?? string.Empty
            : content.Trim();

        return new AnalyzeResultDto
        {
            Sentiment = sentiment,
            Topics = topics,
            Summary = summary
        };
    }

    private static string ExtractJsonObject(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start >= 0 && end > start)
        {
            return content[start..(end + 1)];
        }

        // Model returned plain text — wrap into a neutral JSON shape.
        var escaped = content.Replace("\\", "\\\\").Replace("\"", "\\\"");
        return $"{{\"sentiment\":\"Neutral\",\"topics\":[],\"summary\":\"{escaped}\"}}";
    }

    private static string NormalizeSentiment(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Neutral";
        }

        var v = value.Trim();
        if (v.Contains("pos", StringComparison.OrdinalIgnoreCase)) return "Positive";
        if (v.Contains("neg", StringComparison.OrdinalIgnoreCase)) return "Negative";
        return "Neutral";
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class ChatResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice>? Choices { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; set; }
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
