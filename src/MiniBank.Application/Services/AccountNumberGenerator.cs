using System.Security.Cryptography;
using MiniBank.Application.Abstractions;

namespace MiniBank.Application.Services;

public interface IAccountNumberGenerator
{
    Task<string> GenerateAsync(CancellationToken ct = default);
}

/// <summary>
/// "MB" + 10 rakamlı hesap numarası üretir (ör. MB4829301746) ve veritabanında
/// kullanılmadığından emin olur. Gerçek bankalar IBAN kullanır; demo için sade tutuldu.
/// </summary>
public sealed class AccountNumberGenerator(IAccountRepository accounts) : IAccountNumberGenerator
{
    private const int MaxAttempts = 5;

    public async Task<string> GenerateAsync(CancellationToken ct = default)
    {
        for (var i = 0; i < MaxAttempts; i++)
        {
            // RandomNumberGenerator: tahmin edilemez sayı (Random sınıfı tahmin edilebilir)
            var digits = new char[10];
            for (var d = 0; d < digits.Length; d++)
                digits[d] = (char)('0' + RandomNumberGenerator.GetInt32(10));
            var number = "MB" + new string(digits);
            if (!await accounts.NumberExistsAsync(number, ct))
                return number;
        }
        throw new InvalidOperationException("Benzersiz hesap numarası üretilemedi.");
    }
}
