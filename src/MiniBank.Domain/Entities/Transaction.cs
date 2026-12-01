namespace MiniBank.Domain.Entities;

public enum TransactionType
{
    Deposit = 1,      // para yatırma
    Withdrawal = 2,   // para çekme
    TransferOut = 3,  // giden transfer
    TransferIn = 4,   // gelen transfer
}

/// <summary>
/// Hesap hareketi. Oluşturulduktan sonra değiştirilmez (immutable): bankacılıkta geçmiş
/// kayıt düzeltilmez, gerekirse ters kayıt atılır. Bu yüzden setter'ların hepsi private.
/// </summary>
public class Transaction
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }

    /// <summary>İşlemden sonraki bakiye (hesap dökümünde gösterilir).</summary>
    public decimal BalanceAfter { get; private set; }

    /// <summary>Transferlerde karşı hesabın numarası; diğer işlemlerde null.</summary>
    public string? CounterpartyAccountNumber { get; private set; }

    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Transaction() { } // EF Core için

    internal Transaction(
        Guid accountId,
        TransactionType type,
        decimal amount,
        decimal balanceAfter,
        string? counterpartyAccountNumber,
        string? description)
    {
        Id = Guid.NewGuid();
        AccountId = accountId;
        Type = type;
        Amount = amount;
        BalanceAfter = balanceAfter;
        CounterpartyAccountNumber = counterpartyAccountNumber;
        Description = description;
        CreatedAt = DateTime.UtcNow;
    }
}
