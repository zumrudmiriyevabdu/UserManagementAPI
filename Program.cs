using Microsoft.AspNetCore.Mvc;
using System.Net.Mail;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var users = new Dictionary<int, User>
{
    [1] = new User { Id = 1, Name = "Alice", Email = "alice@example.com" },
    [2] = new User { Id = 2, Name = "Bob", Email = "bob@example.com" }
};

bool IsValidEmail(string email)
{
    try
    {
        var addr = new MailAddress(email);
        return addr.Address == email;
    }
    catch
    {
        return false;
    }
}

//
// MIDDLEWARE REGISTRATION ORDER:
// 1. Error Handling
// 2. Authentication
// 3. Logging
//

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<AuthenticationMiddleware>();
app.UseMiddleware<LoggingMiddleware>();

// Test endpoint that throws an exception
app.MapGet("/test-error", () =>
{
    throw new Exception("Test exception");
});

app.MapGet("/users", () =>
{
    return Results.Ok(users.Values);
});

app.MapGet("/users/{id:int}", (int id) =>
{
    return users.TryGetValue(id, out var user)
        ? Results.Ok(user)
        : Results.NotFound();
});

app.MapPost("/users", ([FromBody] User user) =>
{
    if (user == null)
        return Results.BadRequest("User is required.");

    if (string.IsNullOrWhiteSpace(user.Name))
        return Results.BadRequest("Name cannot be empty.");

    if (string.IsNullOrWhiteSpace(user.Email) ||
        !IsValidEmail(user.Email))
        return Results.BadRequest("Invalid email address.");

    if (users.Values.Any(u =>
        u.Email.Equals(
            user.Email,
            StringComparison.OrdinalIgnoreCase)))
    {
        return Results.BadRequest("Email already exists.");
    }

    user.Id = users.Any()
        ? users.Keys.Max() + 1
        : 1;

    users[user.Id] = user;

    return Results.Created($"/users/{user.Id}", user);
});

app.MapPut("/users/{id:int}",
    (int id, [FromBody] User updatedUser) =>
{
    if (!users.TryGetValue(id, out var user))
        return Results.NotFound();

    if (string.IsNullOrWhiteSpace(updatedUser.Name))
        return Results.BadRequest("Name cannot be empty.");

    if (string.IsNullOrWhiteSpace(updatedUser.Email) ||
        !IsValidEmail(updatedUser.Email))
    {
        return Results.BadRequest("Invalid email address.");
    }

    bool emailExists = users.Values.Any(u =>
        u.Id != id &&
        u.Email.Equals(
            updatedUser.Email,
            StringComparison.OrdinalIgnoreCase));

    if (emailExists)
        return Results.BadRequest("Email already exists.");

    user.Name = updatedUser.Name;
    user.Email = updatedUser.Email;

    return Results.Ok(user);
});

app.MapDelete("/users/{id:int}", (int id) =>
{
    if (!users.Remove(id))
        return Results.NotFound();

    return Results.NoContent();
});

app.Run();

//
// Error Handling Middleware
//
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ErrorHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = "Internal server error."
            };

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(response));
        }
    }
}

//
// Authentication Middleware
//
public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    private const string ValidToken = "my-secret-token";

    public AuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue(
                "Authorization",
                out var authHeader))
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync("Unauthorized");
            return;
        }

        var token = authHeader.ToString();

        if (!token.StartsWith("Bearer ") ||
            token.Substring("Bearer ".Length) != ValidToken)
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync("Unauthorized");
            return;
        }

        await _next(context);
    }
}

//
// Logging Middleware
//
public class LoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(
        RequestDelegate next,
        ILogger<LoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        _logger.LogInformation(
            "HTTP {Method} {Path} => {StatusCode}",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode);
    }
}

public class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
