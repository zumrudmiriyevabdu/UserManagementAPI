using Microsoft.AspNetCore.Mvc;
using System.Net.Mail;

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

app.MapGet("/users", () =>
{
    try
    {
        return Results.Ok(users.Values);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.MapGet("/users/{id:int}", (int id) =>
{
    try
    {
        return users.TryGetValue(id, out var user)
            ? Results.Ok(user)
            : Results.NotFound();
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.MapPost("/users", ([FromBody] User user) =>
{
    try
    {
        if (user == null)
            return Results.BadRequest("User is required.");

        if (string.IsNullOrWhiteSpace(user.Name))
            return Results.BadRequest("Name cannot be empty.");

        if (string.IsNullOrWhiteSpace(user.Email) ||
            !IsValidEmail(user.Email))
            return Results.BadRequest("Invalid email address.");

        if (users.Values.Any(u =>
            u.Email.Equals(user.Email,
            StringComparison.OrdinalIgnoreCase)))
        {
            return Results.BadRequest("Email already exists.");
        }

        user.Id = users.Any()
            ? users.Keys.Max() + 1
            : 1;

        users[user.Id] = user;

        return Results.Created($"/users/{user.Id}", user);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.MapPut("/users/{id:int}", (int id, [FromBody] User updatedUser) =>
{
    try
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
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.MapDelete("/users/{id:int}", (int id) =>
{
    try
    {
        if (!users.Remove(id))
            return Results.NotFound();

        return Results.NoContent();
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.Run();

public class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
