using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Domain.Entities.Identity;

namespace MiPos.Application.Identity.Services;

internal static class UserDetails
{
    internal static async Task UpdateAsync(IMiPosDbContext dbContext, User user, string username,
        string firstName, string lastName, string email, CancellationToken cancellationToken)
    {
        var normalizedUsername = User.NormalizeUsername(username);
        await EnsureUsernameAvailableAsync(dbContext, user.Id, normalizedUsername, cancellationToken);

        user.Username = username.Trim();
        user.NormalizedUsername = normalizedUsername;
        user.FirstName = firstName.Trim();
        user.LastName = lastName.Trim();
        user.Email = email.Trim();
    }

    internal static async Task EnsureUsernameAvailableAsync(IMiPosDbContext dbContext, Guid userId,
        string normalizedUsername, CancellationToken cancellationToken)
    {
        if (await dbContext.Users.AnyAsync(user => user.Id != userId && user.NormalizedUsername == normalizedUsername,
                cancellationToken))
        {
            throw new ConflictException("Usuario duplicado", "Ese nombre de usuario ya está en uso.");
        }
    }

    internal static Task SaveAsync(IMiPosDbContext dbContext, User user, CancellationToken cancellationToken)
    {
        user.UpdatedAt = DateTime.UtcNow;
        user.Version++;
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
