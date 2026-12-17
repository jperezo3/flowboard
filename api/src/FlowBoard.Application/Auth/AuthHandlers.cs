using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Common;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using FluentValidation;

namespace FlowBoard.Application.Auth;

public static class DemoAccount
{
    public const string Email = "demo@flowboard.dev";
    public const string Name = "Cuenta demo";
}

public sealed record RegisterCommand(string Name, string Email, string Password);

public sealed record LoginCommand(string Email, string Password);

public sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(User.NameMaxLength).WithMessage($"El nombre admite máximo {User.NameMaxLength} caracteres.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no es válido.")
            .MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Password).NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .Matches("[0-9]").WithMessage("La contraseña debe tener al menos un número.");
    }
}

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

/// <summary>HU-01: register and stay signed in.</summary>
public sealed class RegisterHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    ITokenService tokens,
    IValidator<RegisterCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<AuthResponse>> HandleAsync(RegisterCommand command, CancellationToken ct)
    {
        if (await validator.ValidateToErrorAsync(command, ct) is { } invalid)
        {
            return invalid;
        }

        var email = User.NormalizeEmail(command.Email);
        if (await users.EmailExistsAsync(email, ct))
        {
            return new Error(ErrorType.Conflict, "email_taken", "Ya existe una cuenta con ese email.");
        }

        var user = User.Create(command.Name, email, hasher.Hash(command.Password), clock.GetUtcNow());
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);

        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.ToDto());
    }
}

/// <summary>HU-02: sign in with a generic error that does not reveal which field failed.</summary>
public sealed class LoginHandler(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenService tokens,
    IValidator<LoginCommand> validator)
{
    private static readonly Error InvalidCredentials =
        new(ErrorType.Unauthorized, "invalid_credentials", "Email o contraseña incorrectos.");

    public async Task<Result<AuthResponse>> HandleAsync(LoginCommand command, CancellationToken ct)
    {
        if (await validator.ValidateToErrorAsync(command, ct) is not null)
        {
            return InvalidCredentials;
        }

        var user = await users.GetByEmailAsync(User.NormalizeEmail(command.Email), ct);
        if (user is null || !hasher.Verify(command.Password, user.PasswordHash))
        {
            return InvalidCredentials;
        }

        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.ToDto());
    }
}

/// <summary>HU-15: one-click demo sign-in.</summary>
public sealed class DemoLoginHandler(IUserRepository users, ITokenService tokens)
{
    public async Task<Result<AuthResponse>> HandleAsync(CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(DemoAccount.Email, ct);
        if (user is null)
        {
            return Error.NotFound("la cuenta demo");
        }

        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.ToDto());
    }
}
