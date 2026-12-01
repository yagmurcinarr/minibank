using System.ComponentModel.DataAnnotations;

namespace MiniBank.Api.Contracts;

// İstek gövdeleri. [Required] gibi nitelikler (attribute) ile basit biçim kontrolü burada,
// iş kuralları (bakiye, tutar basamağı vb.) domain katmanında yapılır.

public sealed record CreateCustomerRequest(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress, StringLength(200)] string Email);

public sealed record OpenAccountRequest(
    [Required] Guid CustomerId,
    [StringLength(3, MinimumLength = 3)] string? Currency);

public sealed record MoneyRequest(
    [Required] decimal Amount,
    [StringLength(250)] string? Description);

public sealed record TransferRequest(
    [Required] string FromAccountNumber,
    [Required] string ToAccountNumber,
    [Required] decimal Amount,
    [StringLength(250)] string? Description);
