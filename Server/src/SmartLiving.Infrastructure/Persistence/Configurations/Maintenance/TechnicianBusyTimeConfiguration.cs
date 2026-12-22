using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class TechnicianBusyTimeConfiguration : IEntityTypeConfiguration<TechnicianBusyTime>
{
    public void Configure(EntityTypeBuilder<TechnicianBusyTime> builder)
    {
        builder.ToTable("TechnicianBusyTimes", t => t.HasCheckConstraint("CK_TechnicianBusyTimes_Range", "EndAt > StartAt"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Note).HasMaxLength(200);
        builder.HasIndex(x => new { x.UserId, x.EndAt }, "IX_TechnicianBusyTimes_UserId_EndAt");
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
