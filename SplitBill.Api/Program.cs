using System.Text.Json.Serialization;
using SplitBill.Api.Endpoints;
using SplitBill.Api.Middleware;
using SplitBill.Application;
using SplitBill.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// LEARN: Serialize enums as strings ("NPR", "Equal", "Posted") to match MAUI contracts cleanly.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// LEARN: .NET 10 built-in OpenAPI document generation (/openapi/v1.json) + Swagger UI at /swagger.
builder.Services.AddOpenApi();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SplitBill API v1");
    });
}

app.MapGroupEndpoints();
app.MapLedgerEndpoints();

app.Run();

// LEARN: Exposes Program to WebApplicationFactory<Program> in SplitBill.Api.Tests.
public partial class Program;