using System.Security.Cryptography;
using System.Text;

namespace Transaction.Transaction.Features;

public static class TransactionIds
{
    /// <summary>Same user + same Idempotency-Key always yields the same transaction id.</summary>
    public static Guid FromIdempotencyKey(Guid userId, string idempotencyKey)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes($"{userId:N}:transfer:{idempotencyKey}"));
        return new Guid(hash);
    }
}