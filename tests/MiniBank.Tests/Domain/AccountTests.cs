using MiniBank.Domain.Entities;
using MiniBank.Domain.Exceptions;

namespace MiniBank.Tests.Domain;

/// <summary>Hesap iş kuralları: veritabanı olmadan, saf C# nesneleriyle test edilir.</summary>
public class AccountTests
{
    private static Account NewAccount(decimal initial = 0, string currency = "TRY")
    {
        var account = Account.Open(Guid.NewGuid(), "MB" + Random.Shared.Next(), currency);
        if (initial > 0) account.Deposit(initial);
        return account;
    }

    [Fact]
    public void Open_StartsWithZeroBalance_AndUppercasesCurrency()
    {
        var account = Account.Open(Guid.NewGuid(), "MB0000000001", "usd");

        Assert.Equal(0m, account.Balance);
        Assert.Equal("USD", account.Currency);
    }

    [Fact]
    public void Deposit_IncreasesBalance_AndReturnsTransaction()
    {
        var account = NewAccount();

        var tx = account.Deposit(150.25m, "maaş");

        Assert.Equal(150.25m, account.Balance);
        Assert.Equal(TransactionType.Deposit, tx.Type);
        Assert.Equal(150.25m, tx.BalanceAfter);
        Assert.Equal("maaş", tx.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.555)] // kuruştan küçük basamak
    public void Deposit_RejectsInvalidAmount(decimal amount)
    {
        var account = NewAccount();

        Assert.Throws<InvalidAmountException>(() => account.Deposit(amount));
        Assert.Equal(0m, account.Balance); // hata olunca bakiye değişmez
    }

    [Fact]
    public void Withdraw_DecreasesBalance()
    {
        var account = NewAccount(100m);

        var tx = account.Withdraw(40m);

        Assert.Equal(60m, account.Balance);
        Assert.Equal(TransactionType.Withdrawal, tx.Type);
    }

    [Fact]
    public void Withdraw_AllowsExactBalance()
    {
        var account = NewAccount(100m);
        account.Withdraw(100m);
        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_Throws_AndKeepsBalance()
    {
        var account = NewAccount(100m);

        Assert.Throws<InsufficientFundsException>(() => account.Withdraw(100.01m));
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void TransferTo_MovesMoney_AndCreatesTwoTransactions()
    {
        var from = NewAccount(500m);
        var to = NewAccount();

        var (outgoing, incoming) = from.TransferTo(to, 120.50m, "kira");

        Assert.Equal(379.50m, from.Balance);
        Assert.Equal(120.50m, to.Balance);
        Assert.Equal(TransactionType.TransferOut, outgoing.Type);
        Assert.Equal(to.AccountNumber, outgoing.CounterpartyAccountNumber);
        Assert.Equal(TransactionType.TransferIn, incoming.Type);
        Assert.Equal(from.AccountNumber, incoming.CounterpartyAccountNumber);
        Assert.Equal(to.Id, incoming.AccountId);
    }

    [Fact]
    public void TransferTo_SameAccount_Throws()
    {
        var account = NewAccount(100m);
        Assert.Throws<SameAccountTransferException>(() => account.TransferTo(account, 10m));
    }

    [Fact]
    public void TransferTo_DifferentCurrency_Throws()
    {
        var tryAccount = NewAccount(100m);
        var usdAccount = NewAccount(currency: "USD");
        Assert.Throws<CurrencyMismatchException>(() => tryAccount.TransferTo(usdAccount, 10m));
    }

    [Fact]
    public void TransferTo_InsufficientFunds_ChangesNothing()
    {
        var from = NewAccount(50m);
        var to = NewAccount();

        Assert.Throws<InsufficientFundsException>(() => from.TransferTo(to, 60m));
        Assert.Equal(50m, from.Balance);
        Assert.Equal(0m, to.Balance);
    }

    [Fact]
    public void DecimalArithmetic_HasNoRoundingError()
    {
        // double ile 0.1 + 0.2 = 0.30000000000000004 olurdu
        var account = NewAccount();
        account.Deposit(0.1m);
        account.Deposit(0.2m);
        Assert.Equal(0.3m, account.Balance);
    }
}
