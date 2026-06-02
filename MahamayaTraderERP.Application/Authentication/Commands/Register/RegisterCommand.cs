using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.Register;

/// <summary>Registers a new user and issues tokens.</summary>
public sealed record RegisterCommand(RegisterRequest Request) : IRequest<Result<AuthResult>>;
