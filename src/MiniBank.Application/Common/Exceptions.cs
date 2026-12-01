namespace MiniBank.Application.Common;

/// <summary>Aranan kayıt yok (API'de 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Kayıt mevcut durumla çakışıyor: aynı e-posta, eşzamanlı güncelleme vb. (API'de 409).</summary>
public sealed class ConflictException(string message) : Exception(message);
