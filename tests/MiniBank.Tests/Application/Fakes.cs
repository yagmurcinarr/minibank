using MiniBank.Application.Abstractions;
using MiniBank.Application.Idempotency;
using MiniBank.Domain.Entities;

namespace MiniBank.Tests.Application;

// Bellek içi sahte repository'ler: servisleri veritabanı olmadan test etmek için.
// Gerçek uygulamaların yerine geçebiliyorlar çünkü servisler sadece arayüzleri biliyor.

internal sealed class FakeAccountRepository : IAccountRepository
{
    public List<Account> Items { get; } = [];

    public Task<Account?> GetByNumberAsync(string n, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(a => a.AccountNumber == n));

    public Task<IReadOnlyList<Account>> GetByCustomerAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Account>>(Items.Where(a => a.CustomerId == id).ToList());

    public Task<bool> NumberExistsAsync(string n, CancellationToken ct = default) =>
        Task.FromResult(Items.Any(a => a.AccountNumber == n));

    public Task<IReadOnlyList<Account>> LockByNumbersAsync(IReadOnlyCollection<string> numbers, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Account>>(Items.Where(a => numbers.Contains(a.AccountNumber)).ToList());

    public void Add(Account account) => Items.Add(account);
}

internal sealed class FakeTransactionRepository : ITransactionRepository
{
    public List<Transaction> Items { get; } = [];

    public Task<IReadOnlyList<Transaction>> GetByAccountAsync(Guid id, int page, int size, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Transaction>>(Items.Where(t => t.AccountId == id)
            .OrderByDescending(t => t.CreatedAt).Skip((page - 1) * size).Take(size).ToList());

    public void Add(Transaction t) => Items.Add(t);
}

internal sealed class FakeIdempotencyStore : IIdempotencyStore
{
    public Dictionary<string, IdempotencyRecord> Items { get; } = [];

    public Task<IdempotencyRecord?> FindAsync(string key, CancellationToken ct = default) =>
        Task.FromResult(Items.GetValueOrDefault(key));

    public void Add(IdempotencyRecord r) => Items[r.Key] = r;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> op, CancellationToken ct = default) =>
        op(ct);
}
