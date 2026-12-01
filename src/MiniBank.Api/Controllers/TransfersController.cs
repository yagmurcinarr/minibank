using Microsoft.AspNetCore.Mvc;
using MiniBank.Api.Contracts;
using MiniBank.Application.Dtos;
using MiniBank.Application.Services;

namespace MiniBank.Api.Controllers;

[ApiController]
[Route("api/transfers")]
public sealed class TransfersController(TransferService service) : ControllerBase
{
    /// <summary>
    /// İki hesap arasında para transferi yapar. Aynı transferin iki kez yapılmaması için
    /// her istekte benzersiz bir Idempotency-Key başlığı (ör. GUID) gönderilmesi önerilir.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<TransferResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TransferResultDto>> Create(
        TransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var (result, replayed) = await service.TransferAsync(
            request.FromAccountNumber, request.ToAccountNumber, request.Amount, request.Description,
            idempotencyKey, ct);

        if (replayed)
            Response.Headers["Idempotent-Replayed"] = "true"; // istemciye: bu cevap tekrar, yeni transfer yok
        return result;
    }
}
