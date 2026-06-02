using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Tests.Authentication;

public class AuthenticationServiceTests
{
    private static readonly AuthenticatedUser SampleUser =
        new(Guid.NewGuid(), "user@test.com", "Test User", new[] { Roles.Sales });

    [Fact]
    public async Task RegisterAsync_WhenUserCreated_IssuesAccessAndRefreshTokens()
    {
        var identity = new FakeIdentityService { CreateResult = Result<AuthenticatedUser>.Success(SampleUser) };
        var tokens = new FakeJwtTokenGenerator();
        var sut = new AuthenticationService(identity, tokens);

        Result<AuthResult> result = await sut.RegisterAsync(
            new RegisterRequest("user@test.com", "Password1!", "Test", "User"));

        Assert.True(result.IsSuccess);
        Assert.Equal("access-1", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        Assert.Equal(Roles.Sales, identity.RequestedRole);
        // The issued refresh token must be persisted for the user.
        Assert.Equal((SampleUser.Id, "refresh-1"), identity.StoredToken);
    }

    [Fact]
    public async Task RegisterAsync_WhenCreationFails_PropagatesErrorsAndIssuesNoToken()
    {
        var identity = new FakeIdentityService { CreateResult = Result<AuthenticatedUser>.Failure("Email already taken.") };
        var tokens = new FakeJwtTokenGenerator();
        var sut = new AuthenticationService(identity, tokens);

        Result<AuthResult> result = await sut.RegisterAsync(
            new RegisterRequest("user@test.com", "Password1!", "Test", "User"));

        Assert.True(result.IsFailure);
        Assert.Equal("Email already taken.", result.Error);
        Assert.Null(identity.StoredToken);
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsValid_IssuesTokens()
    {
        var identity = new FakeIdentityService { ValidateResult = Result<AuthenticatedUser>.Success(SampleUser) };
        var sut = new AuthenticationService(identity, new FakeJwtTokenGenerator());

        Result<AuthResult> result = await sut.LoginAsync(new LoginRequest("user@test.com", "Password1!"));

        Assert.True(result.IsSuccess);
        Assert.Equal("access-1", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
    }

    [Fact]
    public async Task LoginAsync_WhenInvalid_ReturnsFailureAndStoresNoToken()
    {
        var identity = new FakeIdentityService { ValidateResult = Result<AuthenticatedUser>.Failure("Invalid email or password.") };
        var sut = new AuthenticationService(identity, new FakeJwtTokenGenerator());

        Result<AuthResult> result = await sut.LoginAsync(new LoginRequest("user@test.com", "wrong"));

        Assert.True(result.IsFailure);
        Assert.Null(identity.StoredToken);
    }

    [Fact]
    public async Task RefreshAsync_WhenTokenValid_RotatesAndIssuesFreshPair()
    {
        var identity = new FakeIdentityService { RotateResult = Result<AuthenticatedUser>.Success(SampleUser) };
        var sut = new AuthenticationService(identity, new FakeJwtTokenGenerator());

        Result<AuthResult> result = await sut.RefreshAsync("old-refresh");

        Assert.True(result.IsSuccess);
        Assert.Equal("access-1", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        // The old token was presented and a freshly-generated one rotated in.
        Assert.Equal(("old-refresh", "refresh-1"), identity.RotatedFromTo);
    }

    [Fact]
    public async Task RefreshAsync_WhenTokenInvalid_ReturnsFailure()
    {
        var identity = new FakeIdentityService { RotateResult = Result<AuthenticatedUser>.Failure("Invalid or expired refresh token.") };
        var sut = new AuthenticationService(identity, new FakeJwtTokenGenerator());

        Result<AuthResult> result = await sut.RefreshAsync("bad-token");

        Assert.True(result.IsFailure);
        Assert.Equal("Invalid or expired refresh token.", result.Error);
    }

    [Fact]
    public async Task RevokeAsync_RevokesTheToken()
    {
        var identity = new FakeIdentityService();
        var sut = new AuthenticationService(identity, new FakeJwtTokenGenerator());

        Result result = await sut.RevokeAsync("some-token");

        Assert.True(result.IsSuccess);
        Assert.Equal("some-token", identity.RevokedToken);
    }

    private sealed class FakeIdentityService : IIdentityService
    {
        public Result<AuthenticatedUser> CreateResult { get; set; } = Result<AuthenticatedUser>.Failure("not set");
        public Result<AuthenticatedUser> ValidateResult { get; set; } = Result<AuthenticatedUser>.Failure("not set");
        public Result<AuthenticatedUser> RotateResult { get; set; } = Result<AuthenticatedUser>.Failure("not set");

        public string? RequestedRole { get; private set; }
        public (Guid UserId, string Token)? StoredToken { get; private set; }
        public (string Old, string New)? RotatedFromTo { get; private set; }
        public string? RevokedToken { get; private set; }

        public Task<Result<AuthenticatedUser>> CreateUserAsync(
            RegisterRequest request, string role, CancellationToken cancellationToken = default)
        {
            RequestedRole = role;
            return Task.FromResult(CreateResult);
        }

        public Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(
            LoginRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(ValidateResult);

        public Task StoreRefreshTokenAsync(
            Guid userId, string token, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default)
        {
            StoredToken = (userId, token);
            return Task.CompletedTask;
        }

        public Task<Result<AuthenticatedUser>> RotateRefreshTokenAsync(
            string oldToken, string newToken, DateTimeOffset newExpiresAtUtc, CancellationToken cancellationToken = default)
        {
            RotatedFromTo = (oldToken, newToken);
            return Task.FromResult(RotateResult);
        }

        public Task RevokeRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
        {
            RevokedToken = token;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        private int _access;
        private int _refresh;

        public JwtToken GenerateToken(AuthenticatedUser user) =>
            new($"access-{++_access}", DateTime.UtcNow.AddHours(1));

        public JwtToken GenerateRefreshToken() =>
            new($"refresh-{++_refresh}", DateTime.UtcNow.AddDays(7));
    }
}
