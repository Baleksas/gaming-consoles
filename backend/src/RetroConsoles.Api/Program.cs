using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Data;
using RetroConsoles.Api.Errors;
using RetroConsoles.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// One error contract: every error response is RFC 9457 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("RetroConsoles"),
        sql => sql.EnableRetryOnFailure()));

builder.Services.AddScoped<ManufacturerService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // Apply migrations on startup so the app runs with one command locally.
    // Development only: production schema changes should be an explicit deploy step.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapControllers();

app.Run();
