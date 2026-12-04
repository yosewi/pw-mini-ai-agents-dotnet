using System.Text.RegularExpressions;

namespace RozmowySearch;

// Etap 5 (opcjonalny): zawężenie wyszukiwania do klienta albo numeru telefonu.
public static class SearchFilter
{
    public const string None = "*";

    // Zamienia to, co wpisał użytkownik, na warunek RediSearch:
    //   ""                -> "*"                          (bez filtra)
    //   "K001"            -> "@client_id:{K001}"           (wszystkie numery klienta!)
    //   "+48 000 000 102" -> "@phone:{48000000102}"        (numer po normalizacji)
    public static string Parse(string? input, out string description)
    {
        input = input?.Trim() ?? "";

        if (input.Length == 0)
        {
            description = "bez filtra";
            return None;
        }

        if (Regex.IsMatch(input, @"^[Kk]\d+$"))
        {
            var clientId = input.ToUpperInvariant();
            description = $"klient {clientId}";
            return $"@client_id:{{{clientId}}}";
        }

        // Wszystko inne traktujemy jak numer telefonu - ta sama normalizacja co przy wczytywaniu.
        var phone = PhoneNormalizer.Normalize(input);
        description = $"telefon {phone}";
        return $"@phone:{{{phone}}}";
    }
}
