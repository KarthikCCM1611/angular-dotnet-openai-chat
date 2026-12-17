using ChatBackend.V3Ef.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.V3Ef.Persistence;

public sealed class V3EfAuthStore(
    V3EfAuthDbContext authDbContext)
{
    public async Task<V3EfUser?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        var user = await authDbContext.Users
            .SingleOrDefaultAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken);
        return user is null ? null : ToEfUser(user);
    }

    public async Task<bool> CreateAsync(V3EfUser user, CancellationToken cancellationToken)
    {
        authDbContext.Users.Add(new V3EfSharedUser
        {
            Id = user.Id,
            Email = user.Email,
            NormalizedEmail = user.NormalizedEmail,
            PasswordHash = user.PasswordHash,
            CreatedAtUtc = user.CreatedAtUtc.UtcDateTime
        });
        try
        {
            await authDbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is Microsoft.Data.SqlClient.SqlException
            {
                Number: 2601 or 2627
            })
        {
            return false;
        }
    }

    private static V3EfUser ToEfUser(V3EfSharedUser user) =>
        new()
        {
            Id = user.Id,
            Email = user.Email,
            NormalizedEmail = user.NormalizedEmail,
            PasswordHash = user.PasswordHash,
            CreatedAtUtc = new DateTimeOffset(
                DateTime.SpecifyKind(user.CreatedAtUtc, DateTimeKind.Utc))
        };
}
