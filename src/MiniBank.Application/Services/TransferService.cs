using System.Text.Json;
using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Application.Dtos;
using MiniBank.Application.Idempotency;

namespace MiniBank.Application.Services;

/// <summary>İki hesap arasında para transferi.</summary>
public sealed class TransferService(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    IIdempotencyStore idempotency,
    IUnitOfWork unitOfWork)
{
    public const int MaxKeyLength = 100;

    /// <summary>
    /// Transferi yapar. <paramref name="idempotencyKey"/> verilirse ve bu anahtarla daha önce
    /// başarılı bir transfer yapıldıysa işlem tekrarlanmaz, kaydedilmiş sonuç döner (Replayed = true).
    /// </summary>
    public async Task<(TransferResultDto Result, bool Replayed)> TransferAsync(
        string fromNumber, string toNumber, decimal amount, string? description,
        string? idempotencyKey = null, CancellationToken ct = default)
    {
        fromNumber = AccountService.Normalize(fromNumber);
        toNumber = AccountService.Normalize(toNumber);
        var key = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (key is { Length: > MaxKeyLength })
            throw new Domain.Exceptions.ValidationException($"Idempotency-Key en fazla {MaxKeyLength} karakter olabilir.");
        var requestHash = IdempotencyRecord.Hash(fromNumber, toNumber, amount, description);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            if (key is not null && await idempotency.FindAsync(key, token) is { } previous)
            {
                if (previous.RequestHash != requestHash)
                    throw new ConflictException("Bu Idempotency-Key farklı bir istekle zaten kullanılmış.");
                return (JsonSerializer.Deserialize<TransferResultDto>(previous.ResponseJson)!, true);
            }

            // İki hesabı tek sorguda, numara sırasıyla kilitle
            var locked = await accounts.LockByNumbersAsync([fromNumber, toNumber], token);
            var from = locked.SingleOrDefault(a => a.AccountNumber == fromNumber)
                ?? throw new NotFoundException($"Gönderen hesap bulunamadı: {fromNumber}");
            var to = locked.SingleOrDefault(a => a.AccountNumber == toNumber)
                ?? throw new NotFoundException($"Alıcı hesap bulunamadı: {toNumber}");

            // Kurallar (aynı hesap, para birimi, tutar, bakiye) domain'de kontrol edilir
            var (outgoing, incoming) = from.TransferTo(to, amount, description);
            transactions.Add(outgoing);
            transactions.Add(incoming);

            var result = new TransferResultDto(outgoing.Id, AccountDto.From(from), AccountDto.From(to), amount);
            if (key is not null)
                idempotency.Add(new IdempotencyRecord(key, requestHash, JsonSerializer.Serialize(result)));

            // Bakiyeler + hareketler + idempotency kaydı aynı transaction'da yazılır
            await unitOfWork.SaveChangesAsync(token);
            return (result, false);
        }, ct);
    }
}
