using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class AiDiagnosisConfiguration : IEntityTypeConfiguration<AiDiagnosis>
{
    public void Configure(EntityTypeBuilder<AiDiagnosis> builder)
    {
        builder.ToTable("AiDiagnoses", t => t.HasCheckConstraint("CK_AiDiagnoses_Confidence", "Confidence IS NULL OR (Confidence BETWEEN 0 AND 1)"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EquipmentType).HasMaxLength(80);
        builder.Property(x => x.FaultLabel).HasMaxLength(100);
        builder.Property(x => x.Confidence).HasPrecision(5, 4);
        builder.Property(x => x.Guidance).HasMaxLength(4000);
        builder.Property(x => x.ModelVersion).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.ResidentId, x.CreatedAt });
        builder.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaintenanceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
    }
}
