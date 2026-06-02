namespace MahamayaTraderERP.Persistence.Identity;

/// <summary>Configuration for the default seeded Owner account, bound from the "Seed" section.</summary>
public sealed class SeedSettings
{
    /// <summary>The configuration section name these settings are bound from.</summary>
    public const string SectionName = "Seed";

    /// <summary>Gets or sets the email/username of the default Owner account.</summary>
    public string OwnerEmail { get; set; } = "owner@mahamayatraders.com";

    /// <summary>Gets or sets the initial password of the default Owner account.</summary>
    public string OwnerPassword { get; set; } = "Owner@12345";

    /// <summary>Gets or sets the first name of the default Owner account.</summary>
    public string OwnerFirstName { get; set; } = "System";

    /// <summary>Gets or sets the last name of the default Owner account.</summary>
    public string OwnerLastName { get; set; } = "Owner";
}
