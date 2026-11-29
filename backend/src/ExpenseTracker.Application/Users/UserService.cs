using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Users;

public sealed class UserService(IUserRepository users, IPasswordHasher passwordHasher, TimeProvider timeProvider)
{
    public async Task<Result<UserResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var created = User.Create(
            request.Email,
            request.DisplayName,
            request.Password,
            passwordHasher.Hash,
            timeProvider.GetUtcNow());

        if (created.IsFailure)
        {
            return Result<UserResponse>.Failure(created.Errors);
        }

        // No "email exists?" query first: the store's unique constraint decides, which is also race-safe.
        if (!await users.TryAddAsync(created.Value, cancellationToken))
        {
            return UserErrors.EmailAlreadyInUse;
        }

        return UserResponse.FromUser(created.Value);
    }

    public async Task<Result<UserResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);

        return user is null ? UserErrors.NotFound : UserResponse.FromUser(user);
    }
}
