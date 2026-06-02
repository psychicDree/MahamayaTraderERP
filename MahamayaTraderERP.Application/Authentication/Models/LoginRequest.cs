namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>Credentials supplied to authenticate an existing user.</summary>
/// <param name="Email">The email address that identifies the account.</param>
/// <param name="Password">The plaintext password to verify.</param>
public sealed record LoginRequest(string Email, string Password);
