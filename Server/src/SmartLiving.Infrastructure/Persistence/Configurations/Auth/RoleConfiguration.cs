using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    /// <summary>Fixed role ids; the same rows are inserted by <c>DB/migrations/V1_Authentication.sql</c>.</summary>
    public static readonly Role[] SeedRoles =
    [
        new(Guid.Parse("10000000-0000-0000-0000-000000000001"), UserRoles.Admin, "Administrator", "Operates the platform, verifies Mini-Houses and providers."),
        new(Guid.Parse("10000000-0000-0000-0000-000000000002"), UserRoles.Owner, "Property Owner", "Manages Mini-Houses, rooms, residents, bills and maintenance."),
        new(Guid.Parse("10000000-0000-0000-0000-000000000003"), UserRoles.Resident, "Resident", "Rents a room, pays dues and reports maintenance issues."),
        new(Guid.Parse("10000000-0000-0000-0000-000000000004"), UserRoles.Technician, "Technician", "Performs assigned maintenance tasks."),
        new(Guid.Parse("10000000-0000-0000-0000-000000000005"), UserRoles.Provider, "Local Service Provider", "Publishes nearby services for residents."),
    ];

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.HasAlternateKey(x => x.Code);     // referenced by Users.Role
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.HasData(SeedRoles);
    }
}
