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
}
