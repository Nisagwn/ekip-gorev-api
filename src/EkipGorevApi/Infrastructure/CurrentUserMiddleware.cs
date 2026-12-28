using EkipGorevApi.Data;
using EkipGorevApi.Domain;

namespace EkipGorevApi.Infrastructure;

/// <summary>
/// İsteği yapan kullanıcıyı X-User-Id başlığından bulur. Kullanıcı yoksa istek controller'a ulaşmaz.
/// </summary>
public class CurrentUserMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        if (!context.Request.Headers.TryGetValue(HeaderName, out var header))
            throw new AppException(ErrorType.Unauthenticated, "user_missing",
                $"İsteği yapan kullanıcı {HeaderName} başlığında belirtilmelidir.");

        var user = int.TryParse(header, out var userId) ? await db.Users.FindAsync(userId) : null;
        if (user is null)
            throw new AppException(ErrorType.Unauthenticated, "user_not_found",
                $"{HeaderName} başlığındaki kullanıcı bulunamadı.");

        context.Features.Set(user);
        await next(context);
    }
}
