using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class ServiceProviderConfiguration : IEntityTypeConfiguration<ServiceProvider>
{
    public void Configure(EntityTypeBuilder<ServiceProvider> builder)
    {
        builder.ToTable("ServiceProviders", t =>
        {
            t.HasCheckConstraint("CK_ServiceProviders_Status", ModelConstraints.In("Status", ProviderStatus.Draft, ProviderStatus.Pending, ProviderStatus.Approved, ProviderStatus.Rejected, ProviderStatus.Inactive, ProviderStatus.Suspended));
            t.HasCheckConstraint("CK_ServiceProviders_Latitude", "Latitude IS NULL OR (Latitude BETWEEN -90 AND 90)");
            t.HasCheckConstraint("CK_ServiceProviders_Longitude", "Longitude IS NULL OR (Longitude BETWEEN -180 AND 180)");
        });
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Property(x => x.BusinessName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.TaxCode).HasMaxLength(20);
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.OperatingHours).HasMaxLength(100);
        builder.Property(x => x.LogoUrl).HasMaxLength(500);
        // UC-95: two administrators deciding on the same profile at once - the second save fails instead of overwriting.
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
        builder.Property(x => x.RejectReason).HasMaxLength(300);
        builder.Property(x => x.SuspendReason).HasMaxLength(300);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SuspendedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.InvitedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
