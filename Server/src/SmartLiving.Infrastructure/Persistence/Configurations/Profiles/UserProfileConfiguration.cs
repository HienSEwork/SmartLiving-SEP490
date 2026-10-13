using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles", t => t.HasCheckConstraint("CK_UserProfiles_Gender", "Gender IS NULL OR " + ModelConstraints.In("Gender", Gender.Male, Gender.Female, Gender.Other)));
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.AvatarUrl).HasMaxLength(500);
        builder.Property(x => x.Gender).HasMaxLength(10);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.HasOne<User>().WithOne().HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
