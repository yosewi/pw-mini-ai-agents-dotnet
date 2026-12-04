using System.Runtime.InteropServices;
using NRedisStack;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using NRedisStack.Search.Literals.Enums;
using StackExchange.Redis;

namespace RozmowySearch;

// Zapis rozmów do Redisa i indeks wektorowy (RediSearch z Redis Stack).
//
// Każda rozmowa to jeden HASH pod kluczem "rozmowa:R001" z polami:
//   call_id, date, phone, client_id, client_name, text, embedding
// Indeks "idx:rozmowy" obejmuje wszystkie klucze z prefiksem "rozmowa:".
public class RedisStore
{
    public const string UnknownClientId = "BRAK";

    private readonly IDatabase _db;
    private readonly SearchCommands _ft;

    public RedisStore()
    {
        ConnectionMultiplexer redis;
        try
        {
            redis = ConnectionMultiplexer.Connect(Config.RedisConnection);
        }
        catch (RedisConnectionException ex)
        {
            throw new InvalidOperationException(
                $"Nie można połączyć się z Redisem pod {Config.RedisConnection}. " +
                "Czy kontener działa? Sprawdź: docker ps (ewentualnie: docker start redis)", ex);
        }

        _db = redis.GetDatabase();
        _ft = _db.FT();
    }

    // Usuwa stary indeks razem z danymi i tworzy nowy.
    // dimension = długość wektora z modelu (bge-m3 -> 1024).
    public void RecreateIndex(int dimension)
    {
        try
        {
            _ft.DropIndex(Config.IndexName, dd: true); // dd = usuń też dokumenty
        }
        catch (RedisServerException)
        {
            // indeksu jeszcze nie było - to normalne przy pierwszym uruchomieniu
        }

        var schema = new Schema()
            .AddTagField("call_id")
            .AddTagField("date")
            .AddTagField("phone")
            .AddTagField("client_id")
            .AddTextField("client_name")
            .AddTextField("text")
            .AddVectorField("embedding", Schema.VectorField.VectorAlgo.FLAT,
                new Dictionary<string, object>
                {
                    ["TYPE"] = "FLOAT32",
                    ["DIM"] = dimension,
                    ["DISTANCE_METRIC"] = "COSINE"
                });

        _ft.Create(Config.IndexName,
            new FTCreateParams().On(IndexDataType.HASH).Prefix(Config.KeyPrefix),
            schema);
    }

    public void SaveCall(Call call, float[] embedding)
    {
        _db.HashSet(Config.KeyPrefix + call.CallId, new HashEntry[]
        {
            new("call_id", call.CallId),
            new("date", call.Date),
            new("phone", call.Phone),
            new("client_id", call.ClientId ?? UnknownClientId),
            new("client_name", call.ClientName),
            new("text", call.Transcript),
            new("embedding", ToBytes(embedding))
        });
    }

    // Ile dokumentów jest w indeksie (do sprawdzenia, czy zapis się udał).
    public long CountDocuments() => _ft.Info(Config.IndexName).NumDocs;

    // Redis przechowuje wektor jako surowe bajty FLOAT32.
    public static byte[] ToBytes(float[] vector) =>
        MemoryMarshal.AsBytes(vector.AsSpan()).ToArray();
}
