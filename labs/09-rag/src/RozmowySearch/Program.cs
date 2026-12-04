using RozmowySearch;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8; // polskie znaki w pytaniach

try
{
    // ===== Etap 1: wczytanie danych i normalizacja numerów =====
    var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
    var data = DataLoader.Load(dataDir);

    Console.WriteLine($"Klienci: {data.ClientsById.Count}, numery: {data.ClientIdByPhone.Count}, rozmowy: {data.Calls.Count}");
    foreach (var call in data.Calls)
        Console.WriteLine($"  {call.CallId} | {call.Date} | {call.RawPhone,-18} -> {call.Phone} | {call.ClientId ?? "-",-4} {call.ClientName}");
    Console.WriteLine();

    // ===== Etap 2: embeddingi (Ollama, bge-m3) i zapis do Redisa =====
    // Jedna rozmowa = jeden fragment (chunk). Transkrypcje są krótkie,
    // więc nie dzielimy ich na mniejsze kawałki.
    Console.WriteLine($"Liczę embeddingi modelem {Config.EmbeddingModel}...");
    var embedder = new OllamaEmbedder();
    var vectors = await embedder.EmbedManyAsync(data.Calls.Select(c => c.Transcript).ToList());
    var dimension = vectors[0].Length;
    Console.WriteLine($"  gotowe: {vectors.Count} wektorów, każdy ma {dimension} liczb");

    Console.WriteLine("Zapisuję do Redisa...");
    var store = new RedisStore();
    store.RecreateIndex(dimension);
    for (var i = 0; i < data.Calls.Count; i++)
        store.SaveCall(data.Calls[i], vectors[i]);

    // Redis indeksuje w tle - chwila na dokończenie
    await Task.Delay(500);
    Console.WriteLine($"  w indeksie {Config.IndexName}: {store.CountDocuments()} rozmów");
    Console.WriteLine();

    // ===== Etap 3: wyszukiwanie rozmów według treści =====
    // Pytanie -> wektor (ten sam model co rozmowy!) -> KNN w Redisie.
    // Pytanie można podać w argumencie: dotnet run -- "Kto zgłaszał opóźnienie dostawy?"
    // Bez argumentu program pyta w pętli; pusta linia kończy.
    var generator = new AnswerGenerator();

    async Task SearchAndPrint(string question, string filterInput = "")
    {
        // ===== Etap 5: opcjonalny filtr po kliencie (K001) albo numerze telefonu =====
        var filter = SearchFilter.Parse(filterInput, out var filterDescription);

        var queryVector = await embedder.EmbedAsync(question);
        var results = store.Search(queryVector, topK: Config.TopK, filter: filter);
        Console.WriteLine($"Wyniki dla: \"{question}\" ({filterDescription})");
        ResultPrinter.Print(results);

        // ===== Etap 4: odpowiedź modelu na podstawie znalezionych rozmów =====
        var answer = await generator.AnswerAsync(question, results);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Odpowiedź: {answer}");
        Console.ResetColor();
        Console.WriteLine();
    }

    if (args.Length > 0)
    {
        await SearchAndPrint(string.Join(" ", args));
    }
    else
    {
        while (true)
        {
            Console.Write("Pytanie (Enter = koniec): ");
            var question = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(question))
                break;

            Console.Write("Filtr - numer klienta (np. K001) lub telefonu (Enter = bez filtra): ");
            var filterInput = Console.ReadLine() ?? "";

            await SearchAndPrint(question, filterInput);
        }
    }
}
catch (InvalidOperationException ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"BŁĄD: {ex.Message}");
    Console.ResetColor();
    return 1;
}

return 0;
