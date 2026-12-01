using MiniBank.Domain.Exceptions;

namespace MiniBank.Domain.Entities;

/// <summary>Banka müşterisi. Bir müşterinin birden fazla hesabı olabilir.</summary>
public class Customer
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private readonly List<Account> _accounts = [];
    public IReadOnlyCollection<Account> Accounts => _accounts;

    private Customer() { } // EF Core için

    /// <summary>Geçerli bilgilerle yeni müşteri oluşturur; geçersizse ValidationException fırlatır.</summary>
    public static Customer Create(string fullName, string email)
    {
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();

        if (fullName.Length < 2)
            throw new ValidationException("Ad soyad en az 2 karakter olmalı.");
        if (!email.Contains('@') || email.StartsWith('@') || email.EndsWith('@'))
            throw new ValidationException("Geçerli bir e-posta adresi girin.");

        return new Customer
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            CreatedAt = DateTime.UtcNow,
        };
    }
}
