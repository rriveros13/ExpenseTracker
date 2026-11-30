using ExpenseTracker.Api.Extensions;
using ExpenseTracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddForwardedHeadersFromProxy();
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

// First, so everything after it (rate limiting included) sees the real client address behind nginx.
app.UseForwardedHeaders();

// Unhandled exceptions become a generic 500 problem response: no stack traces reach the client.
app.UseExceptionHandler();

// Bodiless error responses (401 from authentication, 404 for unknown routes) also get a problem details body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
