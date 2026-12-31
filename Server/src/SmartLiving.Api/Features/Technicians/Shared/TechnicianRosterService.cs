using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Owner scope of the roster and the read models with open-task counts, shared by the FE-14 use cases.</summary>
public sealed class TechnicianRosterService(
    ITechnicianRepository technicianRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceTaskRepository taskRepository,
    ITechnicianInvitationRepository invitationRepository,
    IMapper mapper,
    TimeProvider clock)
{
    /// <summary>A technician of the caller's roster; NOT_FOUND otherwise.</summary>
    public async Task<Technician> GetOwnedAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByIdAsync(id, cancellationToken);
        return technician is not null && technician.OwnerId == actor.UserId
            ? technician
            : throw BusinessException.NotFound("technician");
    }

    /// <summary>UC-66 details; administrators see every roster, owners only their own.</summary>
    public async Task<TechnicianDetailResponse> GetDetailAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.FindAsync(t => t.Id == id, cancellationToken) is [var found, ..] ? found : null;
        if (technician is null || (actor.Role != AppRoles.Admin && technician.OwnerId != actor.UserId))
        {
            throw BusinessException.NotFound("technician");
        }
        var open = await taskRepository.ListForTechnicianAsync([technician.Id], DateTime.MaxValue, cancellationToken);
        var response = (await WithAccountAsync([mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.Count }],
            cancellationToken))[0];
        return new TechnicianDetailResponse(response, mapper.Map<List<TechnicianAssignmentResponse>>(open));
    }

    public async Task<List<TechnicianResponse>> WithOpenTaskCountsAsync(IReadOnlyList<Technician> technicians,
        CancellationToken cancellationToken)
    {
        var counts = technicians.Count == 0
            ? new Dictionary<Guid, int>()
            : await assignmentRepository.CountOpenByTechnicianAsync(technicians.Select(t => t.Id).ToList(), cancellationToken);
        var responses = technicians
            .Select(t => mapper.Map<TechnicianResponse>(t) with { OpenTaskCount = counts.GetValueOrDefault(t.Id) })
            .ToList();
        return await WithAccountAsync(responses, cancellationToken);
    }

    /// <summary>Technicians without a login show their pending invitation (still valid or expired).</summary>
    private async Task<List<TechnicianResponse>> WithAccountAsync(List<TechnicianResponse> technicians, CancellationToken cancellationToken)
    {
        var withoutLogin = technicians.Where(t => t.UserId is null).Select(t => t.Id).ToList();
        if (withoutLogin.Count == 0)
        {
            return technicians;
        }
        var invitations = await invitationRepository.ListPendingForTechniciansAsync(withoutLogin, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        return technicians
            .Select(t => invitations.TryGetValue(t.Id, out var invitation)
                ? t with
                {
                    AccountStatus = invitation.ExpiresAt > now ? TechnicianAccountStatus.Invited : TechnicianAccountStatus.InvitationExpired,
                    InvitedEmail = invitation.Email,
                    InvitationExpiresAt = invitation.ExpiresAt,
                }
                : t)
            .ToList();
    }
}
