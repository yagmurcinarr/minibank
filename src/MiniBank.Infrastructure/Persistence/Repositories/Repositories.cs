using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Application.Idempotency;
using MiniBank.Domain.Entities;
using Npgsql;

namespace MiniBank.Infrastructure.Persistence.Repositories;

// Application'daki arayüzlerin EF Core uygulamaları.

public sealed class CustomerRepository(MiniBankDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Customers.AnyAsync(c => c.Email == email, ct);

    public void Add(Customer customer) => db.Customers.Add(customer);
}

public sealed class AccountRepository(MiniBankDbContext db) : IAccountRepository
{
    public Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken ct = default) =>
        db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, ct);

    public async Task<IReadOnlyList<Account>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        await db.Accounts.AsNoTracking()
            .Where(a => a.CustomerId == customerId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);

    public Task<bool> NumberExistsAsync(string accountNumber, CancellationToken ct = default) =>
        db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber, ct);

    public async Task<IReadOnlyList<Account>> LockByNumbersAsync(
        IReadOnlyCollection<string> accountNumbers, CancellationToken ct = default)
    {
        var numbers = accountNumbers.Distinct().ToArray();
        // FromSql parametreleri güvenli şekilde gönderir (SQL injection olmaz).
        // xmin ayrıca seçilir: EF onu Version alanı olarak okur.
        return await db.Accounts
            .FromSql($"""
                SELECT *, xmin FROM accounts
                WHERE "AccountNumber" = ANY({numbers})
                ORDER BY "AccountNumber"
                FOR UPDATE
                """)
            .ToListAsync(ct);
    }

    public void Add(Account account) => db.Accounts.Add(account);
}

public sealed class TransactionRepository(MiniBankDbContext db) : ITransactionRepository
{
    public async Task<IReadOnlyList<Transaction>> GetByAccountAsync(
        Guid accountId, int page, int pageSize, CancellationToken ct = default) =>
        await db.Transactions.AsNoTracking() // sadece okuma: değişiklik takibi gereksiz, daha hızlı
            .Where(t => t.AccountId == accountId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public void Add(Transaction transaction) => db.Transactions.Add(transaction);
}

public sealed class IdempotencyStore(MiniBankDbContext db) : IIdempotencyStore
{
    public Task<IdempotencyRecord?> FindAsync(string key, CancellationToken ct = default) =>
        db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, ct);

    public void Add(IdempotencyRecord record) => db.IdempotencyRecords.Add(record);
}

public sealed class UnitOfWork(MiniBankDbContext db) : IUnitOfWork
{
    private const int MaxAttempts = 3;

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        // Transaction içindeysek hatayı olduğu gibi bırak: tekrar deneme kararını
        // ExecuteInTransactionAsync verir.
        if (db.Database.CurrentTransaction is not null)
        {
            await db.SaveChangesAsync(ct);
            return;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (IsConflict(ex))
        {
            throw new ConflictException("Kayıt aynı anda başka bir işlemle değişti veya zaten var.");
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            try
            {
                var result = await operation(ct);
                await tx.CommitAsync(ct);
                return result;
            }
            catch (Exception ex) when (IsConflict(ex))
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear(); // yarım kalan değişiklikleri unut, baştan oku

                if (attempt >= MaxAttempts)
                    throw new ConflictException("İşlem yoğunluk nedeniyle tamamlanamadı, lütfen tekrar deneyin.");

                // Kısa ve rastgele bekleme: çakışan istekler aynı anda yeniden denemesin
                await Task.Delay(Random.Shared.Next(20, 60) * attempt, ct);
            }
            // Diğer hatalar (yetersiz bakiye vb.) tekrar denenmez; using bloğu transaction'ı geri alır.
        }
    }

    /// <summary>Tekrar denendiğinde düzelebilecek geçici çakışma mı?</summary>
    private static bool IsConflict(Exception ex) => ex switch
    {
        DbUpdateConcurrencyException => true, // xmin uyuşmadı
        DbUpdateException { InnerException: PostgresException pg } => IsConflictCode(pg.SqlState),
        PostgresException pg => IsConflictCode(pg.SqlState),
        _ => false,
    };

    private static bool IsConflictCode(string sqlState) => sqlState is
        PostgresErrorCodes.SerializationFailure or // 40001
        PostgresErrorCodes.DeadlockDetected or     // 40P01
        PostgresErrorCodes.UniqueViolation;        // 23505: aynı anahtar aynı anda eklendi
}
