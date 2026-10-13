using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class UtilityTariffConfiguration : IEntityTypeConfiguration<UtilityTariff>
{
    public void Configure(EntityTypeBuilder<UtilityTariff> builder)
    {
        builder.ToTable("UtilityTariffs", t =>
        {
            t.HasCheckConstraint("CK_UtilityTariffs_UtilityType", ModelConstraints.In("UtilityType", UtilityType.Electricity, UtilityType.Water));
            t.HasCheckConstraint("CK_UtilityTariffs_UnitPrice", "UnitPrice >= 0");
            t.HasCheckConstraint("CK_UtilityTariffs_Dates", "EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UtilityType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.Unit).HasMaxLength(10).IsRequired();
        builder.HasIndex(x => new { x.MiniHouseId, x.UtilityType, x.EffectiveFrom }).IsUnique();
        builder.HasOne<MiniHouse>().WithMany().HasForeignKey(x => x.MiniHouseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
