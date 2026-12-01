using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Application.Dtos;
using MiniBank.Domain.Entities;

namespace MiniBank.Application.Services;

/// <summary>Hesap açma, bakiye, para yatırma/çekme ve hesap dökümü.</summary>
public sealed class AccountService(
    ICustomerRepository customers,
    IAccountRepository accounts,
    ITransactionRepository transactions,
    IAccountNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork)
{
    public const int MaxPageSize = 100;

    public async Task<AccountDto> OpenAsync(Guid customerId, string? currency, CancellationToken ct = default)
    {
        _ = await customers.GetByIdAsync(customerId, ct)
            ?? throw new NotFoundException($"Müşteri bulunamadı: {customerId}");

        var number = await numberGenerator.GenerateAsync(ct);
        var account = Account.Open(customerId, number, currency ?? Account.DefaultCurrency);

        accounts.Add(account);
        await unitOfWork.SaveChangesAsync(ct);
        return AccountDto.From(account);
    }

    public async Task<AccountDto> GetAsync(string accountNumber, CancellationToken ct = default) =>
        AccountDto.From(await LoadAsync(accountNumber, ct));

    public async Task<TransactionDto> DepositAsync(
        string accountNumber, decimal amount, string? description, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var account = await LockAsync(accountNumber, token);
            var tx = account.Deposit(amount, description); // kural kontrolü + bakiye güncelleme
            transactions.Add(tx);
            await unitOfWork.SaveChangesAsync(token);      // bakiye ve hareket birlikte yazılır
            return TransactionDto.From(tx);
        }, ct);
    }

    public async Task<TransactionDto> WithdrawAsync(
        string accountNumber, decimal amount, string? description, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Kilit sayesinde aynı anda gelen iki çekme sırayla çalışır;
            // ikincisi ilkinin düşürdüğü güncel bakiyeyi görür.
            var account = await LockAsync(accountNumber, token);
            var tx = account.Withdraw(amount, description);
            transactions.Add(tx);
            await unitOfWork.SaveChangesAsync(token);
            return TransactionDto.From(tx);
        }, ct);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(
        string accountNumber, int page, int pageSize, CancellationToken ct = default)
    {
        var account = await LoadAsync(accountNumber, ct);
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var items = await transactions.GetByAccountAsync(account.Id, page, pageSize, ct);
        return items.Select(TransactionDto.From).ToList();
    }

    private async Task<Account> LockAsync(string accountNumber, CancellationToken ct)
    {
        var locked = await accounts.LockByNumbersAsync([Normalize(accountNumber)], ct);
        return locked.SingleOrDefault() ?? throw new NotFoundException($"Hesap bulunamadı: {accountNumber}");
    }

    internal static string Normalize(string accountNumber) => accountNumber.Trim().ToUpperInvariant();

    private async Task<Account> LoadAsync(string accountNumber, CancellationToken ct) =>
        await accounts.GetByNumberAsync(Normalize(accountNumber), ct)
        ?? throw new NotFoundException($"Hesap bulunamadı: {accountNumber}");
}
