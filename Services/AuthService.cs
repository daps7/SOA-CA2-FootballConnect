using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FootballConnect.Constants;
using FootballConnect.Data;
using FootballConnect.DTOs;
using FootballConnect.Interfaces;
using FootballConnect.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace FootballConnect.Services;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext context,
    IConfiguration configuration,
    SigningCredentials signingCredentials) : IAuthService
{
    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim();

        // Both Identity writes use the same scoped context.
        await using var transaction = await context.Database.BeginTransactionAsync();

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ArgumentException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            UserName = email
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            throw new ArgumentException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(user, RoleNames.Player);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Failed to assign user role.");
        }

        var response = await GenerateAuthResponseAsync(user);
        await transaction.CommitAsync();
        return response;
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email.Trim());
        if (user is null)
        {
            return null;
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
        return result.Succeeded ? await GenerateAuthResponseAsync(user) : null;
    }

    private async Task<AuthResponseDto> GenerateAuthResponseAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new("SecurityStamp", await userManager.GetSecurityStampAsync(user)),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        if (user.ClubId is int clubId)
        {
            claims.Add(new Claim("ClubId", clubId.ToString(CultureInfo.InvariantCulture)));
        }

        if (user.PlayerId is int playerId)
        {
            claims.Add(new Claim("PlayerId", playerId.ToString(CultureInfo.InvariantCulture)));
        }

        var expiration = DateTime.UtcNow.AddMinutes(configuration.GetValue("Jwt:ExpirationMinutes", 60));
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: expiration,
            signingCredentials: signingCredentials);

        return new AuthResponseDto
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiration = expiration,
            Roles = roles,
            ClubId = user.ClubId,
            PlayerId = user.PlayerId
        };
    }
}
