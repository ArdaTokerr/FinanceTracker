using FinanceTracker.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Middleware;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            FluentValidation.ValidationException => (StatusCodes.Status400BadRequest, "Doğrulama hatası"),
            NotFoundException => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
            ConflictException => (StatusCodes.Status409Conflict, "İşlem yapılamadı"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Yetkisiz"),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Beklenmeyen hata");

        var problem = new ProblemDetails { Status = status, Title = title };

        if (exception is FluentValidation.ValidationException validationException)
        {
            problem.Extensions["errors"] = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }
        else if (status != StatusCodes.Status500InternalServerError)
        {
            problem.Detail = exception.Message; // 500'de iç detayı kullanıcıya göstermiyoruz
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}