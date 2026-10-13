using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", t => t.HasCheckConstraint("CK_Users_Status", ModelConstraints.In("Status", UserStatus.Unverified, UserStatus.Active, UserStatus.Locked)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();
        builder.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Role).HasMaxLength(40).IsRequired();
        builder.HasOne<Role>().WithMany().HasForeignKey(x => x.Role).HasPrincipalKey(r => r.Code).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.LockReason).HasMaxLength(300);
        builder.Property(x => x.FailedLoginAttempts).HasDefaultValue(0);
        builder.Ignore(x => x.IsActive);
    }
}
