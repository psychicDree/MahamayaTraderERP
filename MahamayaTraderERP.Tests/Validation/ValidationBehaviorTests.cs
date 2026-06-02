using FluentValidation;
using MahamayaTraderERP.Application.Common.Behaviors;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Tests.Validation;

public class ValidationBehaviorTests
{
    public sealed record SampleRequest(string Name) : IRequest<Result<int>>;

    private sealed class SampleValidator : AbstractValidator<SampleRequest>
    {
        public SampleValidator() => RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
    }

    [Fact]
    public async Task WhenInvalid_ShortCircuitsWithFailedResult_AndDoesNotCallHandler()
    {
        var behavior = new ValidationBehavior<SampleRequest, Result<int>>(new[] { new SampleValidator() });
        var handlerCalled = false;

        Result<int> result = await behavior.Handle(
            new SampleRequest(""),
            (CancellationToken _) =>
            {
                handlerCalled = true;
                return Task.FromResult(Result<int>.Success(1));
            },
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains("Name is required.", result.Errors);
        Assert.False(handlerCalled);
    }

    [Fact]
    public async Task WhenValid_InvokesHandler()
    {
        var behavior = new ValidationBehavior<SampleRequest, Result<int>>(new[] { new SampleValidator() });

        Result<int> result = await behavior.Handle(
            new SampleRequest("ok"),
            (CancellationToken _) => Task.FromResult(Result<int>.Success(42)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task WhenNoValidators_InvokesHandler()
    {
        var behavior = new ValidationBehavior<SampleRequest, Result<int>>(Array.Empty<IValidator<SampleRequest>>());

        Result<int> result = await behavior.Handle(
            new SampleRequest(""),
            (CancellationToken _) => Task.FromResult(Result<int>.Success(7)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value);
    }
}
