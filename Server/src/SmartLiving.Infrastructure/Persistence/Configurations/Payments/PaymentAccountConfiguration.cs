using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class PaymentAccountConfiguration : IEntityTypeConfiguration<PaymentAccount>
{
    public void Configure(EntityTypeBuilder<PaymentAccount> builder)
    {
        builder.ToTable("PaymentAccounts");
        builder.HasKey(x => x.MiniHouseId);
        builder.Property(x => x.MiniHouseId).ValueGeneratedNever();
        builder.Property(x => x.BankName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AccountNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.AccountHolder).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(200);
        // One receiving account per Mini-House; it goes with the house.
        builder.HasOne<MiniHouse>().WithOne().HasForeignKey<PaymentAccount>(x => x.MiniHouseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
