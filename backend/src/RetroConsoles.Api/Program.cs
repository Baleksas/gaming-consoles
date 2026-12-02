using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using RetroConsoles.Api.Data;
using RetroConsoles.Api.Errors;
using RetroConsoles.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    // Validation error keys use the JSON property names clients send (camelCase),
    // not the C# property names.
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddOpenApi();

// One error contract: every error response is RFC 9457 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("RetroConsoles"),
        sql => sql.EnableRetryOnFailure()));

builder.Services.AddScoped<ManufacturerService>();
builder.Services.AddScoped<ConsoleService>();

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
