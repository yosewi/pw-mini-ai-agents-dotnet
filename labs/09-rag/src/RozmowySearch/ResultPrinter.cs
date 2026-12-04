namespace RozmowySearch;

// Wypisywanie wyników wyszukiwania w konsoli.
public static class ResultPrinter
{
    private const int MaxLines = 4;        // ile linijek transkrypcji pokazać
    private const int MaxLineLength = 120; // ucinamy bardzo długie wypowiedzi

    public static void Print(IReadOnlyList<SearchResult> results)
    {
        if (results.Count == 0)
        {
            Console.WriteLine("  Brak wyników.");
            return;
        }

        var position = 1;
        foreach (var r in results)
        {
            var client = r.ClientId == RedisStore.UnknownClientId
                ? "klient nieznany"
                : $"{r.ClientName} ({r.ClientId})";

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  {position}. {r.CallId} | {r.Date} | {client} | tel. {r.Phone} | podobieństwo {r.Similarity:0.000}");
            Console.ResetColor();

            foreach (var line in Snippet(r.Text))
                Console.WriteLine($"       {line}");

            Console.WriteLine();
            position++;
        }
    }

    // Fragment transkrypcji: kilka pierwszych wypowiedzi.
    private static IEnumerable<string> Snippet(string text)
    {
        var lines = text.Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        foreach (var line in lines.Take(MaxLines))
            yield return line.Length > MaxLineLength ? line[..MaxLineLength] + "..." : line;

        if (lines.Count > MaxLines)
            yield return $"(... jeszcze {lines.Count - MaxLines} linii)";
    }
}
