using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Authentication.Commands.RevokeToken;

/// <summary>Handles <see cref="RevokeTokenCommand"/> by delegating to the auth orchestrator.</summary>
public sealed class RevokeTokenCommandHandler : IRequestHandler<RevokeTokenCommand, Result>
{
    private readonly IAuthenticationService _authenticationService;

    public RevokeTokenCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public Task<Result> Handle(RevokeTokenCommand request, CancellationToken cancellationToken)
        => _authenticationService.RevokeAsync(request.RefreshToken, cancellationToken);
}
