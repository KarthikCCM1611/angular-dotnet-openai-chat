using ChatBackend.V3Ef.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.V3Ef.Persistence;

public sealed class V3EfAuthDbContext(DbContextOptions<V3EfAuthDbContext> options)
    : DbContext(options)
{
    public DbSet<V3EfSharedUser> Users => Set<V3EfSharedUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V3EfSharedUser>(entity =>
        {
            entity.ToTable("V3Users", "dbo");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasMaxLength(64);
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.CreatedAtUtc).HasColumnType("datetime2");
            entity.HasIndex(user => user.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("UQ_V3Users_NormalizedEmail");
        });
    }
}
