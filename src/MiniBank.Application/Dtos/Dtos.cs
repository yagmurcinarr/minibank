using MiniBank.Domain.Entities;

namespace MiniBank.Application.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya verdiği/aldığı veri şekli.
// Entity'leri doğrudan dönmüyoruz; böylece iç model değişse de API sözleşmesi bozulmaz
// ve Version gibi iç alanlar dışarı sızmaz.

public sealed record CustomerDto(Guid Id, string FullName, string Email, DateTime CreatedAt,
    IReadOnlyList<AccountDto> Accounts)
{
    public static CustomerDto From(Customer c, IReadOnlyList<Account> accounts) =>
        new(c.Id, c.FullName, c.Email, c.CreatedAt, accounts.Select(AccountDto.From).ToList());
}

public sealed record AccountDto(string AccountNumber, Guid CustomerId, string Currency,
    decimal Balance, DateTime CreatedAt)
{
    public static AccountDto From(Account a) =>
        new(a.AccountNumber, a.CustomerId, a.Currency, a.Balance, a.CreatedAt);
}

public sealed record TransactionDto(Guid Id, string Type, decimal Amount, decimal BalanceAfter,
    string? CounterpartyAccountNumber, string? Description, DateTime CreatedAt)
{
    public static TransactionDto From(Transaction t) =>
        new(t.Id, t.Type.ToString(), t.Amount, t.BalanceAfter,
            t.CounterpartyAccountNumber, t.Description, t.CreatedAt);
}

public sealed record TransferResultDto(Guid TransferId, AccountDto From, AccountDto To, decimal Amount);
