using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiniBank.Application.Common;
using MiniBank.Domain.Exceptions;

namespace MiniBank.Api.Errors;

/// <summary>
/// Tüm hataları tek yerde yakalar ve standart ProblemDetails (RFC 9457) JSON'una çevirir.
/// Controller'larda try/catch tekrarı olmaz. Beklenmeyen hatanın detayı istemciye gösterilmez.
/// </summary>
public sealed class ExceptionHandler(ILogger<ExceptionHandler> logger, IProblemDetailsService problemDetails)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
            ConflictException => (StatusCodes.Status409Conflict, "Çakışma"),
            ValidationException or InvalidAmountException
                => (StatusCodes.Status400BadRequest, "Geçersiz istek"),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "İşlem kurala aykırı"),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu"),
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "İşlenmeyen hata");

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == StatusCodes.Status500InternalServerError ? null : exception.Message,
            },
        });
    }
}
