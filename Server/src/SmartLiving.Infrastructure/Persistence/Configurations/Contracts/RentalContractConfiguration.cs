using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class RentalContractConfiguration : IEntityTypeConfiguration<RentalContract>
{
    public void Configure(EntityTypeBuilder<RentalContract> builder)
    {
        builder.ToTable("Contracts", t =>
        {
            t.HasCheckConstraint("CK_Contracts_Status", ModelConstraints.In("Status", ContractStatus.Draft, ContractStatus.Active, ContractStatus.Renewed, ContractStatus.Terminated, ContractStatus.Expired));
            t.HasCheckConstraint("CK_Contracts_Dates", "EndDate > StartDate");
            t.HasCheckConstraint("CK_Contracts_Amounts", "MonthlyRent >= 0 AND DepositAmount >= 0");
            t.HasCheckConstraint("CK_Contracts_PaymentDueDay", "PaymentDueDay BETWEEN 1 AND 28");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ContractNo).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.ContractNo).IsUnique();
        builder.Property(x => x.MonthlyRent).HasPrecision(18, 2);
        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);
        builder.Property(x => x.Terms).HasMaxLength(4000);
        builder.Property(x => x.FileUrl).HasMaxLength(500);
        builder.Property(x => x.TerminationReason).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.ResidentId);
        // BR-47: a room has at most one active contract.
        builder.HasIndex(x => x.RoomId, "UX_Contracts_ActiveRoom").IsUnique().HasFilter("Status = 'Active'");
        builder.HasOne<MiniHouse>().WithMany().HasForeignKey(x => x.MiniHouseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Resident>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RentalContract>().WithMany().HasForeignKey(x => x.RenewedFromId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
