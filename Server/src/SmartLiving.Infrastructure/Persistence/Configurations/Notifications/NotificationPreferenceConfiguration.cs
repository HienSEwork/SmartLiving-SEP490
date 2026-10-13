using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreferences", t => t.HasCheckConstraint("CK_NotificationPreferences_Type", ModelConstraints.In("Type", ModelConstraints.NotificationTypes)));
        builder.HasKey(x => new { x.UserId, x.Type });
        builder.Property(x => x.Type).HasMaxLength(20);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
