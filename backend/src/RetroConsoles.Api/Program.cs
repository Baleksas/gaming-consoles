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

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("RetroConsoles"),
        sql => sql.EnableRetryOnFailure()));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ManufacturerService>();
builder.Services.AddScoped<ConsoleService>();
builder.Services.AddScoped<MapService>();

var app = builder.Build();

app.UseExceptionHandler();
// Routing errors (unmatched route 404, wrong method 405) have no body; this writes ProblemDetails.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // Apply migrations locally; production schema changes remain an explicit deploy step.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapControllers();

app.Run();
