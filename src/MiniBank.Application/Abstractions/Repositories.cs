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

    /// <summary>
    /// Hesapları okur ve satırları kilitler (SELECT ... FOR UPDATE). Transaction bitene kadar
    /// başka bir istek bu hesapları değiştiremez, sırada bekler. Kilitler hesap numarası sırasıyla
    /// alınır: A→B ve B→A transferleri aynı anda gelse de birbirini bekleyip kilitlenmez (deadlock).
    /// Sadece ExecuteInTransactionAsync içinde çağrılmalı.
    /// </summary>
    Task<IReadOnlyList<Account>> LockByNumbersAsync(IReadOnlyCollection<string> accountNumbers,
        CancellationToken ct = default);
    void Add(Account account);
}

public interface ITransactionRepository
{
    /// <summary>Bir hesabın hareketleri, en yeniden eskiye, sayfalı.</summary>
    Task<IReadOnlyList<Transaction>> GetByAccountAsync(
        Guid accountId, int page, int pageSize, CancellationToken ct = default);

    void Add(Transaction transaction);
}

/// <summary>Değişiklikleri kaydetme ve veritabanı transaction'ı yönetimi.</summary>
public interface IUnitOfWork
{
    /// <summary>Takip edilen değişiklikleri yazar (tek SaveChanges = atomik).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// İşlemi bir veritabanı transaction'ı içinde çalıştırır: hata olursa her şey geri alınır.
    /// Geçici çakışmalarda (deadlock, eşzamanlı güncelleme) işlemi baştan birkaç kez tekrar dener.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation,
        CancellationToken ct = default);
}
