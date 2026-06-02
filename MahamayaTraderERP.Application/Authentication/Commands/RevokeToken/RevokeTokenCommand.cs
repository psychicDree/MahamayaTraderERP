using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.RevokeToken;

/// <summary>Revokes a refresh token (logout).</summary>
public sealed record RevokeTokenCommand(string RefreshToken) : IRequest<Result>;
