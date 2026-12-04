namespace RozmowySearch;

public record Client(string ClientId, string Name);

public record Call(
    string CallId,
    string Date,
    string RawPhone,        // numer tak, jak był zapisany w pliku
    string Phone,           // numer po normalizacji, np. 48000000101
    string? ClientId,       // null, gdy numer nie jest przypisany do klienta
    string ClientName,      // "nieznany", gdy brak klienta
    string Transcript);

// Jeden wynik wyszukiwania z Redisa.
public record SearchResult(
    string CallId,
    string Date,
    string Phone,
    string ClientId,
    string ClientName,
    string Text,
    double Distance)        // odległość cosinusowa: im mniejsza, tym lepiej
{
    // Podobieństwo cosinusowe (1 = identyczne) - czytelniejsze do wyświetlania
    public double Similarity => 1 - Distance;
}
