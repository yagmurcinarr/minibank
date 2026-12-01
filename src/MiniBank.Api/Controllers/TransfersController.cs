using Microsoft.AspNetCore.Mvc;
using MiniBank.Api.Contracts;
using MiniBank.Application.Dtos;
using MiniBank.Application.Services;

namespace MiniBank.Api.Controllers;

[ApiController]
[Route("api/transfers")]
public sealed class TransfersController(TransferService service) : ControllerBase
{
    /// <summary>İki hesap arasında para transferi yapar.</summary>
    [HttpPost]
    [ProducesResponseType<TransferResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TransferResultDto>> Create(TransferRequest request, CancellationToken ct) =>
        await service.TransferAsync(
            request.FromAccountNumber, request.ToAccountNumber, request.Amount, request.Description, ct);
}
