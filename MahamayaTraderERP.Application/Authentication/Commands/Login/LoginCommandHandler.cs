using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.Login;

/// <summary>Handles <see cref="LoginCommand"/> by delegating to the auth orchestrator.</summary>
public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<AuthResult>>
{
    private readonly IAuthenticationService _authenticationService;

    public LoginCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public Task<Result<AuthResult>> Handle(LoginCommand request, CancellationToken cancellationToken)
        => _authenticationService.LoginAsync(request.Request, cancellationToken);
}
