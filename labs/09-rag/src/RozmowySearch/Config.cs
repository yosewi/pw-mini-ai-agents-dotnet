namespace RozmowySearch;

// Wszystkie ustawienia w jednym miejscu.
public static class Config
{
    // Ollama (domyślny port 11434)
    public const string OllamaUrl = "http://localhost:11434";
    public const string EmbeddingModel = "bge-m3";   // wektory o 1024 wymiarach

    // Redis Stack w Dockerze (domyślny port 6379)
    public const string RedisConnection = "localhost:6379";
    public const string IndexName = "idx:rozmowy";
    public const string KeyPrefix = "rozmowa:";      // klucze: rozmowa:R001, rozmowa:R002, ...

    // Wyszukiwanie: ile najbliższych rozmów zwracać
    public const int TopK = 3;

    // Odpowiedź na pytanie (etap 4)
    public const string ChatModel = "qwen2.5:3b";    // ollama pull qwen2.5:3b

    // Rozmowy o podobieństwie poniżej progu nie trafiają do modelu.
    // Gdy żadna nie przejdzie, od razu "brak informacji".
    // Wartość do dostrojenia: sprawdźcie podobieństwa dla pytania o leasing.
    public const double MinSimilarity = 0.5;
}
