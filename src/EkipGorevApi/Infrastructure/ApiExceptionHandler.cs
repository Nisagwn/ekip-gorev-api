using EkipGorevApi.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorevApi.Infrastructure;

/// <summary>Bütün hataları aynı ProblemDetails biçimine çevirir.</summary>
public class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem;
        if (exception is AppException appException)
        {
            var (status, title) = Describe(appException.Type);
            problem = CreateProblem(status, title, appException.Code, appException.Message);
        }
        else
        {
            logger.LogError(exception, "Beklenmeyen hata: {Method} {Path}", context.Request.Method, context.Request.Path);
            problem = CreateProblem(StatusCodes.Status500InternalServerError, "Sunucu hatası", "unexpected_error",
                "Beklenmeyen bir hata oluştu.");
        }

        context.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }

    private static (int Status, string Title) Describe(ErrorType type) => type switch
    {
        ErrorType.InvalidInput => (StatusCodes.Status400BadRequest, "Geçersiz istek"),
        ErrorType.Unauthenticated => (StatusCodes.Status401Unauthorized, "Kullanıcı belirlenemedi"),
        ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Yetkisiz işlem"),
        ErrorType.NotFound => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
        ErrorType.RuleViolation => (StatusCodes.Status409Conflict, "İş kuralı ihlali"),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    private static ProblemDetails CreateProblem(int status, string title, string code, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Extensions = { ["code"] = code }
    };
}
