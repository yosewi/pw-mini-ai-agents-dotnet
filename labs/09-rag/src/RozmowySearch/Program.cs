using RozmowySearch;

Console.OutputEncoding = System.Text.Encoding.UTF8;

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
}
catch (InvalidOperationException ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"BŁĄD: {ex.Message}");
    Console.ResetColor();
    return 1;
}

return 0;
