namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>
/// A minimal, store-agnostic view of an authenticated user. Used to pass identity
/// information from the identity store to the token generator without exposing
/// ASP.NET Identity types to the application layer.
/// </summary>
/// <param name="Id">The user's unique identifier.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="FullName">The user's display name.</param>
/// <param name="Roles">The roles assigned to the user.</param>
public sealed record AuthenticatedUser(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);
