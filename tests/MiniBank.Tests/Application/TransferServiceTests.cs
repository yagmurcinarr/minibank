using MiniBank.Application.Common;
using MiniBank.Application.Services;
using MiniBank.Domain.Entities;

namespace MiniBank.Tests.Application;

public class TransferServiceTests
{
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeTransactionRepository _transactions = new();
    private readonly FakeIdempotencyStore _idempotency = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly TransferService _service;
    private readonly Account _from;
    private readonly Account _to;

    public TransferServiceTests()
    {
        _service = new TransferService(_accounts, _transactions, _idempotency, _uow);
        _from = Account.Open(Guid.NewGuid(), "MB1111111111");
        _to = Account.Open(Guid.NewGuid(), "MB2222222222");
        _from.Deposit(1000m);
        _accounts.Add(_from);
        _accounts.Add(_to);
    }

    [Fact]
    public async Task Transfer_MovesMoney_AndSavesOnce()
    {
        var (result, replayed) = await _service.TransferAsync("MB1111111111", "MB2222222222", 300m, "kira");

        Assert.False(replayed);
        Assert.Equal(700m, result.From.Balance);
        Assert.Equal(300m, result.To.Balance);
        Assert.Equal(2, _transactions.Items.Count); // giden + gelen
        Assert.Equal(1, _uow.SaveCount);
    }

    [Fact]
    public async Task Transfer_NormalizesAccountNumbers()
    {
        var (result, _) = await _service.TransferAsync(" mb1111111111 ", "mb2222222222", 1m, null);
        Assert.Equal(999m, result.From.Balance);
    }

    [Fact]
    public async Task Transfer_UnknownAccount_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.TransferAsync("MB1111111111", "MB9999999999", 10m, null));
        Assert.Equal(1000m, _from.Balance);
    }

    [Fact]
    public async Task Transfer_SameKeyTwice_TransfersOnlyOnce()
    {
        var first = await _service.TransferAsync("MB1111111111", "MB2222222222", 100m, null, "key-1");
        var second = await _service.TransferAsync("MB1111111111", "MB2222222222", 100m, null, "key-1");

        Assert.False(first.Replayed);
        Assert.True(second.Replayed);
        Assert.Equal(first.Result.TransferId, second.Result.TransferId);
        Assert.Equal(900m, _from.Balance); // para bir kez çıktı
        Assert.Equal(2, _transactions.Items.Count);
    }

    [Fact]
    public async Task Transfer_SameKeyDifferentRequest_ThrowsConflict()
    {
        await _service.TransferAsync("MB1111111111", "MB2222222222", 100m, null, "key-2");

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.TransferAsync("MB1111111111", "MB2222222222", 200m, null, "key-2"));
        Assert.Equal(900m, _from.Balance);
    }
}
