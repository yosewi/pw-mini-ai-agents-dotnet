using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;

namespace RozmowySearch;

// Etap 4: odpowiedź na pytanie na podstawie znalezionych rozmów (to jest "G" w RAG).
public class AnswerGenerator
{
    public const string NoInformation = "Brak informacji w rozmowach.";

    private const string SystemPrompt = """
        Jesteś asystentem, który odpowiada na pytania o rozmowy z klientami.
        Odpowiadaj po polsku, krótko, WYŁĄCZNIE na podstawie podanych rozmów.
        Przy każdej informacji podaj w nawiasie identyfikator rozmowy, np. [R001].
        Jeśli w rozmowach nie ma odpowiedzi, napisz dokładnie: "Brak informacji w rozmowach."
        Niczego nie zgaduj i nie dopisuj od siebie.
        """;

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(Config.OllamaUrl),
        Timeout = TimeSpan.FromMinutes(5)
    };

    public async Task<string> AnswerAsync(string question, IReadOnlyList<SearchResult> results)
    {
        // Odrzucamy słabe dopasowania. Jeśli nic nie zostało, nie pytamy modelu.
        var relevant = results.Where(r => r.Similarity >= Config.MinSimilarity).ToList();
        if (relevant.Count == 0)
            return NoInformation;

        var request = new
        {
            model = Config.ChatModel,
            stream = false,
            options = new { temperature = 0 }, // jak najmniej "kreatywności"
            messages = new[]
            {
                new { role = "system", content = SystemPrompt },
                new { role = "user", content = BuildUserPrompt(question, relevant) }
            }
        };

        var response = await _http.PostAsJsonAsync("/api/chat", request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Ollama zwróciła błąd {(int)response.StatusCode}: {body}\n" +
                $"Czy model jest pobrany? Uruchom: ollama pull {Config.ChatModel}");
        }

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
        return result?.Message.Content.Trim() ?? NoInformation;
    }

    // Rozmowy + pytanie w jednym tekście. Przy każdej rozmowie jej id, data i klient,
    // żeby model mógł wskazać źródło.
    private static string BuildUserPrompt(string question, IEnumerable<SearchResult> results)
    {
        var sb = new StringBuilder("Rozmowy:\n\n");
        foreach (var r in results)
        {
            var client = r.ClientId == RedisStore.UnknownClientId ? "nieznany" : $"{r.ClientName} ({r.ClientId})";
            sb.AppendLine($"[{r.CallId}] data: {r.Date}, klient: {client}");
            sb.AppendLine(r.Text);
            sb.AppendLine();
        }
        sb.AppendLine($"Pytanie: {question}");
        return sb.ToString();
    }

    private record ChatResponse([property: JsonPropertyName("message")] ChatMessage Message);
    private record ChatMessage([property: JsonPropertyName("content")] string Content);
}
