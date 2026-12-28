using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class ServiceContactConfiguration : IEntityTypeConfiguration<ServiceContact>
{
    public void Configure(EntityTypeBuilder<ServiceContact> builder)
    {
        builder.ToTable("ServiceContacts", t =>
            t.HasCheckConstraint("CK_ServiceContacts_Channel", ModelConstraints.In("Channel", ContactChannel.Call, ContactChannel.Chat)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Channel).HasMaxLength(10).IsRequired();
        builder.HasIndex(x => new { x.ServiceId, x.UserId });
        builder.HasOne<LocalService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ServiceReviewConfiguration : IEntityTypeConfiguration<ServiceReview>
{
    public void Configure(EntityTypeBuilder<ServiceReview> builder)
    {
        builder.ToTable("ServiceReviews", t =>
        {
            t.HasCheckConstraint("CK_ServiceReviews_Rating", "Rating BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_ServiceReviews_Status", ModelConstraints.In("Status", ReviewStatus.Visible, ReviewStatus.Hidden, ReviewStatus.Withdrawn));
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Comment).HasMaxLength(1000);
        builder.Property(x => x.ReplyText).HasMaxLength(500);
        builder.Property(x => x.Status).HasMaxLength(10).IsRequired();
        // One review per resident and service: editing replaces it.
        builder.HasIndex(x => new { x.ServiceId, x.UserId }).IsUnique();
        builder.HasIndex(x => new { x.ServiceId, x.Status });
        builder.HasOne<LocalService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ReviewReportConfiguration : IEntityTypeConfiguration<ReviewReport>
{
    public void Configure(EntityTypeBuilder<ReviewReport> builder)
    {
        builder.ToTable("ReviewReports", t =>
            t.HasCheckConstraint("CK_ReviewReports_Status", ModelConstraints.In("Status", ReviewReportStatus.Open, ReviewReportStatus.Upheld, ReviewReportStatus.Dismissed)));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ResolveNote).HasMaxLength(300);
        builder.Property(x => x.Status).HasMaxLength(10).IsRequired();
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasIndex(x => x.ReviewId);
        builder.HasOne<ServiceReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ReportedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ResolvedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ServiceReviewImageConfiguration : IEntityTypeConfiguration<ServiceReviewImage>
{
    public void Configure(EntityTypeBuilder<ServiceReviewImage> builder)
    {
        builder.ToTable("ServiceReviewImages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FileUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.ReviewId);
        builder.HasOne<ServiceReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Restrict);
    }
}
