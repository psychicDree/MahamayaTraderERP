using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.Login;

/// <summary>Authenticates a user and issues tokens.</summary>
public sealed record LoginCommand(LoginRequest Request) : IRequest<Result<AuthResult>>;
