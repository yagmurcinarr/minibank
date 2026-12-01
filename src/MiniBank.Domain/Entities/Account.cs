using MiniBank.Domain.Exceptions;

namespace MiniBank.Domain.Entities;

/// <summary>
/// Banka hesabı. Bakiye dışarıdan doğrudan değiştirilemez (private set); sadece
/// Deposit / Withdraw / TransferTo metotlarıyla, kurallar kontrol edilerek değişir.
/// Böylece "bakiye eksiye düşmez" gibi kurallar tek bir yerde garanti altına alınır.
/// </summary>
public class Account
{
    public const string DefaultCurrency = "TRY";

    public Guid Id { get; private set; }
    public string AccountNumber { get; private set; } = null!;
    public Guid CustomerId { get; private set; }
    public string Currency { get; private set; } = DefaultCurrency;

    /// <summary>Para her zaman decimal: double, 0.1 + 0.2 gibi işlemlerde kuruş kaybettirir.</summary>
    public decimal Balance { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Eşzamanlılık belirteci (PostgreSQL'de xmin). Aynı hesabı iki istek aynı anda
    /// güncellemeye çalışırsa ikincisi hata alır; böylece bakiye üzerine yazılmaz.
    /// </summary>
    public uint Version { get; private set; }

    private Account() { } // EF Core için

    public static Account Open(Guid customerId, string accountNumber, string currency = DefaultCurrency)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            throw new ValidationException("Hesap numarası boş olamaz.");

        return new Account
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            AccountNumber = accountNumber,
            Currency = currency.ToUpperInvariant(),
            Balance = 0m,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public Transaction Deposit(decimal amount, string? description = null)
    {
        EnsureValidAmount(amount);
        Balance += amount;
        return new Transaction(Id, TransactionType.Deposit, amount, Balance, null, description);
    }

    public Transaction Withdraw(decimal amount, string? description = null)
    {
        EnsureValidAmount(amount);
        EnsureSufficientFunds(amount);
        Balance -= amount;
        return new Transaction(Id, TransactionType.Withdrawal, amount, Balance, null, description);
    }

    /// <summary>
    /// Bu hesaptan hedef hesaba para gönderir ve iki hareket kaydı döner (giden + gelen).
    /// İkisinin birlikte kaydedilmesi (ya hepsi ya hiçbiri) servis katmanında transaction ile sağlanır.
    /// </summary>
    public (Transaction Outgoing, Transaction Incoming) TransferTo(
        Account target, decimal amount, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Id == Id)
            throw new SameAccountTransferException();
        if (target.Currency != Currency)
            throw new CurrencyMismatchException(Currency, target.Currency);

        EnsureValidAmount(amount);
        EnsureSufficientFunds(amount);

        Balance -= amount;
        target.Balance += amount;

        var outgoing = new Transaction(
            Id, TransactionType.TransferOut, amount, Balance, target.AccountNumber, description);
        var incoming = new Transaction(
            target.Id, TransactionType.TransferIn, amount, target.Balance, AccountNumber, description);
        return (outgoing, incoming);
    }

    private static void EnsureValidAmount(decimal amount)
    {
        if (amount <= 0)
            throw new InvalidAmountException("Tutar sıfırdan büyük olmalı.");
        if (decimal.Round(amount, 2) != amount)
            throw new InvalidAmountException("Tutar en fazla 2 ondalık basamak (kuruş) içerebilir.");
    }

    private void EnsureSufficientFunds(decimal amount)
    {
        if (amount > Balance)
            throw new InsufficientFundsException(Balance, amount);
    }
}
