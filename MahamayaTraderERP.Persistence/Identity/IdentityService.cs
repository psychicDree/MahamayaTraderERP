using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Persistence.Identity;

/// <summary>
/// ASP.NET Identity backed implementation of <see cref="IIdentityService"/>. This
/// is the only place that touches <see cref="UserManager{TUser}"/>, the Identity
/// stores, and the refresh-token table, isolating those details from the rest of
/// the solution.
/// </summary>
public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly ApplicationDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="IdentityService"/> class.</summary>
    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser>> CreateUserAsync(
        RegisterRequest request,
        string role,
        CancellationToken cancellationToken = default)
    {
        if (await _userManager.FindByEmailAsync(request.Email) is not null)
        {
            return Result<AuthenticatedUser>.Failure($"A user with email '{request.Email}' already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        IdentityResult created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return Result<AuthenticatedUser>.Failure(created.Errors.Select(e => e.Description));
        }

        await EnsureRoleExistsAsync(role);
        await _userManager.AddToRoleAsync(user, role);

        return Result<AuthenticatedUser>.Success(await ToAuthenticatedUserAsync(user));
    }

    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Result<AuthenticatedUser>.Failure("Invalid email or password.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Result<AuthenticatedUser>.Failure(
                "Account locked due to repeated failed sign-in attempts. Please try again later.");
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);

            return await _userManager.IsLockedOutAsync(user)
                ? Result<AuthenticatedUser>.Failure(
                    "Account locked due to repeated failed sign-in attempts. Please try again later.")
                : Result<AuthenticatedUser>.Failure("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        return Result<AuthenticatedUser>.Success(await ToAuthenticatedUserAsync(user));
    }

    /// <inheritdoc />
    public async Task StoreRefreshTokenAsync(
        Guid userId,
        string token,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser>> RotateRefreshTokenAsync(
        string oldToken,
        string newToken,
        DateTimeOffset newExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        RefreshToken? existing = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == oldToken, cancellationToken);

        if (existing is null || !existing.IsActive(DateTimeOffset.UtcNow))
        {
            return Result<AuthenticatedUser>.Failure("Invalid or expired refresh token.");
        }

        existing.RevokedAtUtc = DateTimeOffset.UtcNow;
        existing.ReplacedByToken = newToken;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            Token = newToken,
            ExpiresAtUtc = newExpiresAtUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DeviceId = existing.DeviceId
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        ApplicationUser? user = await _userManager.FindByIdAsync(existing.UserId.ToString());
        if (user is null)
        {
            return Result<AuthenticatedUser>.Failure("The user associated with this token no longer exists.");
        }

        return Result<AuthenticatedUser>.Success(await ToAuthenticatedUserAsync(user));
    }

    /// <inheritdoc />
    public async Task RevokeRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        RefreshToken? existing = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == token, cancellationToken);

        if (existing is null || existing.RevokedAtUtc is not null)
        {
            return;
        }

        existing.RevokedAtUtc = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureRoleExistsAsync(string role)
    {
        if (!await _roleManager.RoleExistsAsync(role))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }
    }

    private async Task<AuthenticatedUser> ToAuthenticatedUserAsync(ApplicationUser user)
    {
        IList<string> roles = await _userManager.GetRolesAsync(user);
        return new AuthenticatedUser(user.Id, user.Email!, user.FullName, roles.ToArray());
    }
}
