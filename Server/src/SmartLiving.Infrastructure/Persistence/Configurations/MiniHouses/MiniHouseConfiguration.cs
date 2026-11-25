using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class MiniHouseConfiguration : IEntityTypeConfiguration<MiniHouse>
{
    public void Configure(EntityTypeBuilder<MiniHouse> builder)
    {
        builder.ToTable("MiniHouses", t =>
        {
            t.HasCheckConstraint("CK_MiniHouses_VerificationStatus", ModelConstraints.In("VerificationStatus", VerificationStatus.Draft, VerificationStatus.Pending, VerificationStatus.Verified, VerificationStatus.Rejected));
            t.HasCheckConstraint("CK_MiniHouses_Status", ModelConstraints.In("Status", ActiveStatus.Active, ActiveStatus.Inactive));
            t.HasCheckConstraint("CK_MiniHouses_Latitude", "Latitude IS NULL OR (Latitude BETWEEN -90 AND 90)");
            t.HasCheckConstraint("CK_MiniHouses_Longitude", "Longitude IS NULL OR (Longitude BETWEEN -180 AND 180)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Ward).HasMaxLength(100);
        builder.Property(x => x.District).HasMaxLength(100);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.Description).HasMaxLength(2000);
        // UC-95: two administrators deciding on the same file at once - the second save fails instead of overwriting.
        builder.Property(x => x.VerificationStatus).HasMaxLength(20).IsRequired().IsConcurrencyToken();
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.VerifiedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
