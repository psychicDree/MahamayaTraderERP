using Microsoft.AspNetCore.Identity;

namespace MahamayaTraderERP.Persistence.Identity;

/// <summary>
/// The application's user entity, extending ASP.NET Identity's user with the
/// profile fields the business needs. Uses a <see cref="Guid"/> primary key to
/// match the rest of the domain.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Gets or sets the user's first name.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's last name.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>Gets the user's full display name.</summary>
    public string FullName => $"{FirstName} {LastName}".Trim();
}
