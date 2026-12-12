using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class TechnicianConfiguration : IEntityTypeConfiguration<Technician>
{
    public void Configure(EntityTypeBuilder<Technician> builder)
    {
        builder.ToTable("Technicians", t =>
        {
            t.HasCheckConstraint("CK_Technicians_Availability", ModelConstraints.In("Availability", TechnicianAvailability.Available, TechnicianAvailability.Busy, TechnicianAvailability.Off));
            t.HasCheckConstraint("CK_Technicians_Status", ModelConstraints.In("Status", ActiveStatus.Active, ActiveStatus.Inactive));
            t.HasCheckConstraint("CK_Technicians_Rating", "Rating IS NULL OR (Rating BETWEEN 0 AND 5)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Specialty).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Rating).HasPrecision(3, 2);
        builder.Property(x => x.Availability).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.OwnerId);
        // One login can work for several owners, but appears at most once in each owner's roster.
        builder.HasIndex(x => new { x.OwnerId, x.UserId }, "UX_Technicians_OwnerId_UserId").IsUnique().HasFilter("UserId IS NOT NULL");
        builder.HasIndex(x => x.UserId, "IX_Technicians_UserId");
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
