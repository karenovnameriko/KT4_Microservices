
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UsersService.Models;

namespace UsersService.Controllers;

public record RegisterRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record UpdateProfileRequest(string Name, string Email);

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private static readonly List<User> Users = [];
    private static readonly PasswordHasher<User> Hasher = new();

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user is null) return NotFound();

        return Ok(new { user.Id, user.Name, user.Email });
    }

    [HttpPost("register")]
    public IActionResult Register(RegisterRequest request)
    {
        if (Users.Any(u => u.Email == request.Email))
            return Conflict(new { message = "Пользователь уже существует" });

        var user = new User
        {
            Id = Users.Count == 0 ? 1 : Users.Max(u => u.Id) + 1,
            Name = request.Name,
            Email = request.Email
        };

        user.PasswordHash = Hasher.HashPassword(user, request.Password);
        Users.Add(user);

        return CreatedAtAction(
            nameof(GetById),
            new { id = user.Id },
            new { user.Id, user.Name, user.Email });
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        var user = Users.FirstOrDefault(u => u.Email == request.Email);
        if (user is null) return Unauthorized();

        var result = Hasher.VerifyHashedPassword(
            user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized();

        return Ok(new { user.Id, user.Name, user.Email, message = "Вход выполнен" });
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateProfile(int id, UpdateProfileRequest request)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user is null) return NotFound();

        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Имя и email обязательны" });

        if (Users.Any(u => u.Id != id && u.Email == request.Email))
            return Conflict(new { message = "Этот email уже используется" });

        user.Name = request.Name;
        user.Email = request.Email;

        return Ok(new { user.Id, user.Name, user.Email });
    }
}
