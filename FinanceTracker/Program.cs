using System.Text.Json.Serialization;
using FinanceTracker.Application;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Extensions;
using FinanceTracker.Infrastructure;
using FinanceTracker.Middleware;
using FinanceTracker.Services;
using Microsoft.AspNetCore.Mvc.Authorization;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Katmanlar
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Kimlik doğrulama
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddControllers(options =>
{
    // "Varsayılan olarak güvenli": her endpoint token ister,
    // açık olması gerekenler [AllowAnonymous] ile işaretlenir
    options.Filters.Add(new AuthorizeFilter());
})
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();
// Docker gibi ortamlarda veritabanı tablolarını açılışta otomatik oluştur/güncelle
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "FinanceTracker API v1"));
}

app.UseHttpsRedirection();
app.UseAuthentication();   // önce: "bu kim?" (token'ı oku)
app.UseAuthorization();    // sonra: "buna izni var mı?"
app.MapControllers();

app.Run();