using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Configurations;

public sealed class AuthOtpConfiguration : IEntityTypeConfiguration<AuthOtp>
{
    public void Configure(EntityTypeBuilder<AuthOtp> builder)
    {
        builder.ToTable("AuthOtps", t => t.HasCheckConstraint("CK_AuthOtps_Purpose", ModelConstraints.In("Purpose", OtpPurpose.EmailVerification, OtpPurpose.PasswordReset)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Purpose).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.Purpose, x.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
