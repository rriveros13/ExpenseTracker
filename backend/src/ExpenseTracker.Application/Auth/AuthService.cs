using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Users;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher passwordHasher, ITokenGenerator tokenGenerator)
{
    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var missingFields = new[]
            {
                string.IsNullOrWhiteSpace(request.Email) ? UserErrors.EmailRequired : null,
                string.IsNullOrEmpty(request.Password) ? UserErrors.PasswordRequired : null,
            }
            .OfType<Error>()
            .ToArray();

        if (missingFields.Length > 0)
        {
            return Result<LoginResponse>.Failure(missingFields);
        }

        var password = request.Password!;
        var email = User.NormalizeEmail(request.Email);

        // Registration rejects control characters, so no account can have such an email. Skipping the query also
        // keeps U+0000 away from PostgreSQL, which cannot receive it. Hash anyway so the response time stays uniform.
        if (email.Any(char.IsControl))
        {
            _ = passwordHasher.Hash(password);
            return AuthErrors.InvalidCredentials;
        }

        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
        {
            // Do the same expensive work as a real check, so response time does not reveal unknown emails.
            _ = passwordHasher.Hash(password);
            return AuthErrors.InvalidCredentials;
        }

        if (!passwordHasher.Verify(user.PasswordHash, password))
        {
            return AuthErrors.InvalidCredentials;
        }

        var token = tokenGenerator.Generate(user);
        return new LoginResponse(token.Value, token.ExpiresAt, UserResponse.FromUser(user));
    }
}
