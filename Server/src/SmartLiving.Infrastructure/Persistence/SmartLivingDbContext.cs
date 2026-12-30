using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work over SQL Server. Table mappings live in <c>Configurations/</c> (one class per model).
/// On SQL Server the schema is owned by the versioned scripts in <c>DB/migrations</c>; keep both in step.
/// </summary>
public sealed class SmartLivingDbContext(DbContextOptions<SmartLivingDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuthOtp> AuthOtps => Set<AuthOtp>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<IdentityDocument> IdentityDocuments => Set<IdentityDocument>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<MiniHouse> MiniHouses => Set<MiniHouse>();
    public DbSet<MiniHouseDocument> MiniHouseDocuments => Set<MiniHouseDocument>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<Occupancy> Occupancies => Set<Occupancy>();
    public DbSet<RentalContract> Contracts => Set<RentalContract>();
    public DbSet<UtilityTariff> UtilityTariffs => Set<UtilityTariff>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<MonthlyDue> MonthlyDues => Set<MonthlyDue>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<MaintenanceAttachment> MaintenanceAttachments => Set<MaintenanceAttachment>();
    public DbSet<MaintenanceAssignment> MaintenanceAssignments => Set<MaintenanceAssignment>();
    public DbSet<MaintenanceTask> MaintenanceTasks => Set<MaintenanceTask>();
    public DbSet<MaintenanceAssessment> MaintenanceAssessments => Set<MaintenanceAssessment>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceProvider> ServiceProviders => Set<ServiceProvider>();
    public DbSet<ProviderPhoto> ProviderPhotos => Set<ProviderPhoto>();
    public DbSet<ServicePhoto> ServicePhotos => Set<ServicePhoto>();
    public DbSet<LocalService> LocalServices => Set<LocalService>();
    public DbSet<ServiceContact> ServiceContacts => Set<ServiceContact>();
    public DbSet<ServiceReview> ServiceReviews => Set<ServiceReview>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<ServiceReviewImage> ServiceReviewImages => Set<ServiceReviewImage>();
    public DbSet<AppNotification> Notifications => Set<AppNotification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<AiDiagnosis> AiDiagnoses => Set<AiDiagnosis>();
    public DbSet<AiAnomalyAlert> AiAnomalyAlerts => Set<AiAnomalyAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SmartLivingDbContext).Assembly);
}
