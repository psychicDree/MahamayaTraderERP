using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Persistence;
using MahamayaTraderERP.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MahamayaTraderERP.Tests.Authentication;

/// <summary>
/// Integration tests for <see cref="IdentityService"/> over a real <see cref="UserManager{TUser}"/>
/// and an in-memory SQLite database, covering account lockout and refresh-token rotation.
/// </summary>
public class IdentityServiceTests : IDisposable
{
    private const string Password = "Password1!";
    private const int MaxFailedAttempts = 3;

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public IdentityServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICurrentUserService, StubCurrentUser>();
        services.AddSingleton<IDeviceIdProvider, StubDeviceId>();
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(_connection));
        services
            .AddIdentityCore<ApplicationUser>(o =>
            {
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = MaxFailedAttempts;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    private async Task<(IdentityService Service, Guid UserId)> CreateServiceWithUserAsync(string email)
    {
        var userManager = _provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = _provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var db = _provider.GetRequiredService<ApplicationDbContext>();

        var user = new ApplicationUser { UserName = email, Email = email, FirstName = "T", LastName = "U" };
        IdentityResult created = await userManager.CreateAsync(user, Password);
        Assert.True(created.Succeeded);

        return (new IdentityService(userManager, roleManager, db), user.Id);
    }

    [Fact]
    public async Task ValidateCredentials_AfterMaxFailures_LocksAccount()
    {
        (IdentityService service, _) = await CreateServiceWithUserAsync("lockout@test.com");

        for (var i = 0; i < MaxFailedAttempts; i++)
        {
            await service.ValidateCredentialsAsync(new LoginRequest("lockout@test.com", "wrong"));
        }

        // Even the correct password is now rejected because the account is locked.
        Result<AuthenticatedUser> result =
            await service.ValidateCredentialsAsync(new LoginRequest("lockout@test.com", Password));

        Assert.True(result.IsFailure);
        Assert.Contains("locked", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateCredentials_WithCorrectPassword_ResetsFailureCount()
    {
        (IdentityService service, _) = await CreateServiceWithUserAsync("reset@test.com");

        await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", "wrong"));
        await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", "wrong"));

        Result<AuthenticatedUser> ok =
            await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", Password));
        Assert.True(ok.IsSuccess);

        // The count was reset, so two further failures do not lock the account.
        await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", "wrong"));
        await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", "wrong"));

        Result<AuthenticatedUser> stillOk =
            await service.ValidateCredentialsAsync(new LoginRequest("reset@test.com", Password));
        Assert.True(stillOk.IsSuccess);
    }

    [Fact]
    public async Task RotateRefreshToken_RevokesOld_AndRejectsReuse()
    {
        (IdentityService service, Guid userId) = await CreateServiceWithUserAsync("rotate@test.com");
        DateTimeOffset future = DateTimeOffset.UtcNow.AddDays(7);

        await service.StoreRefreshTokenAsync(userId, "tok-1", future);

        Result<AuthenticatedUser> first = await service.RotateRefreshTokenAsync("tok-1", "tok-2", future);
        Assert.True(first.IsSuccess);

        // Reusing the now-revoked original token must fail.
        Result<AuthenticatedUser> reuse = await service.RotateRefreshTokenAsync("tok-1", "tok-3", future);
        Assert.True(reuse.IsFailure);

        // The rotated-in token still works.
        Result<AuthenticatedUser> second = await service.RotateRefreshTokenAsync("tok-2", "tok-4", future);
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task RotateRefreshToken_WhenExpired_Fails()
    {
        (IdentityService service, Guid userId) = await CreateServiceWithUserAsync("expired@test.com");

        await service.StoreRefreshTokenAsync(userId, "old", DateTimeOffset.UtcNow.AddDays(-1));

        Result<AuthenticatedUser> result =
            await service.RotateRefreshTokenAsync("old", "new", DateTimeOffset.UtcNow.AddDays(7));

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task RevokeRefreshToken_PreventsRotation()
    {
        (IdentityService service, Guid userId) = await CreateServiceWithUserAsync("revoke@test.com");
        DateTimeOffset future = DateTimeOffset.UtcNow.AddDays(7);

        await service.StoreRefreshTokenAsync(userId, "tok", future);
        await service.RevokeRefreshTokenAsync("tok");

        Result<AuthenticatedUser> result = await service.RotateRefreshTokenAsync("tok", "tok-next", future);
        Assert.True(result.IsFailure);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private sealed class StubCurrentUser : ICurrentUserService
    {
        public string? UserId => "test";
        public string? UserName => "test@local";
    }

    private sealed class StubDeviceId : IDeviceIdProvider
    {
        public string DeviceId => "test-device";
    }
}
