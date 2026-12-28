using Microsoft.OpenApi.Models;

namespace EkipGorevApi.Infrastructure;

public static class SwaggerSetup
{
    /// <summary>Swagger sayfasına, X-User-Id değerinin bir kez girildiği "Authorize" düğmesini ekler.</summary>
    public static IServiceCollection AddSwaggerWithUserHeader(this IServiceCollection services) =>
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Ekip Görev API'si", Version = "v1" });

            options.AddSecurityDefinition(CurrentUserMiddleware.HeaderName, new OpenApiSecurityScheme
            {
                Name = CurrentUserMiddleware.HeaderName,
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Description = "İsteği yapan kullanıcının Id'si: 1 Ayşe (yönetici), 2 Mehmet, 3 Zeynep, 4 Can"
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = CurrentUserMiddleware.HeaderName
                    }
                }] = []
            });
        });
}
