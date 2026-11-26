using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class ProviderInvitationConfiguration : IEntityTypeConfiguration<ProviderInvitation>
{
    public void Configure(EntityTypeBuilder<ProviderInvitation> builder)
    {
        builder.ToTable("ProviderInvitations",
            t => t.HasCheckConstraint("CK_ProviderInvitations_Status", ModelConstraints.In("Status", [.. InvitationStatus.All])));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(12).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(150);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.InvitedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ServiceProvider>().WithMany().HasForeignKey(x => x.UsedByProviderId).OnDelete(DeleteBehavior.Restrict);
    }
}
