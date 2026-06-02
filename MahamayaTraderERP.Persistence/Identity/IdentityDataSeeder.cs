using MahamayaTraderERP.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MahamayaTraderERP.Persistence.Identity;

/// <summary>
/// Seeds the application roles and a default Owner account. Safe to run on every
/// startup: it only creates roles and the Owner user when they are absent.
/// </summary>
public sealed class IdentityDataSeeder
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SeedSettings _settings;
    private readonly ILogger<IdentityDataSeeder> _logger;

    /// <summary>Initializes a new instance of the <see cref="IdentityDataSeeder"/> class.</summary>
    public IdentityDataSeeder(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IOptions<SeedSettings> settings,
        ILogger<IdentityDataSeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>Ensures all roles and the default Owner account exist.</summary>
    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedOwnerAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (string role in Roles.All)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole<Guid>(role));
                _logger.LogInformation("Seeded role {Role}.", role);
            }
        }
    }

    private async Task SeedOwnerAsync()
    {
        if (await _userManager.FindByEmailAsync(_settings.OwnerEmail) is not null)
        {
            return;
        }

        var owner = new ApplicationUser
        {
            UserName = _settings.OwnerEmail,
            Email = _settings.OwnerEmail,
            FirstName = _settings.OwnerFirstName,
            LastName = _settings.OwnerLastName,
            EmailConfirmed = true
        };

        IdentityResult result = await _userManager.CreateAsync(owner, _settings.OwnerPassword);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(owner, Roles.Owner);
            _logger.LogInformation("Seeded default Owner account {Email}.", _settings.OwnerEmail);
        }
        else
        {
            _logger.LogError(
                "Failed to seed Owner account: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
