using MiniBank.Domain.Entities;

namespace MiniBank.Application.Abstractions;

// Application katmanı veritabanını bilmez; sadece bu arayüzleri bilir.
// Gerçek uygulamaları (EF Core + PostgreSQL) Infrastructure katmanındadır.
// Böylece servisler testte sahte (fake) repository ile çalıştırılabilir.

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    void Add(Customer customer);
}

public interface IAccountRepository
{
    Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken ct = default);
    Task<IReadOnlyList<Account>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<bool> NumberExistsAsync(string accountNumber, CancellationToken ct = default);
    void Add(Account account);
}

public interface ITransactionRepository
{
    /// <summary>Bir hesabın hareketleri, en yeniden eskiye, sayfalı.</summary>
    Task<IReadOnlyList<Transaction>> GetByAccountAsync(
        Guid accountId, int page, int pageSize, CancellationToken ct = default);

    void Add(Transaction transaction);
}

/// <summary>
/// Yapılan tüm değişiklikleri tek seferde kaydeder. EF Core'da tek SaveChanges çağrısı
/// zaten tek bir veritabanı transaction'ıdır: ya hepsi yazılır ya hiçbiri.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
