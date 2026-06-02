namespace MahamayaTraderERP.Domain.Common;

/// <summary>
/// Represents the outcome of a business operation that can either succeed or fail
/// with one or more error messages, without throwing exceptions for expected failures.
/// </summary>
public class Result
{
    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Gets a value indicating whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>Gets the error messages associated with a failed operation; empty when successful.</summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>Gets the first error message, or an empty string when the operation succeeded.</summary>
    public string Error => Errors.Count > 0 ? Errors[0] : string.Empty;

    /// <summary>Initializes a new instance of the <see cref="Result"/> class.</summary>
    protected Result(bool isSuccess, IReadOnlyList<string> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    /// <summary>Creates a successful result.</summary>
    public static Result Success() => new(true, Array.Empty<string>());

    /// <summary>Creates a failed result with the specified error messages.</summary>
    public static Result Failure(params string[] errors) => new(false, errors);

    /// <summary>Creates a failed result from a collection of error messages.</summary>
    public static Result Failure(IEnumerable<string> errors) => new(false, errors.ToArray());
}

/// <summary>
/// Represents the outcome of a business operation that yields a value of type
/// <typeparamref name="T"/> on success.
/// </summary>
/// <typeparam name="T">The type of the value produced on success.</typeparam>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    /// <summary>Gets the value produced by a successful operation.</summary>
    /// <exception cref="InvalidOperationException">Thrown when accessed on a failed result.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    private Result(bool isSuccess, T? value, IReadOnlyList<string> errors)
        : base(isSuccess, errors)
    {
        _value = value;
    }

    /// <summary>Creates a successful result wrapping the specified value.</summary>
    public static Result<T> Success(T value) => new(true, value, Array.Empty<string>());

    /// <summary>Creates a failed result with the specified error messages.</summary>
    public static new Result<T> Failure(params string[] errors) => new(false, default, errors);

    /// <summary>Creates a failed result from a collection of error messages.</summary>
    public static new Result<T> Failure(IEnumerable<string> errors) => new(false, default, errors.ToArray());
}
