using Microsoft.EntityFrameworkCore;
using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Domain.Entities;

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

public sealed class UnitOfWork(MiniBankDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hesap biz okuduktan sonra başka bir istek tarafından değiştirildi (xmin uyuşmadı)
            throw new ConflictException("Hesap aynı anda başka bir işlemle güncellendi, lütfen tekrar deneyin.");
        }
    }
}
