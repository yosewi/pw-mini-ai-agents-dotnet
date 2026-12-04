using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RozmowySearch;

// Zamienia tekst na wektor (embedding) przez lokalną Ollamę.
// To samo API co w lab 07: POST /api/embed
public class OllamaEmbedder
{
    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(Config.OllamaUrl),
        Timeout = TimeSpan.FromMinutes(5) // pierwsze wywołanie ładuje model do pamięci
    };

    // Jeden tekst -> jeden wektor
    public async Task<float[]> EmbedAsync(string text) =>
        (await EmbedManyAsync(new[] { text }))[0];

    // Wiele tekstów naraz -> lista wektorów (w tej samej kolejności)
    public async Task<List<float[]>> EmbedManyAsync(IReadOnlyList<string> texts)
    {
        var request = new { model = Config.EmbeddingModel, input = texts };

        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync("/api/embed", request);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"Nie można połączyć się z Ollamą pod {Config.OllamaUrl}. Czy Ollama jest uruchomiona?", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Ollama zwróciła błąd {(int)response.StatusCode}: {body}\n" +
                $"Czy model jest pobrany? Uruchom: ollama pull {Config.EmbeddingModel}");
        }

        var result = await response.Content.ReadFromJsonAsync<EmbedResponse>()
                     ?? throw new InvalidOperationException("Pusta odpowiedź z Ollamy.");

        // Ollama zwraca double, Redis przechowuje FLOAT32 -> konwersja na float
        return result.Embeddings.Select(e => e.Select(x => (float)x).ToArray()).ToList();
    }

    private record EmbedResponse([property: JsonPropertyName("embeddings")] List<double[]> Embeddings);
}
