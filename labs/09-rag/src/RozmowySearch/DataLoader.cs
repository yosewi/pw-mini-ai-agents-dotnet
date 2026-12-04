using System.Text;

namespace RozmowySearch;

public class CallData
{
    public Dictionary<string, Client> ClientsById { get; } = new();
    public Dictionary<string, string> ClientIdByPhone { get; } = new(); // znormalizowany numer -> client_id
    public List<Call> Calls { get; } = new();
}

public static class DataLoader
{
    public static CallData Load(string dataDir)
    {
        var data = new CallData();

        // klienci.csv: client_id,name
        foreach (var c in ReadCsv(Path.Combine(dataDir, "klienci.csv")))
            data.ClientsById[c[0]] = new Client(c[0], c[1]);

        // telefony.csv: client_id,phone
        foreach (var c in ReadCsv(Path.Combine(dataDir, "telefony.csv")))
            data.ClientIdByPhone[PhoneNormalizer.Normalize(c[1])] = c[0];

        // rozmowy.csv: call_id,date,phone,transcript_file
        foreach (var c in ReadCsv(Path.Combine(dataDir, "rozmowy.csv")))
        {
            var phone = PhoneNormalizer.Normalize(c[2]);
            data.ClientIdByPhone.TryGetValue(phone, out var clientId);
            var clientName = clientId != null && data.ClientsById.TryGetValue(clientId, out var client)
                ? client.Name
                : "nieznany";

            var transcriptPath = Path.Combine(dataDir, c[3]);
            var transcript = File.ReadAllText(transcriptPath, Encoding.UTF8).Trim();

            data.Calls.Add(new Call(c[0], c[1], c[2], phone, clientId, clientName, transcript));
        }

        return data;
    }

    // Prosty parser CSV: przecinek jako separator, pierwszy wiersz to nagłówek.
    // Wystarcza dla tych danych (brak cudzysłowów i przecinków w wartościach).
    private static IEnumerable<string[]> ReadCsv(string path) =>
        File.ReadAllLines(path, Encoding.UTF8)
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(',').Select(v => v.Trim()).ToArray());
}
