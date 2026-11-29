using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class ResidentConfiguration : IEntityTypeConfiguration<Resident>
{
    public void Configure(EntityTypeBuilder<Resident> builder)
    {
        builder.ToTable("Residents", t =>
        {
            t.HasCheckConstraint("CK_Residents_Status", ModelConstraints.In("Status", ActiveStatus.Active, ActiveStatus.Inactive));
            t.HasCheckConstraint("CK_Residents_Gender", "Gender IS NULL OR " + ModelConstraints.In("Gender", Gender.Male, Gender.Female, Gender.Other));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.IdentityNo).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.OwnerId, x.IdentityNo }).IsUnique();
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Gender).HasMaxLength(10);
        builder.Property(x => x.HometownAddress).HasMaxLength(300);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(150);
        builder.Property(x => x.EmergencyContactPhone).HasMaxLength(20);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.PendingUserId);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.PendingUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
