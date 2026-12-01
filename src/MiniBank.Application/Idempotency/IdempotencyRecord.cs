using System.Security.Cryptography;
using System.Text;

namespace MiniBank.Application.Idempotency;

/// <summary>
/// Mükerrer işlem kaydı. İstemci her transferde benzersiz bir "Idempotency-Key" başlığı gönderir;
/// ağ hatası yüzünden aynı istek tekrar gelirse işlem ikinci kez yapılmaz, ilk cevap döner.
/// </summary>
public sealed class IdempotencyRecord
{
    public string Key { get; private set; } = null!;

    /// <summary>İsteğin parmak izi: aynı anahtar farklı içerikle gelirse reddedilir.</summary>
    public string RequestHash { get; private set; } = null!;

    public string ResponseJson { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private IdempotencyRecord() { } // EF Core için

    public IdempotencyRecord(string key, string requestHash, string responseJson)
    {
        Key = key;
        RequestHash = requestHash;
        ResponseJson = responseJson;
        CreatedAt = DateTime.UtcNow;
    }

    public static string Hash(params object?[] parts) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('|', parts))));
}

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> FindAsync(string key, CancellationToken ct = default);
    void Add(IdempotencyRecord record);
}
