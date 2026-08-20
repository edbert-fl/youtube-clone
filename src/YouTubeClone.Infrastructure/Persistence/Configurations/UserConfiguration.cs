using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CognitoSub).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Username).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(256);
        builder.HasIndex(x => x.CognitoSub).IsUnique();
        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasOne(x => x.Channel)
            .WithOne(x => x.User)
            .HasForeignKey<Channel>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
