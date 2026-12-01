using Microsoft.AspNetCore.Mvc;
using MiniBank.Api.Contracts;
using MiniBank.Application.Dtos;
using MiniBank.Application.Services;

namespace MiniBank.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(AccountService service) : ControllerBase
{
    /// <summary>Müşteri için yeni hesap açar (hesap numarası otomatik üretilir).</summary>
    [HttpPost]
    [ProducesResponseType<AccountDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> Open(OpenAccountRequest request, CancellationToken ct)
    {
        var account = await service.OpenAsync(request.CustomerId, request.Currency, ct);
        return CreatedAtAction(nameof(Get), new { accountNumber = account.AccountNumber }, account);
    }

    /// <summary>Hesap bilgisi ve bakiyesi.</summary>
    [HttpGet("{accountNumber}")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> Get(string accountNumber, CancellationToken ct) =>
        await service.GetAsync(accountNumber, ct);

    /// <summary>Hesaba para yatırır.</summary>
    [HttpPost("{accountNumber}/deposit")]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TransactionDto>> Deposit(
        string accountNumber, MoneyRequest request, CancellationToken ct) =>
        await service.DepositAsync(accountNumber, request.Amount, request.Description, ct);

    /// <summary>Hesaptan para çeker.</summary>
    [HttpPost("{accountNumber}/withdraw")]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TransactionDto>> Withdraw(
        string accountNumber, MoneyRequest request, CancellationToken ct) =>
        await service.WithdrawAsync(accountNumber, request.Amount, request.Description, ct);

    /// <summary>Hesap dökümü (en yeniden eskiye, sayfalı).</summary>
    [HttpGet("{accountNumber}/transactions")]
    [ProducesResponseType<IReadOnlyList<TransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> Transactions(
        string accountNumber, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await service.GetTransactionsAsync(accountNumber, page, pageSize, ct));
}
