using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class TechnicianInvitationConfiguration : IEntityTypeConfiguration<TechnicianInvitation>
{
    public void Configure(EntityTypeBuilder<TechnicianInvitation> builder)
    {
        builder.ToTable("TechnicianInvitations",
            t => t.HasCheckConstraint("CK_TechnicianInvitations_Status", ModelConstraints.In("Status", [.. InvitationStatus.All])));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.TechnicianId, "UX_TechnicianInvitations_PendingTechnician").IsUnique().HasFilter("Status = 'Pending'");
        builder.HasOne<Technician>().WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.InvitedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AcceptedUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
