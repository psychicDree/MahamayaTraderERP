using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.RefreshToken;

/// <summary>Handles <see cref="RefreshTokenCommand"/> by delegating to the auth orchestrator.</summary>
public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResult>>
{
    private readonly IAuthenticationService _authenticationService;

    public RefreshTokenCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public Task<Result<AuthResult>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        => _authenticationService.RefreshAsync(request.RefreshToken, cancellationToken);
}
