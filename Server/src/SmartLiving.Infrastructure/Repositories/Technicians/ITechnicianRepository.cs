using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-14 data access for <see cref="Technician"/>.</summary>
public interface ITechnicianRepository : IGenericRepository<Technician>
{
    /// <summary>Tracked technician record linked to the login, or null.</summary>
    Task<Technician?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Technicians matching every non-null filter, ordered by name (not tracked).</summary>
    Task<IReadOnlyList<Technician>> SearchAsync(TechnicianFilter filter, CancellationToken cancellationToken);

    /// <summary>True when the login exists and is Active (not locked, disabled or unverified), BR-33.</summary>
    Task<bool> IsAccountActiveAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>True when another technician of the owner already uses <paramref name="phone"/>.</summary>
    Task<bool> PhoneExistsAsync(Guid ownerId, string phone, Guid? exceptTechnicianId, CancellationToken cancellationToken);
}

/// <summary>Filter of <see cref="ITechnicianRepository.SearchAsync"/>; null members are ignored.</summary>
public sealed record TechnicianFilter
{
    public Guid? OwnerId { get; init; }

    /// <summary>Case-insensitive part of the name or phone number.</summary>
    public string? Search { get; init; }

    public string? Specialty { get; init; }
    public string? Status { get; init; }
    public string? Availability { get; init; }

    /// <summary>When true, only technicians whose login is Active (an administrator-locked account is left out).</summary>
    public bool? AccountActive { get; init; }
}
