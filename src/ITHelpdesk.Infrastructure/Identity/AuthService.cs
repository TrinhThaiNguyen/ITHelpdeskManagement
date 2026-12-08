
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ITHelpdesk.Application.DTOs.Auth;
using ITHelpdesk.Application.Interfaces.Services;
using ITHelpdesk.Domain.Entities;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ITHelpdesk.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOptions<JwtSettings> _jwtOptions;
    private readonly AppDbContext _dbContext;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IOptions<JwtSettings> jwtOptions,
        AppDbContext dbContext)
    {
        _userManager = userManager;
        _jwtOptions = jwtOptions;
        _dbContext = dbContext;
    }

    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existingUser = await _userManager.FindByEmailAsync(request.Email);

        if (existingUser != null)
        {
            throw new InvalidOperationException(
                "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                createResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(errors);
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            "Requester");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            var errors = string.Join(
                "; ",
                roleResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Could not assign default role: {errors}");
        }

        return await GenerateTokenAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(
            user,
            request.Password);

        if (!passwordValid)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        return await GenerateTokenAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedAccessException(
                "Invalid refresh token.");
        }

        var incomingTokenHash = HashRefreshToken(request.RefreshToken);

        var storedToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                token => token.TokenHash == incomingTokenHash,
                cancellationToken);

        if (storedToken == null || !storedToken.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Refresh token is invalid, expired, or revoked.");
        }

        var user = await _userManager.FindByIdAsync(
            storedToken.UserId.ToString());

        if (user == null)
        {
            throw new UnauthorizedAccessException(
                "The account associated with this token no longer exists.");
        }

        // GenerateTokenAsync will revoke the old token,
        // link it to the replacement, and save both changes.
        return await GenerateTokenAsync(
            user,
            cancellationToken,
            storedToken);
    }

    private async Task<AuthResponseDto> GenerateTokenAsync(
        ApplicationUser user,
        CancellationToken cancellationToken,
        RefreshToken? tokenToRotate = null)
    {
        var jwtSettings = _jwtOptions.Value;

        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("role_version", user.RoleVersion.ToString())
        };

        if (user.EmployeeId.HasValue)
        {
            claims.Add(new Claim(
                "employee_id",
                user.EmployeeId.Value.ToString()));
        }

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;

        var expiresAt = now.AddMinutes(
            jwtSettings.AccessTokenExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: jwtSettings.Issuer,
            audience: jwtSettings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(token);

        // Generate a cryptographically secure refresh token.
        var refreshTokenBytes = RandomNumberGenerator.GetBytes(64);

        var refreshToken = Convert.ToBase64String(refreshTokenBytes);

        var refreshTokenHash = HashRefreshToken(refreshToken);

        var refreshTokenExpiresAt = now.AddDays(
            jwtSettings.RefreshTokenExpirationDays);

        // Revoke and link the old refresh token during rotation.
        if (tokenToRotate != null)
        {
            tokenToRotate.RevokedAtUtc = now;
            tokenToRotate.ReplacedByTokenHash = refreshTokenHash;
        }

        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshTokenExpiresAt
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto
        {
            UserId = user.Id,
            AccessToken = accessToken,
            ExpiresAtUtc = expiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAtUtc = refreshTokenExpiresAt,
            Email = user.Email ?? string.Empty,
            Roles = roles,
            EmployeeId = user.EmployeeId
        };
    }

    private static string HashRefreshToken(string refreshToken)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(refreshToken)));
    }
}
