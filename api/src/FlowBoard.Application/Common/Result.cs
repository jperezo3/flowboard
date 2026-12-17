namespace FlowBoard.Application.Common;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
}

public sealed record Error(
    ErrorType Type,
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? Details = null)
{
    public static Error NotFound(string what) => new(ErrorType.NotFound, $"{what}.not_found", $"No se encontró {what}.");

    public static Error Forbidden() => new(ErrorType.Forbidden, "forbidden", "No tienes permiso sobre este tablero.");

    public static Error VersionConflict() =>
        new(ErrorType.Conflict, "version_conflict", "Otra persona cambió este elemento. Recarga el tablero.");
}

public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base(null) => _value = value;

    private Result(Error error)
        : base(error)
    {
    }

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}
