using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.Register;

/// <summary>Handles <see cref="RegisterCommand"/> by delegating to the auth orchestrator.</summary>
public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<AuthResult>>
{
    private readonly IAuthenticationService _authenticationService;

    public RegisterCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public Task<Result<AuthResult>> Handle(RegisterCommand request, CancellationToken cancellationToken)
        => _authenticationService.RegisterAsync(request.Request, cancellationToken);
}
