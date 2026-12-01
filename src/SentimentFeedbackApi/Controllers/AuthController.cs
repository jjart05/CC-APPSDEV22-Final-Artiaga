using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SentimentFeedbackApi.DTOs;

namespace SentimentFeedbackApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;

    public AuthController(IConfiguration config)
    {
        _config = config;
    }

    [HttpPost("login")]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request)
    {
        // Lab accounts (same pattern as Week 6). In production these would be hashed DB users.
        string? role = null;
        if (request.Username == "admin" && request.Password == "password123")
        {
            role = "Admin";
        }
        else if (request.Username == "user" && request.Password == "password123")
        {
            role = "User";
        }

        if (role is null)
        {
            return Unauthorized(new { message = "Invalid credentials" });
        }

        var token = GenerateJwtToken(request.Username, role);
        return Ok(new LoginResponse
        {
            Token = token,
            Username = request.Username,
            Role = role
        });
    }

    private string GenerateJwtToken(string username, string role)
    {
        var key = _config["Jwt:Key"] ?? "ThisIsAVeryLongAndSecureSecretKeyForLabPurposesOnly123!";
        var issuer = _config["Jwt:Issuer"] ?? "SentimentFeedbackApi";
        var audience = _config["Jwt:Audience"] ?? "SentimentDashboardUI";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
