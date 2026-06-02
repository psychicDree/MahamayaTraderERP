using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_IsSuccess_AndHasNoErrors()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Failure_CapturesErrors()
    {
        var result = Result.Failure("a", "b");

        Assert.True(result.IsFailure);
        Assert.Equal(new[] { "a", "b" }, result.Errors);
        Assert.Equal("a", result.Error);
    }

    [Fact]
    public void GenericSuccess_ExposesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_ThrowsOnValueAccess()
    {
        var result = Result<int>.Failure("nope");

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }
}
