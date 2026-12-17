using ChatBackend.V3Ef.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChatBackend.V3Ef.Persistence;

public sealed class V3EfDbContext(DbContextOptions<V3EfDbContext> options) : DbContext(options)
{
    public DbSet<V3EfConversationEntity> Conversations => Set<V3EfConversationEntity>();

    public DbSet<V3EfMessageEntity> Messages => Set<V3EfMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var guidToStringConverter = new ValueConverter<Guid, string>(
            id => id.ToString(),
            value => Guid.Parse(value));

        modelBuilder.Entity<V3EfSharedUser>(entity =>
        {
            entity.ToTable("V3Users", "dbo");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasMaxLength(64);
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<V3EfConversationEntity>(entity =>
        {
            entity.ToTable("V3Conversations", "dbo");
            entity.HasKey(conversation => conversation.Id);
            entity.Property(conversation => conversation.Id)
                .HasConversion(guidToStringConverter)
                .HasColumnType("nvarchar(64)");
            entity.Property(conversation => conversation.UserId)
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(conversation => conversation.Title).HasMaxLength(500).IsRequired();
            entity.Property(conversation => conversation.CreatedAtUtc).HasColumnType("datetime2");
            entity.Property(conversation => conversation.UpdatedAtUtc).HasColumnType("datetime2");
            entity.HasIndex(conversation => new
            {
                conversation.UserId,
                conversation.UpdatedAtUtc
            });
            entity.HasOne<V3EfSharedUser>()
                .WithMany()
                .HasForeignKey(conversation => conversation.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<V3EfMessageEntity>(entity =>
        {
            entity.ToTable(
                "V3ConversationMessages",
                table => table.HasCheckConstraint(
                    "CK_V3ConversationMessages_Role",
                    "[Role] IN ('user', 'assistant')"));
            entity.HasKey(message => message.Id);
            entity.Property(message => message.ConversationId)
                .HasConversion(guidToStringConverter)
                .HasColumnType("nvarchar(64)");
            entity.Property(message => message.Role).HasMaxLength(20).IsRequired();
            entity.Property(message => message.Content).IsRequired();
            entity.Property(message => message.CreatedAtUtc).HasColumnType("datetime2");
            entity.HasIndex(message => message.ConversationId);
            entity.HasOne(message => message.Conversation)
                .WithMany(conversation => conversation.Messages)
                .HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
