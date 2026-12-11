using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>
/// UC-68 profile of the signed-in technician. Name, phone, specialty and availability are the technician's own and the same for
/// every owner; <see cref="Teams"/> has one row per owner they work for, with the status that owner set. <see cref="Specialty"/>
/// is null while the account is in no roster yet. <see cref="OpenTaskCount"/> counts the open tasks of every team.
/// </summary>
public sealed record MyTechnicianProfileResponse(
    string FullName, string Availability, int OpenTaskCount, IReadOnlyList<MyTechnicianTeamResponse> Teams,
    string Email = "", string? Phone = null, string? Specialty = null);

/// <summary>The technician's entry in one owner's roster.</summary>
public sealed record MyTechnicianTeamResponse(
    Guid TechnicianId, Guid OwnerId, string OwnerName, string FullName, string Phone, string Specialty, string Status, int OpenTaskCount);

public sealed class MyTechnicianProfileService(
    ITechnicianRepository technicianRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    IUserRepository userRepository)
{
    public async Task<MyTechnicianProfileResponse> ReadAsync(Actor actor, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(actor.UserId, cancellationToken);
        var entries = await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken);
        IReadOnlyDictionary<Guid, int> open = entries.Count == 0
            ? new Dictionary<Guid, int>()
            : await assignmentRepository.CountOpenByTechnicianAsync(entries.Select(t => t.Id).ToList(), cancellationToken);

        var teams = new List<MyTechnicianTeamResponse>(entries.Count);
        foreach (var entry in entries)
        {
            var owner = await userRepository.GetByIdAsync(entry.OwnerId, cancellationToken);
            teams.Add(new MyTechnicianTeamResponse(entry.Id, entry.OwnerId, owner?.DisplayName ?? "Chủ nhà", entry.FullName, entry.Phone,
                entry.Specialty, entry.Status, open.GetValueOrDefault(entry.Id)));
        }
        // Every entry carries the same availability; an account in no roster yet starts as available.
        var first = entries.Count > 0 ? entries[0] : null;
        return new MyTechnicianProfileResponse(user?.DisplayName ?? first?.FullName ?? string.Empty,
            first?.Availability ?? TechnicianAvailability.Available, teams.Sum(t => t.OpenTaskCount), teams,
            user?.Email ?? string.Empty, user?.Phone ?? first?.Phone, first?.Specialty);
    }
}
