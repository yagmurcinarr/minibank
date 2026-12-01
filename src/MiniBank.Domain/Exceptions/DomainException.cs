namespace MiniBank.Domain.Exceptions;

/// <summary>
/// İş kuralı ihlallerinin ortak atası. API katmanı bu türdeki hataları
/// 400/409 gibi anlamlı HTTP cevaplarına çevirir; diğer hatalar 500 olur.
/// </summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>Tutar sıfır/negatif ya da kuruştan küçük basamak içeriyor.</summary>
public sealed class InvalidAmountException(string message) : DomainException(message);

/// <summary>Bakiye, istenen tutarı karşılamıyor.</summary>
public sealed class InsufficientFundsException(decimal balance, decimal requested)
    : DomainException($"Yetersiz bakiye. Bakiye: {balance:0.00}, istenen: {requested:0.00}.");

/// <summary>Bir hesaptan kendisine transfer yapılmaya çalışıldı.</summary>
public sealed class SameAccountTransferException()
    : DomainException("Bir hesaptan aynı hesaba transfer yapılamaz.");

/// <summary>Farklı para birimindeki hesaplar arasında transfer denendi.</summary>
public sealed class CurrencyMismatchException(string from, string to)
    : DomainException($"Para birimleri farklı ({from} → {to}); bu hesaplar arasında transfer yapılamaz.");

/// <summary>Müşteri veya hesap bilgisi geçersiz (boş ad, hatalı e-posta vb.).</summary>
public sealed class ValidationException(string message) : DomainException(message);
