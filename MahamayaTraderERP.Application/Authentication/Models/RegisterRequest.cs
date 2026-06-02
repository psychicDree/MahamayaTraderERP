namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>Data required to register a new user account.</summary>
/// <param name="Email">The email address that uniquely identifies the user.</param>
/// <param name="Password">The plaintext password to set for the account.</param>
/// <param name="FirstName">The user's first name.</param>
/// <param name="LastName">The user's last name.</param>
public sealed record RegisterRequest(string Email, string Password, string FirstName, string LastName);
