using FluentValidation;

namespace MahamayaTraderERP.Application.Authentication.Commands.RevokeToken;

/// <summary>Validates <see cref="RevokeTokenCommand"/>.</summary>
public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}
