namespace MahamayaTraderERP.Application.Common.Interfaces;

/// <summary>Provides access to information about the currently authenticated user.</summary>
public interface ICurrentUserService
{
    /// <summary>Gets the identifier of the current user, or <c>null</c> when unauthenticated.</summary>
    string? UserId { get; }

    /// <summary>Gets the email/username of the current user, or <c>null</c> when unauthenticated.</summary>
    string? UserName { get; }
}
