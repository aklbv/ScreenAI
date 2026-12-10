using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScreenAI.Services;

public sealed class GeminiService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

    private const string SystemInstruction =
        "Ты — ScreenAI, быстрый ассистент анализа содержимого экрана. " +
        "Отвечай строго на русском языке, кратко, структурированно и по делу. " +
        "Распознавай текст на экране, анализируй тестовые вопросы и варианты ответов (указывай верный вариант и короткое пояснение), " +
        "решай математические задачи с ключевыми шагами и объясняй программный код/ошибки. " +
        "Не выдумывай текст, который не читается на изображении.";

    public async Task<string> AnalyzeScreenAsync(string apiKey, string modelName, byte[] jpegBytes, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("API-ключ Gemini не задан. Укажите ключ в главном окне ScreenAI.");

        string model = string.IsNullOrWhiteSpace(modelName) ? "gemini-2.5-flash" : modelName.Trim();
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(apiKey.Trim())}";

        var payload = new
        {
            system_instruction = new { parts = new[] { new { text = SystemInstruction } } },
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = "Проанализируй содержимое этого снимка экрана и дай краткий, точный ответ на русском языке." },
                        new { inline_data = new { mime_type = "image/jpeg", data = Convert.ToBase64String(jpegBytes) } }
                    }
                }
            }
        };

        var jsonOptions = new JsonSerializerOptions
{
    NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
};
string jsonBody = JsonSerializer.Serialize(payload, jsonOptions);
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
        };

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException("Нет подключения к интернету или сервер Gemini недоступен.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("Превышено время ожидания ответа от Gemini API.", ex);
        }

        using (response)
        {
            string rawResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw MapHttpError(response.StatusCode, rawResponse);

            return ExtractTextFromResponse(rawResponse);
        }
    }

    public async Task<(bool ok, string message)> ValidateKeyAsync(string apiKey, string modelName)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return (false, "Введите Gemini API Key.");

        string model = string.IsNullOrWhiteSpace(modelName) ? "gemini-2.5-flash" : modelName.Trim();
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}?key={Uri.EscapeDataString(apiKey.Trim())}";

        try
        {
            using var resp = await Http.GetAsync(url);
            if (resp.IsSuccessStatusCode)
                return (true, $"Подключено к модели {model}");

            string body = await resp.Content.ReadAsStringAsync();
            return (false, MapHttpError(resp.StatusCode, body).Message);
        }
        catch (HttpRequestException)
        {
            return (false, "Нет соединения с интернетом.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static Exception MapHttpError(HttpStatusCode statusCode, string rawBody)
    {
        if (statusCode == HttpStatusCode.TooManyRequests)
            return new InvalidOperationException("Исчерпан бесплатный лимит запросов (HTTP 429). Подождите немного или проверьте квоту в Google AI Studio.");

        if (statusCode == HttpStatusCode.BadRequest || statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
        {
            if (rawBody.Contains("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase) || statusCode == HttpStatusCode.Unauthorized)
                return new InvalidOperationException("Неверный Gemini API Key. Проверьте ключ в настройках.");
        }

        if (statusCode == HttpStatusCode.NotFound)
            return new InvalidOperationException("Указанная модель Gemini недоступна. Попробуйте модель gemini-2.5-flash.");

        if ((int)statusCode >= 500)
            return new InvalidOperationException($"Сервер Gemini временно недоступен (HTTP {(int)statusCode}).");

        return new InvalidOperationException($"Ошибка Gemini API (HTTP {(int)statusCode}).");
    }

    private static string ExtractTextFromResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new InvalidOperationException("Модель не вернула ответ для данного изображения.");

        var firstCandidate = candidates[0];
        if (!firstCandidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.GetArrayLength() == 0)
            throw new InvalidOperationException("Не удалось распознать содержимое на изображении.");

        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var textProp))
                sb.Append(textProp.GetString());
        }

        string result = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(result))
            throw new InvalidOperationException("Получен пустой ответ от модели.");

        return result;
    }
}
