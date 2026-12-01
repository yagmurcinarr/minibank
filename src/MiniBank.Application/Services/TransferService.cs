using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Application.Dtos;

namespace MiniBank.Application.Services;

/// <summary>İki hesap arasında para transferi.</summary>
public sealed class TransferService(
    IAccountRepository accounts, ITransactionRepository transactions, IUnitOfWork unitOfWork)
{
    public async Task<TransferResultDto> TransferAsync(
        string fromNumber, string toNumber, decimal amount, string? description,
        CancellationToken ct = default)
    {
        var from = await accounts.GetByNumberAsync(fromNumber.Trim().ToUpperInvariant(), ct)
            ?? throw new NotFoundException($"Gönderen hesap bulunamadı: {fromNumber}");
        var to = await accounts.GetByNumberAsync(toNumber.Trim().ToUpperInvariant(), ct)
            ?? throw new NotFoundException($"Alıcı hesap bulunamadı: {toNumber}");

        // Kurallar (aynı hesap, para birimi, tutar, bakiye) domain'de kontrol edilir
        var (outgoing, incoming) = from.TransferTo(to, amount, description);
        transactions.Add(outgoing);
        transactions.Add(incoming);

        // İki bakiye + iki hareket tek SaveChanges = tek DB transaction (ya hepsi ya hiçbiri)
        await unitOfWork.SaveChangesAsync(ct);

        return new TransferResultDto(outgoing.Id, AccountDto.From(from), AccountDto.From(to), amount);
    }
}
