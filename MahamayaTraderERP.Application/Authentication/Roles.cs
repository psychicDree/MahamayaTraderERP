namespace MahamayaTraderERP.Application.Authentication;

/// <summary>The application's authorization roles.</summary>
public static class Roles
{
    /// <summary>Full control over the system; the highest-privilege role.</summary>
    public const string Owner = "Owner";

    /// <summary>Manages day-to-day operations and staff.</summary>
    public const string Manager = "Manager";

    /// <summary>Handles sales, customers, and orders.</summary>
    public const string Sales = "Sales";

    /// <summary>Handles stock, products, and purchases.</summary>
    public const string Inventory = "Inventory";

    /// <summary>Handles finance, payments, and reporting.</summary>
    public const string Accountant = "Accountant";

    /// <summary>All roles defined by the application, used for seeding.</summary>
    public static readonly IReadOnlyList<string> All =
        new[] { Owner, Manager, Sales, Inventory, Accountant };
}
