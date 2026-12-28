using System.Text.Json.Serialization;
using EkipGorevApi.Data;
using EkipGorevApi.Infrastructure;
using EkipGorevApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<WorkloadReportService>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        // Bilinmeyen alan sessizce yok sayılmasın: PUT ile "status" gönderen istemci hatasını görsün.
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
            new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz istek",
                Detail = "İstekteki bir veya daha fazla alan geçersiz.",
                Extensions = { ["code"] = "validation_error" }
            }));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSwaggerWithUserHeader();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // "dotnet run -- seed": örnek veriyi ekler ve sunucuyu başlatmadan çıkar.
    if (args.FirstOrDefault() == "seed")
    {
        const int sampleTaskCount = 10_000;
        await SampleDataSeeder.SeedAsync(db, sampleTaskCount, DateTime.UtcNow);
        Console.WriteLine($"{sampleTaskCount} örnek görev eklendi. Toplam görev: {await db.Tasks.CountAsync()}");
        return;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    api => api.UseMiddleware<CurrentUserMiddleware>());
app.MapControllers();

app.Run();

// Testlerdeki WebApplicationFactory'nin erişebilmesi için.
public partial class Program;
