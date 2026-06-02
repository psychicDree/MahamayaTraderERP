using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.RefreshToken;

/// <summary>Exchanges a refresh token for a new access/refresh token pair.</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<Result<AuthResult>>;
